using AspCoreFirstApp.Models;

namespace AspCoreFirstApp.Repositories;

// N'hérite pas de IGenericRepository<T> (voir Q3)
public interface IReviewRepository
{
    Task<List<Review>> GetByMovieAsync(int movieId);
    Task AddAsync(Review review);
    Task<double?> GetAverageRatingAsync(int movieId);
}
