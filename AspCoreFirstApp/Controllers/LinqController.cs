using AspCoreFirstApp.Services;
using AspCoreFirstApp.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace AspCoreFirstApp.Controllers;

// Page qui affiche le résultat des requêtes LINQ demandées dans le TP4
[Authorize(Roles = "Admin")]
public class LinqController : Controller
{
    private const int PageSize = 2;

    private readonly IMovieService _movies;
    private readonly IGenreService _genres;
    private readonly IRentalService _rentals;
    private readonly ICustomerService _customers;

    public LinqController(IMovieService movies, IGenreService genres, IRentalService rentals, ICustomerService customers)
    {
        _movies = movies;
        _genres = genres;
        _rentals = rentals;
        _customers = customers;
    }

    public async Task<IActionResult> Index(Guid? genreId, int customerId = 1, string? sortOrder = null, int page = 1)
    {
        var genres = await _genres.GetAllAsync();
        var genre = genres.FirstOrDefault(g => g.Id == genreId) ?? genres.FirstOrDefault();
        if (genre == null) return Content("Ajoutez d'abord un genre.");

        ViewBag.Genres = new SelectList(genres, "Id", "Name", genre.Id);
        ViewBag.Customers = new SelectList(await _customers.GetListAsync(), "Id", "Name", customerId);

        var available = await _movies.GetAvailableByGenreAsync(genre.Id, sortOrder, page, PageSize);

        return View(new LinqViewModel
        {
            Genre = genre,
            CustomerId = customerId,
            SortOrder = sortOrder,
            ByGenreName = await _movies.GetByGenreNameAsync(genre.Name),
            AllSorted = await _movies.GetAllSortedAsync(),
            ByGenreId = await _movies.GetByGenreIdAsync(genre.Id),
            Available = available,
            AvailableTooEarly = await _movies.GetAvailableByGenreTooEarlyAsync(genre.Id, sortOrder, available.Page, PageSize),
            AvailableSql = _movies.GetAvailableByGenreSql(genre.Id, sortOrder, available.Page, PageSize),
            AvailableTooEarlySql = _movies.GetAvailableByGenreTooEarlySql(),
            MovieList = await _movies.GetMovieListAsync(),
            CountByGenre = await _genres.GetMovieCountByGenreAsync(),
            CanDeleteGenre = await _genres.CanDeleteGenreAsync(genre.Id),
            LastRentals = await _rentals.GetLastRentalsAsync(customerId, 3),
            MostRented = await _movies.GetMostRentedMoviesAsync(5),
            NeverRented = await _movies.GetNeverRentedMoviesAsync(),
            AverageRentals = await _rentals.GetAverageRentalsPerCustomerAsync(),
            History = await _rentals.GetRentalHistoryAsync(customerId)
        });
    }
}
