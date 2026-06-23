namespace SquareBlog.Api.Options;

public class MongoDbOptions
{
    public const string SectionName = "MongoDb";

    public string ConnectionString { get; set; } = "mongodb://localhost:27017";

    public string DatabaseName { get; set; } = "square_blog_db";

    public string PostsCollectionName { get; set; } = "posts";

    public string UsersCollectionName { get; set; } = "users";

    public string PostMetricsCollectionName { get; set; } = "post_metrics";

    public string CountersCollectionName { get; set; } = "counters";
}
