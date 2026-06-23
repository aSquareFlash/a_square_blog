namespace SquareBlog.Api.Models;

public class HomeResponse
{
    public BlogPost? HeroPost { get; set; }

    public List<BlogPost> FeaturedPosts { get; set; } = [];

    public List<BlogPost> TrendingPosts { get; set; } = [];

    public List<CategorySummary> Categories { get; set; } = [];

    public int TotalPosts { get; set; }

    public int TotalViews { get; set; }

    public int TotalReads { get; set; }
}
