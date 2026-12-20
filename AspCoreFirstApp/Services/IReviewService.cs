using AspCoreFirstApp.Models;

namespace AspCoreFirstApp.Services;

public interface IReviewService
{
    Task<List<Review>> GetByMovieAsync(int movieId);
    Task<double?> GetAverageRatingAsync(int movieId);
    Task AddAsync(int movieId, string? author, int rating, string? comment, string? tags);
}
