using AspCoreFirstApp.Models;
using AspCoreFirstApp.Services;
using AspCoreFirstApp.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace AspCoreFirstApp.Controllers;

public class MovieController : Controller
{
    private readonly IMovieService _movies;
    private readonly IGenreService _genres;
    private readonly IRentalService _rentals;
    private readonly ICustomerService _customers;
    private readonly IReviewService _reviews;

    public MovieController(IMovieService movies, IGenreService genres, IRentalService rentals,
        ICustomerService customers, IReviewService reviews)
    {
        _movies = movies;
        _genres = genres;
        _rentals = rentals;
        _customers = customers;
        _reviews = reviews;
    }

    // Remplit la liste déroulante des genres
    private async Task LoadGenresAsync(Guid? selected = null)
    {
        ViewBag.Genres = new SelectList(await _genres.GetAllAsync(), "Id", "Name", selected);
    }

    // READ : liste avec tri et pagination
    public async Task<IActionResult> Index(string? sortOrder, int page = 1, int pageSize = 5)
    {
        ViewData["SortOrder"] = sortOrder;
        ViewData["NameSort"]  = sortOrder == "name_desc" ? "" : "name_desc";
        ViewData["GenreSort"] = sortOrder == "genre_asc" ? "genre_desc" : "genre_asc";

        return View(await _movies.GetPageAsync(sortOrder, page, pageSize));
    }

    // Recherche : tous les filtres sont optionnels
    public async Task<IActionResult> Search(string? keyword, Guid? genreId, bool onlyAvailable = false)
    {
        await LoadGenresAsync(genreId);
        ViewData["Keyword"] = keyword;
        ViewData["OnlyAvailable"] = onlyAvailable;
        return View(await _movies.SearchAsync(keyword, genreId, onlyAvailable));
    }

    // Details : film (SQL Server) + avis et moyenne (MongoDB) + clients (base location)
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null) return NotFound();
        var movie = await _movies.GetWithGenreAsync(id.Value);
        if (movie == null) return NotFound();

        var vm = new MovieDetailsViewModel { Movie = movie };

        try
        {
            vm.Reviews = await _reviews.GetByMovieAsync(movie.Id);
            vm.AverageRating = await _reviews.GetAverageRatingAsync(movie.Id);
        }
        catch (TimeoutException)
        {
            vm.ReviewsError = "Les avis sont indisponibles (MongoDB ne répond pas).";
        }

        vm.Customers = (await _customers.GetListAsync())
            .Select(c => new SelectListItem { Text = c.Name, Value = c.Id.ToString() })
            .ToList();

        return View(vm);
    }

    // RENT : opération sur deux bases, déléguée à RentalService
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Rent(int id, int customerId)
    {
        var result = await _rentals.RentAsync(id, customerId);
        if (result.Success)
            TempData["RentSuccess"] = "Film loué avec succès.";
        else
            TempData["RentError"] = result.Error;

        return RedirectToAction(nameof(Details), new { id });
    }

    // CREATE
    public async Task<IActionResult> Create()
    {
        await LoadGenresAsync();
        return View();
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Name,GenreId")] Movie movie)
    {
        if (!await _genres.ExistsAsync(movie.GenreId))
            ModelState.AddModelError("GenreId", "Choisissez un genre.");

        if (!ModelState.IsValid)
        {
            await LoadGenresAsync(movie.GenreId);
            return View(movie);
        }

        await _movies.CreateAsync(movie);
        return RedirectToAction(nameof(Index));
    }

    // UPDATE
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null) return NotFound();
        var movie = await _movies.GetWithGenreAsync(id.Value);
        if (movie == null) return NotFound();
        await LoadGenresAsync(movie.GenreId);
        return View(movie);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,Name,GenreId")] Movie movie)
    {
        if (!await _genres.ExistsAsync(movie.GenreId))
            ModelState.AddModelError("GenreId", "Choisissez un genre.");

        if (!ModelState.IsValid)
        {
            await LoadGenresAsync(movie.GenreId);
            return View(movie);
        }

        if (!await _movies.UpdateAsync(id, movie.Name, movie.GenreId)) return NotFound();
        return RedirectToAction(nameof(Index));
    }

    // DELETE : confirmation (GET) puis suppression (POST)
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null) return NotFound();
        var movie = await _movies.GetWithGenreAsync(id.Value);
        if (movie == null) return NotFound();
        return View(movie);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        if (!await _movies.DeleteAsync(id))
        {
            ModelState.AddModelError("", "Ce film est loué, il ne peut pas être supprimé.");
            return View(await _movies.GetWithGenreAsync(id));
        }
        return RedirectToAction(nameof(Index));
    }

    // TP1 : route par attribut avec contraintes
    [Route("Movie/released/{year:int:length(4)}/{month:int:range(1,12)?}")]
    public IActionResult ByRelease(int? month, int year)
    {
        if (month == null)
            return Content("Films sortis en " + year);

        return Content("Films sortis en " + month + "/" + year);
    }
}
