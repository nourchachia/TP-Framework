using AspCoreFirstApp.Models;
using AspCoreFirstApp.Repositories;
using AspCoreFirstApp.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace AspCoreFirstApp.Services;

public class MovieService : IMovieService
{
    private readonly IMovieRepository _movies;
    private readonly IGenericRepository<Rental> _rentals;

    public MovieService(IMovieRepository movies, IGenericRepository<Rental> rentals)
    {
        _movies = movies;
        _rentals = rentals;
    }

    // ---------- Gestion du catalogue ----------

    public Task<PagedList<Movie>> GetPageAsync(string? sortOrder, int page, int pageSize) =>
        ToPagedListAsync(Sort(_movies.Query().Include(m => m.Genre), sortOrder), page, pageSize);

    public Task<Movie?> GetWithGenreAsync(int id) =>
        _movies.Query().Include(m => m.Genre).FirstOrDefaultAsync(m => m.Id == id);

    public async Task CreateAsync(Movie movie)
    {
        movie.IsAvailable = true;   // non saisi par l'utilisateur
        await _movies.AddAsync(movie);
        await _movies.SaveChangesAsync();
    }

    public async Task<bool> UpdateAsync(int id, string name, Guid genreId)
    {
        var movie = await _movies.GetByIdAsync(id);
        if (movie == null) return false;

        movie.Name = name;
        movie.GenreId = genreId;
        await _movies.SaveChangesAsync();
        return true;
    }

    // Faux si le film est loué : Rental.MovieId n'a pas de clé étrangère, la base n'empêcherait pas la suppression
    public async Task<bool> DeleteAsync(int id)
    {
        var movie = await _movies.GetByIdAsync(id);
        if (movie == null) return true;
        if (!movie.IsAvailable) return false;

        _movies.Remove(movie);
        await _movies.SaveChangesAsync();
        return true;
    }

    // ---------- Requêtes LINQ ----------

    // 1. Films d'un genre choisi par l'utilisateur
    public Task<List<Movie>> GetByGenreNameAsync(string genreName) =>
        _movies.Query()
            .Include(m => m.Genre)
            .Where(m => m.Genre!.Name == genreName)
            .OrderBy(m => m.Name)
            .ToListAsync();

    // 2. Tous les films par nom, puis par genre
    public Task<List<Movie>> GetAllSortedAsync() =>
        _movies.Query()
            .Include(m => m.Genre)
            .OrderBy(m => m.Name)
            .ThenBy(m => m.Genre!.Name)
            .ToListAsync();

    // 3. Films par GenreId
    public Task<List<Movie>> GetByGenreIdAsync(Guid genreId) => _movies.GetByGenreAsync(genreId);

    // 4. Films disponibles d'un genre, avec tri et pagination
    public Task<PagedList<Movie>> GetAvailableByGenreAsync(Guid genreId, string? sortOrder, int page, int pageSize) =>
        ToPagedListAsync(AvailableByGenre(genreId, sortOrder), page, pageSize);

    public string GetAvailableByGenreSql(Guid genreId, string? sortOrder, int page, int pageSize) =>
        AvailableByGenre(genreId, sortOrder)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToQueryString();

    private IQueryable<Movie> AvailableByGenre(Guid genreId, string? sortOrder) =>
        Sort(_movies.Query()
                .Include(m => m.Genre)
                .Where(m => m.GenreId == genreId && m.IsAvailable),
            sortOrder);

    // Version volontairement mauvaise : après ToListAsync(), le filtre, le tri et la pagination se font en mémoire
    public async Task<List<Movie>> GetAvailableByGenreTooEarlyAsync(Guid genreId, string? sortOrder, int page, int pageSize)
    {
        var all = await _movies.Query().Include(m => m.Genre).ToListAsync();

        return Sort(all.AsQueryable().Where(m => m.GenreId == genreId && m.IsAvailable), sortOrder)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToList();
    }

    public string GetAvailableByGenreTooEarlySql() =>
        _movies.Query().Include(m => m.Genre).ToQueryString();

    // 5. Projection sans exposer l'entité Movie
    public Task<List<MovieListItemVm>> GetMovieListAsync() =>
        _movies.Query()
            .OrderBy(m => m.Name)
            .Select(m => new MovieListItemVm
            {
                Name = m.Name,
                GenreName = m.Genre!.Name,
                IsAvailable = m.IsAvailable
            })
            .ToListAsync();

    // 7. Filtres optionnels : la requête n'est envoyée qu'au ToListAsync()
    public Task<List<Movie>> SearchAsync(string? keyword, Guid? genreId, bool onlyAvailable)
    {
        IQueryable<Movie> query = _movies.Query().Include(m => m.Genre);

        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var word = keyword.Trim().ToLower();
            query = query.Where(m => m.Name.ToLower().Contains(word));
        }
        if (genreId != null)
            query = query.Where(m => m.GenreId == genreId);
        if (onlyAvailable)
            query = query.Where(m => m.IsAvailable);

        return query.OrderBy(m => m.Name).ToListAsync();
    }

    // 10. Films les plus loués : comptage dans la base location, puis titres dans le catalogue
    public async Task<List<MovieRentalCountVm>> GetMostRentedMoviesAsync(int top)
    {
        var counts = await _rentals.Query()
            .GroupBy(r => r.MovieId)
            .Select(g => new { MovieId = g.Key, Count = g.Count() })
            .OrderByDescending(x => x.Count)
            .ThenBy(x => x.MovieId)
            .Take(top)
            .ToListAsync();

        var ids = counts.Select(x => x.MovieId).ToList();
        var titles = await _movies.Query()
            .Where(m => ids.Contains(m.Id))
            .ToDictionaryAsync(m => m.Id, m => m.Name);

        return counts
            .Select(x => new MovieRentalCountVm
            {
                MovieTitle = titles.GetValueOrDefault(x.MovieId, "Film supprimé"),
                RentalCount = x.Count
            })
            .ToList();
    }

    // 11. Films jamais loués : les Id loués viennent de l'autre base
    public async Task<List<Movie>> GetNeverRentedMoviesAsync()
    {
        var rentedIds = await _rentals.Query().Select(r => r.MovieId).Distinct().ToListAsync();

        return await _movies.Query()
            .Include(m => m.Genre)
            .Where(m => !rentedIds.Contains(m.Id))
            .OrderBy(m => m.Name)
            .ToListAsync();
    }

    // ---------- Tri et pagination ----------

    private static IQueryable<Movie> Sort(IQueryable<Movie> query, string? sortOrder)
    {
        var sorted = sortOrder switch
        {
            "name_desc"  => query.OrderByDescending(m => m.Name),
            "genre_asc"  => query.OrderBy(m => m.Genre!.Name),
            "genre_desc" => query.OrderByDescending(m => m.Genre!.Name),
            _            => query.OrderBy(m => m.Name)
        };
        return sorted.ThenBy(m => m.Id); // ordre stable entre les pages
    }

    private static async Task<PagedList<Movie>> ToPagedListAsync(IQueryable<Movie> query, int page, int pageSize)
    {
        pageSize = Math.Clamp(pageSize, 1, 50);
        var total = await query.CountAsync();
        var totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize));
        page = Math.Clamp(page, 1, totalPages);

        return new PagedList<Movie>
        {
            Items = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(),
            Page = page,
            PageSize = pageSize,
            TotalPages = totalPages
        };
    }
}
