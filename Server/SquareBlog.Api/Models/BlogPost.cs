using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace SquareBlog.Api.Models;

[BsonIgnoreExtraElements]
public class BlogPost
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string? Id { get; set; }

    public string Title { get; set; } = string.Empty;

    public string Slug { get; set; } = string.Empty;

    public string Category { get; set; } = string.Empty;

    public string Language { get; set; } = "English";

    public string Excerpt { get; set; } = string.Empty;

    public string Content { get; set; } = string.Empty;

    public string Author { get; set; } = string.Empty;

    public string CoverImageUrl { get; set; } = string.Empty;

    public string ReadingTime { get; set; } = string.Empty;

    public bool IsFeatured { get; set; }

    public bool IsTrending { get; set; }

    [BsonIgnore]
    public int ViewCount { get; set; }

    [BsonIgnore]
    public int ReadCount { get; set; }

    public DateTime PublishedAtUtc { get; set; }
}
