using MongoDB.Bson.Serialization.Attributes;

namespace SquareBlog.Api.Models;

public class CounterSequence
{
    [BsonId]
    public string Id { get; set; } = string.Empty;

    public int SequenceValue { get; set; }
}
