using AspCoreFirstApp.Models;

namespace AspCoreFirstApp.ViewModels;

public class MovieDetailsViewModel
{
    public Movie Movie { get; set; } = new();                       // SQL Server (catalogue)
    public List<Review> Reviews { get; set; } = new();              // MongoDB
    public double? AverageRating { get; set; }                      // MongoDB (agrégation)
    public string? ReviewsError { get; set; }                       // si MongoDB est injoignable
}
