using AspCoreFirstApp.Models;
using AspCoreFirstApp.Repositories;
using AspCoreFirstApp.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace AspCoreFirstApp.Services;

public class GenreService : IGenreService
{
    private readonly IGenericRepository<Genre> _genres;
    private readonly IMovieRepository _movies;

    public GenreService(IGenericRepository<Genre> genres, IMovieRepository movies)
    {
        _genres = genres;
        _movies = movies;
    }

    public Task<List<Genre>> GetAllAsync() => _genres.Query().OrderBy(g => g.Name).ToListAsync();

    public Task<Genre?> GetByIdAsync(Guid id) => _genres.GetByIdAsync(id);

    public Task<bool> ExistsAsync(Guid id) => _genres.Query().AnyAsync(g => g.Id == id);

    public async Task CreateAsync(Genre genre)
    {
        await _genres.AddAsync(genre);
        await _genres.SaveChangesAsync();
    }

    public async Task<bool> UpdateAsync(Guid id, string name)
    {
        var genre = await _genres.GetByIdAsync(id);
        if (genre == null) return false;

        genre.Name = name;
        await _genres.SaveChangesAsync();
        return true;
    }

    // Faux si le genre contient encore des films
    public async Task<bool> DeleteAsync(Guid id)
    {
        if (!await CanDeleteGenreAsync(id)) return false;

        var genre = await _genres.GetByIdAsync(id);
        if (genre == null) return true;

        _genres.Remove(genre);
        await _genres.SaveChangesAsync();
        return true;
    }

    // 6. Nombre de films par genre. DefaultIfEmpty garde les genres sans film (LEFT JOIN)
    public Task<List<GenreCountVm>> GetMovieCountByGenreAsync() =>
        _genres.Query()
            .SelectMany(g => g.Movies.DefaultIfEmpty(), (g, m) => new { g.Id, g.Name, MovieId = (int?)m!.Id })
            .GroupBy(x => new { x.Id, x.Name })
            .Select(x => new GenreCountVm
            {
                GenreName = x.Key.Name,
                MovieCount = x.Count(y => y.MovieId != null)
            })
            .OrderByDescending(x => x.MovieCount)
            .ThenBy(x => x.GenreName)
            .ToListAsync();

    // 8. Vrai si aucun film n'a ce genre
    public async Task<bool> CanDeleteGenreAsync(Guid genreId) =>
        !await _movies.Query().AnyAsync(m => m.GenreId == genreId);
}
