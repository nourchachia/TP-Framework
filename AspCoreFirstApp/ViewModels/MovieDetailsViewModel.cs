using AspCoreFirstApp.Models;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace AspCoreFirstApp.ViewModels;

public class MovieDetailsViewModel
{
    public Movie Movie { get; set; } = new();                       // SQL Server (catalogue)
    public List<Review> Reviews { get; set; } = new();              // MongoDB
    public double? AverageRating { get; set; }                      // MongoDB (agrégation)
    public string? ReviewsError { get; set; }                       // si MongoDB est injoignable
    public List<SelectListItem> Customers { get; set; } = new();    // SQL Server (location)
}
