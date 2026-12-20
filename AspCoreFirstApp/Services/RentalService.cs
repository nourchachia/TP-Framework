using AspCoreFirstApp.Models;
using AspCoreFirstApp.Repositories;
using AspCoreFirstApp.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace AspCoreFirstApp.Services;

public record RentalResult(bool Success, string? Error = null);

/// <summary>
/// Location d'un film : opération sur DEUX bases (CinemaDb et CinemaRentalDb).
/// Il n'existe pas de transaction commune : on la sécurise par
///  1) la concurrence optimiste sur Movie.IsAvailable ;
///  2) une compensation (on remet le film disponible) si l'écriture dans la base de location échoue.
/// </summary>
public class RentalService : IRentalService
{
    private readonly IMovieRepository _movies;
    private readonly IGenericRepository<Rental> _rentals;
    private readonly IGenericRepository<Customer> _customers;
    private readonly ILogger<RentalService> _logger;

    public RentalService(IMovieRepository movies, IGenericRepository<Rental> rentals,
        IGenericRepository<Customer> customers, ILogger<RentalService> logger)
    {
        _movies = movies;
        _rentals = rentals;
        _customers = customers;
        _logger = logger;
    }

    public async Task<RentalResult> RentAsync(int movieId, int customerId)
    {
        if (!await _customers.Query().AnyAsync(c => c.Id == customerId))
            return new RentalResult(false, "Client introuvable.");

        var movie = await _movies.GetByIdAsync(movieId);
        if (movie == null)
            return new RentalResult(false, "Film introuvable.");
        if (!movie.IsAvailable)
            return new RentalResult(false, "Ce film est déjà loué.");

        // Étape 1 : base catalogue (UPDATE ... WHERE Id = @id AND IsAvailable = 1)
        movie.IsAvailable = false;
        try
        {
            await _movies.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            return new RentalResult(false, "Ce film vient d'être loué par un autre client.");
        }

        // Étape 2 : base location
        try
        {
            await _rentals.AddAsync(new Rental
            {
                MovieId = movieId,
                CustomerId = customerId,
                RentedAt = DateTime.UtcNow
            });
            await _rentals.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            // Compensation : on annule l'étape 1, puisque les deux bases ne partagent pas de transaction
            _logger.LogError(ex, "Échec de l'enregistrement de la location, compensation du film {MovieId}", movieId);
            movie.IsAvailable = true;
            await _movies.SaveChangesAsync();
            return new RentalResult(false, "La location n'a pas pu être enregistrée. Le film reste disponible.");
        }

        return new RentalResult(true);
    }

    // Historique complet d'un client (I.6)
    public async Task<List<RentalHistoryVm>> GetRentalHistoryAsync(int customerId)
    {
        var rentals = await _rentals.Query()
            .Where(r => r.CustomerId == customerId)
            .OrderByDescending(r => r.RentedAt)
            .ToListAsync();

        return await AddTitlesAsync(rentals);
    }

    // Une location, seulement si elle appartient à ce client (voir Q11)
    public async Task<RentalHistoryVm?> GetRentalAsync(int rentalId, int customerId)
    {
        var rentals = await _rentals.FindAsync(r => r.Id == rentalId && r.CustomerId == customerId);
        return (await AddTitlesAsync(rentals)).FirstOrDefault();
    }

    // 9. Les n dernières locations d'un client
    public async Task<List<RentalHistoryVm>> GetLastRentalsAsync(int customerId, int n)
    {
        var rentals = await _rentals.Query()
            .Where(r => r.CustomerId == customerId)
            .OrderByDescending(r => r.RentedAt)
            .Take(n)
            .ToListAsync();

        return await AddTitlesAsync(rentals);
    }

    // 12. Nombre moyen de locations par client, clients sans location compris
    public async Task<double> GetAverageRentalsPerCustomerAsync() =>
        await _customers.Query()
            .Select(c => (double?)c.Rentals.Count())
            .AverageAsync() ?? 0;

    // Une seule requête dans le catalogue pour tous les titres, au lieu d'une par location (N+1)
    private async Task<List<RentalHistoryVm>> AddTitlesAsync(List<Rental> rentals)
    {
        var ids = rentals.Select(r => r.MovieId).Distinct().ToList();
        var titles = await _movies.Query()
            .Where(m => ids.Contains(m.Id))
            .ToDictionaryAsync(m => m.Id, m => m.Name);

        return rentals
            .Select(r => new RentalHistoryVm
            {
                RentalId = r.Id,
                MovieTitle = titles.GetValueOrDefault(r.MovieId, "Film supprimé"),
                RentedAt = r.RentedAt
            })
            .ToList();
    }
}
