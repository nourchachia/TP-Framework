using AspCoreFirstApp.Data;
using AspCoreFirstApp.Models;
using Microsoft.EntityFrameworkCore;

namespace AspCoreFirstApp.Repositories;

public class MovieRepository : CatalogRepository<Movie>, IMovieRepository
{
    public MovieRepository(CatalogDbContext context) : base(context) { }

    public async Task<List<Movie>> GetByGenreAsync(Guid genreId) =>
        await _set.AsNoTracking()
            .Include(m => m.Genre)
            .Where(m => m.GenreId == genreId)
            .ToListAsync();

    public async Task<List<Movie>> GetAvailableAsync() =>
        await _set.AsNoTracking()
            .Include(m => m.Genre)
            .Where(m => m.IsAvailable)
            .ToListAsync();
}
