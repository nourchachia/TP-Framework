using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace AspCoreFirstApp.Models;

public class Review
{
    [BsonId, BsonRepresentation(BsonType.ObjectId)]
    public string? Id { get; set; }

    public int MovieId { get; set; }                 // référence vers SQL Server
    public string Author { get; set; } = string.Empty;
    public int Rating { get; set; }
    public string? Comment { get; set; }
    public List<string> Tags { get; set; } = new();
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [BsonExtraElements]                               // champs libres non prévus
    public BsonDocument? Extra { get; set; }
}