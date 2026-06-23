namespace SquareBlog.Api.Contracts;

public class PostMetricResponse
{
    public int Id { get; set; }

    public string PostId { get; set; } = string.Empty;

    public int Views { get; set; }

    public int Reads { get; set; }
}
