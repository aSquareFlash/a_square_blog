namespace SquareBlog.Api.Models;

public class CategorySummary
{
    public string Category { get; set; } = string.Empty;

    public int Count { get; set; }

    public BlogPost? HighlightPost { get; set; }

    public List<BlogPost> TopPosts { get; set; } = new();
}
