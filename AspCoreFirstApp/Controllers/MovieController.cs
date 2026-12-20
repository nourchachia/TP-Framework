using AspCoreFirstApp.Data;
using AspCoreFirstApp.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace AspCoreFirstApp.Controllers;

public class MovieController : Controller
{
    private readonly ApplicationDbContext _db;
    public MovieController(ApplicationDbContext db) => _db = db;

    // Remplit la liste déroulante des genres
    private async Task LoadGenresAsync(int? selected = null)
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

    public async Task<IActionResult> Details(int? id)
    {
        if (id == null) return NotFound();
        var movie = await _db.Movies.AsNoTracking()
            .Include(m => m.Genre)
            .FirstOrDefaultAsync(m => m.Id == id);
        if (movie == null) return NotFound();
        return View(movie);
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
        var movie = await _db.Movies.FindAsync(id);
        if (movie != null)
        {
            _db.Movies.Remove(movie);
            await _db.SaveChangesAsync();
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
