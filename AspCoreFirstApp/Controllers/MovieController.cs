using AspCoreFirstApp.Data;
using AspCoreFirstApp.Models;
using AspCoreFirstApp.Services;
using AspCoreFirstApp.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace AspCoreFirstApp.Controllers;

public class MovieController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly RentalService _rentalService;
    private readonly ReviewService _reviewService;

    public MovieController(ApplicationDbContext db, RentalService rentalService, ReviewService reviewService)
    {
        _db = db;
        _rentalService = rentalService;
        _reviewService = reviewService;
    }

    // Remplit la liste déroulante des genres
    private async Task LoadGenresAsync(Guid? selected = null)
    {
        var genres = await _db.Genres.AsNoTracking().OrderBy(g => g.Name).ToListAsync();
        ViewBag.Genres = new SelectList(genres, "Id", "Name", selected);
    }

    // READ : liste avec tri et pagination
    public async Task<IActionResult> Index(string? sortOrder, int page = 1, int pageSize = 5)
    {
        pageSize = Math.Clamp(pageSize, 1, 50);

        IQueryable<Movie> baseQuery = _db.Movies.AsNoTracking().Include(m => m.Genre);

        IOrderedQueryable<Movie> query = sortOrder switch
        {
            "name_desc"  => baseQuery.OrderByDescending(m => m.Name),
            "genre_asc"  => baseQuery.OrderBy(m => m.Genre!.Name),
            "genre_desc" => baseQuery.OrderByDescending(m => m.Genre!.Name),
            _            => baseQuery.OrderBy(m => m.Name)
        };
        query = query.ThenBy(m => m.Id); // ordre stable entre les pages

        var total = await baseQuery.CountAsync();
        var totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize));
        page = Math.Clamp(page, 1, totalPages);

        var movies = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();

        ViewData["SortOrder"] = sortOrder;
        ViewData["NameSort"]  = sortOrder == "name_desc" ? "" : "name_desc";
        ViewData["GenreSort"] = sortOrder == "genre_asc" ? "genre_desc" : "genre_asc";
        ViewData["Page"] = page;
        ViewData["PageSize"] = pageSize;
        ViewData["TotalPages"] = totalPages;

        return View(movies);
    }

    // Details : film (SQL Server) + avis et moyenne (MongoDB) + clients (base location)
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null) return NotFound();
        var movie = await _db.Movies.AsNoTracking()
            .Include(m => m.Genre)
            .FirstOrDefaultAsync(m => m.Id == id);
        if (movie == null) return NotFound();

        var vm = new MovieDetailsViewModel { Movie = movie };

        try
        {
            vm.Reviews = await _reviewService.GetByMovieAsync(movie.Id);
            vm.AverageRating = await _reviewService.GetAverageRatingAsync(movie.Id);
        }
        catch (TimeoutException)
        {
            vm.ReviewsError = "Les avis sont indisponibles (MongoDB ne répond pas).";
        }

        vm.Customers = (await _rentalService.GetCustomersAsync())
            .Select(c => new SelectListItem { Text = c.Name, Value = c.Id.ToString() })
            .ToList();

        return View(vm);
    }

    // RENT : opération sur deux bases, déléguée à RentalService
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Rent(int id, int customerId)
    {
        var result = await _rentalService.RentAsync(id, customerId);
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
        if (!await _db.Genres.AnyAsync(g => g.Id == movie.GenreId))
            ModelState.AddModelError("GenreId", "Choisissez un genre.");

        if (!ModelState.IsValid)
        {
            await LoadGenresAsync(movie.GenreId);
            return View(movie);
        }
        movie.IsAvailable = true;   // non saisi par l'utilisateur
        _db.Movies.Add(movie);
        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    // UPDATE
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null) return NotFound();
        var movie = await _db.Movies.FindAsync(id);
        if (movie == null) return NotFound();
        await LoadGenresAsync(movie.GenreId);
        return View(movie);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id)
    {
        var movie = await _db.Movies.FindAsync(id);
        if (movie == null) return NotFound();

        // Ne met à jour QUE Name et GenreId à partir du formulaire
        await TryUpdateModelAsync(movie, "", m => m.Name, m => m.GenreId);
        if (!await _db.Genres.AnyAsync(g => g.Id == movie.GenreId))
            ModelState.AddModelError("GenreId", "Choisissez un genre.");

        if (ModelState.IsValid)
        {
            await _db.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }
        await LoadGenresAsync(movie.GenreId);
        return View(movie);
    }

    // DELETE : confirmation (GET) puis suppression (POST)
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null) return NotFound();
        var movie = await _db.Movies.AsNoTracking()
            .Include(m => m.Genre)
            .FirstOrDefaultAsync(m => m.Id == id);
        if (movie == null) return NotFound();
        return View(movie);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var movie = await _db.Movies.Include(m => m.Genre).FirstOrDefaultAsync(m => m.Id == id);
        if (movie == null) return RedirectToAction(nameof(Index));

        // Rental.MovieId n'a pas de clé étrangère : la base n'empêche pas de supprimer un film loué
        if (!movie.IsAvailable)
        {
            ModelState.AddModelError("", "Ce film est loué, il ne peut pas être supprimé.");
            return View(movie);
        }

        _db.Movies.Remove(movie);
        await _db.SaveChangesAsync();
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
