using AspCoreFirstApp.Models;
using AspCoreFirstApp.Services;
using Microsoft.AspNetCore.Mvc;

namespace AspCoreFirstApp.Controllers;

public class ReviewController : Controller
{
    private readonly ReviewService _reviews;
    public ReviewController(ReviewService reviews) => _reviews = reviews;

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

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Add(int movieId, string author, int rating, string? comment, string? tags)
    {
        var review = new Review
        {
            MovieId = movieId,
            Author = string.IsNullOrWhiteSpace(author) ? "Anonyme" : author.Trim(),
            Rating = Math.Clamp(rating, 1, 5),
            Comment = comment,
            Tags = (tags ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList()
        };

        try
        {
            await _reviews.AddAsync(review);
        }
        catch (TimeoutException)
        {
            // La page du film affiche alors le message d'indisponibilité
        }
        return RedirectToAction("Details", "Movie", new { id = movieId });
    }
}
