using AspCoreFirstApp.Models;

namespace AspCoreFirstApp.ViewModels;

// Résultats des requêtes du TP4 (la recherche, n°7, est dans Movie/Search)
public class LinqViewModel
{
    // Choix de l'utilisateur
    public Genre Genre { get; set; } = new();
    public int CustomerId { get; set; }
    public string? SortOrder { get; set; }

    public List<Movie> ByGenreName { get; set; } = new();
    public List<Movie> AllSorted { get; set; } = new();
    public List<Movie> ByGenreId { get; set; } = new();
    public PagedList<Movie> Available { get; set; } = new();
    public List<Movie> AvailableTooEarly { get; set; } = new();
    public string AvailableSql { get; set; } = "";
    public string AvailableTooEarlySql { get; set; } = "";
    public List<MovieListItemVm> MovieList { get; set; } = new();
    public List<GenreCountVm> CountByGenre { get; set; } = new();
    public bool CanDeleteGenre { get; set; }
    public List<RentalHistoryVm> LastRentals { get; set; } = new();
    public List<MovieRentalCountVm> MostRented { get; set; } = new();
    public List<Movie> NeverRented { get; set; } = new();
    public double AverageRentals { get; set; }
    public List<RentalHistoryVm> History { get; set; } = new();
}
