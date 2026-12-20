using AspCoreFirstApp.Models;
using Microsoft.AspNetCore.Mvc;

namespace AspCoreFirstApp.Controllers;

public class MovieController : Controller
{
    private static readonly List<Movie> _movies = new()
    {
        new Movie { Id = 1, Name = "Inception" },
        new Movie { Id = 2, Name = "The Matrix" },
        new Movie { Id = 3, Name = "Interstellar" },
        new Movie { Id = 4, Name = "Blade Runner 2049" }
    };

    [Route("Movie")]
    [Route("Movie/Index")]
    public IActionResult Index()
    {
        return View(_movies);
    }

    // Pas d'attribut : cette action passe par la route conventionnelle "default"
    public IActionResult Details(int id)
    {
        var movie = _movies.FirstOrDefault(m => m.Id == id);
        if (movie == null) return NotFound();
        return View(movie);
    }

    [Route("Movie/Edit/{id:int}")]
    public IActionResult Edit(int id)
    {
        return Content("Test Id" + id);
    }

    [Route("Movie/released/{year:int:length(4)}/{month:int:range(1,12)?}")]
    public IActionResult ByRelease(int? month, int year)
    {
        if (month == null)
            return Content("Films sortis en " + year);

        return Content("Films sortis en " + month + "/" + year);
    }
}
