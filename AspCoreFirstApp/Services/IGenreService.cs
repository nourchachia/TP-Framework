using AspCoreFirstApp.Models;
using AspCoreFirstApp.ViewModels;

namespace AspCoreFirstApp.Services;

public interface IGenreService
{
    Task<List<Genre>> GetAllAsync();
    Task<Genre?> GetByIdAsync(Guid id);
    Task<bool> ExistsAsync(Guid id);
    Task CreateAsync(Genre genre);
    Task<bool> UpdateAsync(Guid id, string name);
    Task<bool> DeleteAsync(Guid id);

    // Requêtes 6 et 8
    Task<List<GenreCountVm>> GetMovieCountByGenreAsync();
    Task<bool> CanDeleteGenreAsync(Guid genreId);
}
