using AspCoreFirstApp.Models;
using AspCoreFirstApp.ViewModels;

namespace AspCoreFirstApp.Services;

public interface IMovieService
{
    // Gestion du catalogue
    Task<PagedList<Movie>> GetPageAsync(string? sortOrder, int page, int pageSize);
    Task<Movie?> GetWithGenreAsync(int id);
    Task CreateAsync(Movie movie);
    Task<bool> UpdateAsync(int id, string name, Guid genreId);
    Task<bool> DeleteAsync(int id);

    // Requêtes 1 à 4
    Task<List<Movie>> GetByGenreNameAsync(string genreName);
    Task<List<Movie>> GetAllSortedAsync();
    Task<List<Movie>> GetByGenreIdAsync(Guid genreId);
    Task<PagedList<Movie>> GetAvailableByGenreAsync(Guid genreId, string? sortOrder, int page, int pageSize);

    // SQL de la requête 4, et version avec un ToList() trop tôt
    string GetAvailableByGenreSql(Guid genreId, string? sortOrder, int page, int pageSize);
    Task<List<Movie>> GetAvailableByGenreTooEarlyAsync(Guid genreId, string? sortOrder, int page, int pageSize);
    string GetAvailableByGenreTooEarlySql();

    // Requêtes 5, 7, 10 et 11
    Task<List<MovieListItemVm>> GetMovieListAsync();
    Task<List<Movie>> SearchAsync(string? keyword, Guid? genreId, bool onlyAvailable);
    Task<List<MovieRentalCountVm>> GetMostRentedMoviesAsync(int top);
    Task<List<Movie>> GetNeverRentedMoviesAsync();
}
