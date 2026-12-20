using AspCoreFirstApp.Models;
using Microsoft.Extensions.Options;
using MongoDB.Driver;

namespace AspCoreFirstApp.Services;

public class MongoSettings
{
    public string ConnectionString { get; set; } = string.Empty;
    public string DatabaseName { get; set; } = string.Empty;
}

public class ReviewService
{
    private readonly IMongoCollection<Review> _reviews;

    public ReviewService(IOptions<MongoSettings> options)
    {
        var settings = MongoClientSettings.FromConnectionString(options.Value.ConnectionString);
        settings.ServerSelectionTimeout = TimeSpan.FromSeconds(3);   // échoue vite si MongoDB est arrêté
        var client = new MongoClient(settings);
        var db = client.GetDatabase(options.Value.DatabaseName);
        _reviews = db.GetCollection<Review>("reviews");   // créée automatiquement à la 1re écriture
    }

    // Tous les avis d'un film
    public Task<List<Review>> GetByMovieAsync(int movieId) =>
        _reviews.Find(r => r.MovieId == movieId)
                .SortByDescending(r => r.CreatedAt)
                .ToListAsync();

    // Insérer un avis
    public Task AddAsync(Review review) => _reviews.InsertOneAsync(review);
}
