using AspCoreFirstApp.Models;
using AspCoreFirstApp.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AspCoreFirstApp.Controllers;

public class ReviewController : Controller
{
    private readonly IReviewService _reviews;
    public ReviewController(IReviewService reviews) => _reviews = reviews;

    public async Task<IActionResult> Index(int movieId)
    {
        ViewData["MovieId"] = movieId;
        try
        {
            return View(await _reviews.GetByMovieAsync(movieId));
        }
        catch (TimeoutException)
        {
            ViewData["Error"] = "Les avis sont indisponibles (MongoDB ne répond pas).";
            return View(new List<Review>());
        }
    }

    [Authorize, HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Add(int movieId, string? author, int rating, string? comment, string? tags)
    {
        try
        {
            await _reviews.AddAsync(movieId, author, rating, comment, tags);
        }
        catch (TimeoutException)
        {
            // La page du film affiche alors le message d'indisponibilité
        }
        return RedirectToAction("Details", "Movie", new { id = movieId });
    }
}
