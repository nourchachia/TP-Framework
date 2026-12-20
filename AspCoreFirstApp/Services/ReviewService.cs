using AspCoreFirstApp.Models;
using AspCoreFirstApp.Repositories;

namespace AspCoreFirstApp.Services;

public class ReviewService : IReviewService
{
    private readonly IReviewRepository _reviews;
    public ReviewService(IReviewRepository reviews) => _reviews = reviews;

    public Task<List<Review>> GetByMovieAsync(int movieId) => _reviews.GetByMovieAsync(movieId);

    public Task<double?> GetAverageRatingAsync(int movieId) => _reviews.GetAverageRatingAsync(movieId);

    public Task AddAsync(int movieId, string? author, int rating, string? comment, string? tags) =>
        _reviews.AddAsync(new Review
        {
            MovieId = movieId,
            Author = string.IsNullOrWhiteSpace(author) ? "Anonyme" : author.Trim(),
            Rating = Math.Clamp(rating, 1, 5),
            Comment = comment,
            Tags = (tags ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList()
        });
}
