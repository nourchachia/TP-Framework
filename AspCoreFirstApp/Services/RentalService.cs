using AspCoreFirstApp.Data;
using AspCoreFirstApp.Models;
using Microsoft.EntityFrameworkCore;

namespace AspCoreFirstApp.Services;

public record RentalResult(bool Success, string? Error = null);

/// <summary>
/// Location d'un film : opération sur DEUX bases (CinemaDb et CinemaRentalDb).
/// Il n'existe pas de transaction commune : on la sécurise par
///  1) la concurrence optimiste sur Movie.IsAvailable ;
///  2) une compensation (on remet le film disponible) si l'écriture dans la base de location échoue.
/// </summary>
public class RentalService
{
    private readonly ApplicationDbContext _catalog;
    private readonly RentalDbContext _rentals;
    private readonly ILogger<RentalService> _logger;

    public RentalService(ApplicationDbContext catalog, RentalDbContext rentals, ILogger<RentalService> logger)
    {
        _catalog = catalog;
        _rentals = rentals;
        _logger = logger;
    }

    public async Task<List<Customer>> GetCustomersAsync() =>
        await _rentals.Customers.AsNoTracking().OrderBy(c => c.Name).ToListAsync();

    public async Task<RentalResult> RentAsync(int movieId, int customerId)
    {
        if (!await _rentals.Customers.AnyAsync(c => c.Id == customerId))
            return new RentalResult(false, "Client introuvable.");

        var movie = await _catalog.Movies.FindAsync(movieId);
        if (movie == null)
            return new RentalResult(false, "Film introuvable.");
        if (!movie.IsAvailable)
            return new RentalResult(false, "Ce film est déjà loué.");

        // Étape 1 : base catalogue (UPDATE ... WHERE Id = @id AND IsAvailable = 1)
        movie.IsAvailable = false;
        try
        {
            await _catalog.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            return new RentalResult(false, "Ce film vient d'être loué par un autre client.");
        }

        // Étape 2 : base location
        try
        {
            _rentals.Rentals.Add(new Rental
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
            await _catalog.SaveChangesAsync();
            return new RentalResult(false, "La location n'a pas pu être enregistrée. Le film reste disponible.");
        }

        return new RentalResult(true);
    }
}
