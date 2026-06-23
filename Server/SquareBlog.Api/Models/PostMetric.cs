using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace SquareBlog.Api.Models;

public class PostMetric
{
    [BsonId]
    public int Id { get; set; }

    [BsonRepresentation(BsonType.ObjectId)]
    public string PostId { get; set; } = string.Empty;

    public int Views { get; set; }

    public int Reads { get; set; }
}
