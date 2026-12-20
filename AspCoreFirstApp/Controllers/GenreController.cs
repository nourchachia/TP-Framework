using AspCoreFirstApp.Models;
using AspCoreFirstApp.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AspCoreFirstApp.Controllers;

[Authorize(Roles = "Admin")]
public class GenreController : Controller
{
    private readonly IGenreService _genres;
    public GenreController(IGenreService genres) => _genres = genres;

    [AllowAnonymous]
    public async Task<IActionResult> Index() => View(await _genres.GetAllAsync());

    public IActionResult Create() => View();

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Name")] Genre genre)
    {
        if (!ModelState.IsValid) return View(genre);
        await _genres.CreateAsync(genre);
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(Guid id)
    {
        var genre = await _genres.GetByIdAsync(id);
        if (genre == null) return NotFound();
        return View(genre);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(Guid id, [Bind("Id,Name")] Genre genre)
    {
        if (!ModelState.IsValid) return View(genre);
        if (!await _genres.UpdateAsync(id, genre.Name)) return NotFound();
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Delete(Guid id)
    {
        var genre = await _genres.GetByIdAsync(id);
        if (genre == null) return NotFound();
        return View(genre);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(Guid id)
    {
        if (!await _genres.DeleteAsync(id))
        {
            ModelState.AddModelError("", "Ce genre contient encore des films, il ne peut pas être supprimé.");
            return View(await _genres.GetByIdAsync(id));
        }
        return RedirectToAction(nameof(Index));
    }
}
