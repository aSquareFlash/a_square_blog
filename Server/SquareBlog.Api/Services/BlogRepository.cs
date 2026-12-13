using Microsoft.Extensions.Options;
using MongoDB.Driver;
using SquareBlog.Api.Contracts;
using SquareBlog.Api.Models;
using SquareBlog.Api.Options;

namespace SquareBlog.Api.Services;

public enum UpdatePostResult
{
    NotFound,
    Forbidden,
    Updated
}

public enum DeletePostResult
{
    NotFound,
    Forbidden,
    Deleted
}

public class BlogRepository
{
    private static readonly string[] Categories =
    [
        "Tech",
        "AI",
        "Software Development",
        "Car",
        "Sports",
        "Geography",
        "Politics",
        "Economy"
    ];

    private static readonly string[] Languages = ["English", "Bangla"];

    private readonly IMongoCollection<BlogPost> _posts;
    private readonly IMongoCollection<PostMetric> _metrics;
    private readonly IMongoCollection<CounterSequence> _counters;

    public BlogRepository(IOptions<MongoDbOptions> options)
    {
        var settings = options.Value;
        var client = new MongoClient(settings.ConnectionString);
        var database = client.GetDatabase(settings.DatabaseName);
        _posts = database.GetCollection<BlogPost>(settings.PostsCollectionName);
        _metrics = database.GetCollection<PostMetric>(settings.PostMetricsCollectionName);
        _counters = database.GetCollection<CounterSequence>(settings.CountersCollectionName);
    }

    public async Task<List<BlogPost>> GetPostsAsync(string? category = null)
    {
        var filter = string.IsNullOrWhiteSpace(category)
            ? Builders<BlogPost>.Filter.Empty
            : Builders<BlogPost>.Filter.Eq(post => post.Category, NormalizeCategory(category));

        var posts = await _posts.Find(filter)
            .SortByDescending(post => post.PublishedAtUtc)
            .ToListAsync();

        return await MergeMetricsAsync(posts);
    }

    public async Task<BlogPost?> GetBySlugAsync(string slug)
    {
        var post = await _posts.Find(post => post.Slug == slug).FirstOrDefaultAsync();
        if (post is null)
        {
            return null;
        }

        return await ApplyMetricsAsync(post);
    }

    public async Task<HomeResponse> GetHomeAsync()
    {
        var posts = await GetPostsAsync();

        var categories = posts
            .GroupBy(post => post.Category)
            .OrderBy(group => Array.IndexOf(Categories, group.Key))
            .Select(group => new CategorySummary
            {
                Category = group.Key,
                Count = group.Count(),
                HighlightPost = group.OrderByDescending(post => post.ViewCount).FirstOrDefault(),
                TopPosts = group.OrderByDescending(post => post.PublishedAtUtc).Take(3).ToList()
            })
            .ToList();

        return new HomeResponse
        {
            HeroPost = posts
                .OrderByDescending(post => post.IsFeatured)
                .ThenByDescending(post => post.ViewCount)
                .FirstOrDefault(),
            FeaturedPosts = posts
                .Where(post => post.IsFeatured)
                .Take(4)
                .ToList(),
            TrendingPosts = posts
                .Where(post => post.IsTrending)
                .OrderByDescending(post => post.ViewCount)
                .Take(5)
                .ToList(),
            Categories = categories,
            TotalPosts = posts.Count,
            TotalViews = posts.Sum(post => post.ViewCount),
            TotalReads = posts.Sum(post => post.ReadCount)
        };
    }

    public async Task<BlogPost> CreateAsync(CreatePostRequest request, string author)
    {
        var post = await MapRequestAsync(request, author);
        await _posts.InsertOneAsync(post);
        await CreateMetricAsync(post.Id);
        return post;
    }

    public async Task<UpdatePostResult> UpdateAsync(string id, CreatePostRequest request, string author, bool canManageAll = false)
    {
        var existing = await _posts.Find(post => post.Id == id).FirstOrDefaultAsync();
        if (existing is null)
        {
            return UpdatePostResult.NotFound;
        }

        if (!canManageAll && !string.Equals(existing.Author, author, StringComparison.OrdinalIgnoreCase))
        {
            return UpdatePostResult.Forbidden;
        }

        var slug = await BuildUniqueSlugAsync(request.Title, id);
        var update = Builders<BlogPost>.Update
            .Set(post => post.Title, request.Title.Trim())
            .Set(post => post.Slug, slug)
            .Set(post => post.Category, NormalizeCategory(request.Category))
            .Set(post => post.Language, NormalizeLanguage(request.Language))
            .Set(post => post.Excerpt, request.Excerpt.Trim())
            .Set(post => post.Content, request.Content.Trim())
            .Set(post => post.Author, author.Trim())
            .Set(post => post.CoverImageUrl, request.CoverImageUrl.Trim())
            .Set(post => post.ReadingTime, NormalizeReadingTime(request.ReadingTime, request.Content))
            .Set(post => post.IsFeatured, request.IsFeatured)
            .Set(post => post.IsTrending, request.IsTrending);

        var result = await _posts.UpdateOneAsync(post => post.Id == id, update);
        return result.MatchedCount > 0 ? UpdatePostResult.Updated : UpdatePostResult.NotFound;
    }

    public async Task<DeletePostResult> DeleteAsync(string id, string author, bool canManageAll = false)
    {
        var existing = await _posts.Find(post => post.Id == id).FirstOrDefaultAsync();
        if (existing is null)
        {
            return DeletePostResult.NotFound;
        }

        if (!canManageAll && !string.Equals(existing.Author, author, StringComparison.OrdinalIgnoreCase))
        {
            return DeletePostResult.Forbidden;
        }

        var result = await _posts.DeleteOneAsync(post => post.Id == id);
        await _metrics.DeleteOneAsync(metric => metric.PostId == id);
        return result.DeletedCount > 0 ? DeletePostResult.Deleted : DeletePostResult.NotFound;
    }

    public async Task<PostMetricResponse?> GetMetricBySlugAsync(string slug)
    {
        var post = await _posts.Find(item => item.Slug == slug).FirstOrDefaultAsync();
        if (post?.Id is null)
        {
            return null;
        }

        var metric = await EnsureMetricAsync(post.Id);
        return MapMetric(metric);
    }

    public async Task<PostMetricResponse?> TrackViewBySlugAsync(string slug)
    {
        var post = await _posts.Find(item => item.Slug == slug).FirstOrDefaultAsync();
        if (post?.Id is null)
        {
            return null;
        }

        await EnsureMetricAsync(post.Id);
        var update = Builders<PostMetric>.Update.Inc(metric => metric.Views, 1);
        var metric = await _metrics.FindOneAndUpdateAsync(
            item => item.PostId == post.Id,
            update,
            new FindOneAndUpdateOptions<PostMetric> { ReturnDocument = ReturnDocument.After });

        return MapMetric(metric);
    }

    public async Task<PostMetricResponse?> TrackReadBySlugAsync(string slug)
    {
        var post = await _posts.Find(item => item.Slug == slug).FirstOrDefaultAsync();
        if (post?.Id is null)
        {
            return null;
        }

        await EnsureMetricAsync(post.Id);
        var update = Builders<PostMetric>.Update.Inc(metric => metric.Reads, 1);
        var metric = await _metrics.FindOneAndUpdateAsync(
            item => item.PostId == post.Id,
            update,
            new FindOneAndUpdateOptions<PostMetric> { ReturnDocument = ReturnDocument.After });

        return MapMetric(metric);
    }

    public async Task SeedIfEmptyAsync()
    {
        var count = await _posts.CountDocumentsAsync(Builders<BlogPost>.Filter.Empty);
        if (count > 0)
        {
            await RepairCorruptedBanglaSeedsAsync();
            return;
        }

        var posts = BuildSeedPosts();
        await _posts.InsertManyAsync(posts);

        foreach (var post in posts.Where(item => !string.IsNullOrWhiteSpace(item.Id)))
        {
          await CreateMetricAsync(post.Id, post.ViewCount, post.ReadCount);
        }
    }

    private async Task RepairCorruptedBanglaSeedsAsync()
    {
        var corrupted = await _posts.Find(post =>
            post.Language == "Bangla" && post.Title.Contains("???")).ToListAsync();

        if (corrupted.Count == 0)
        {
            return;
        }

        var cleanBanglaSeeds = BuildSeedPosts()
            .Where(seed => seed.Language == "Bangla")
            .ToDictionary(seed => seed.Category, StringComparer.OrdinalIgnoreCase);

        foreach (var broken in corrupted)
        {
            if (string.IsNullOrWhiteSpace(broken.Id) || !cleanBanglaSeeds.TryGetValue(broken.Category, out var replacement))
            {
                continue;
            }

            var update = Builders<BlogPost>.Update
                .Set(post => post.Title, replacement.Title)
                .Set(post => post.Slug, replacement.Slug)
                .Set(post => post.Excerpt, replacement.Excerpt)
                .Set(post => post.Content, replacement.Content)
                .Set(post => post.ReadingTime, replacement.ReadingTime);

            await _posts.UpdateOneAsync(post => post.Id == broken.Id, update);
        }
    }

    private async Task<BlogPost> MapRequestAsync(CreatePostRequest request, string author)
    {
        return new BlogPost
        {
            Title = request.Title.Trim(),
            Slug = await BuildUniqueSlugAsync(request.Title),
            Category = NormalizeCategory(request.Category),
            Language = NormalizeLanguage(request.Language),
            Excerpt = request.Excerpt.Trim(),
            Content = request.Content.Trim(),
            Author = author.Trim(),
            CoverImageUrl = request.CoverImageUrl.Trim(),
            ReadingTime = NormalizeReadingTime(request.ReadingTime, request.Content),
            IsFeatured = request.IsFeatured,
            IsTrending = request.IsTrending,
            ReadCount = 0,
            PublishedAtUtc = DateTime.UtcNow
        };
    }

    private async Task<List<BlogPost>> MergeMetricsAsync(List<BlogPost> posts)
    {
        if (posts.Count == 0)
        {
            return posts;
        }

        var postIds = posts.Where(post => !string.IsNullOrWhiteSpace(post.Id)).Select(post => post.Id!).ToList();
        var metrics = await _metrics.Find(metric => postIds.Contains(metric.PostId)).ToListAsync();
        var lookup = metrics.ToDictionary(metric => metric.PostId, metric => metric);

        foreach (var post in posts)
        {
            if (post.Id is not null && lookup.TryGetValue(post.Id, out var metric))
            {
                post.ViewCount = metric.Views;
                post.ReadCount = metric.Reads;
            }
        }

        return posts;
    }

    private async Task<BlogPost> ApplyMetricsAsync(BlogPost post)
    {
        if (string.IsNullOrWhiteSpace(post.Id))
        {
            return post;
        }

        var metric = await EnsureMetricAsync(post.Id);
        post.ViewCount = metric.Views;
        post.ReadCount = metric.Reads;
        return post;
    }

    private async Task<PostMetric> EnsureMetricAsync(string postId)
    {
        var existing = await _metrics.Find(metric => metric.PostId == postId).FirstOrDefaultAsync();
        if (existing is not null)
        {
            return existing;
        }

        return await CreateMetricAsync(postId);
    }

    private async Task<PostMetric> CreateMetricAsync(string? postId, int views = 0, int reads = 0)
    {
        if (string.IsNullOrWhiteSpace(postId))
        {
            throw new InvalidOperationException("Post id is required to create metrics.");
        }

        var metric = new PostMetric
        {
            Id = await GetNextSequenceValueAsync("post_metrics"),
            PostId = postId,
            Views = Math.Max(0, views),
            Reads = Math.Max(0, reads)
        };

        await _metrics.InsertOneAsync(metric);
        return metric;
    }

    private async Task<int> GetNextSequenceValueAsync(string counterName)
    {
        var update = Builders<CounterSequence>.Update.Inc(counter => counter.SequenceValue, 1);
        var counter = await _counters.FindOneAndUpdateAsync(
            item => item.Id == counterName,
            update,
            new FindOneAndUpdateOptions<CounterSequence>
            {
                IsUpsert = true,
                ReturnDocument = ReturnDocument.After
            });

        return counter.SequenceValue;
    }

    private static PostMetricResponse MapMetric(PostMetric metric)
    {
        return new PostMetricResponse
        {
            Id = metric.Id,
            PostId = metric.PostId,
            Views = metric.Views,
            Reads = metric.Reads
        };
    }

    private static string NormalizeCategory(string category)
    {
        var match = Categories.FirstOrDefault(item =>
            string.Equals(item, category?.Trim(), StringComparison.OrdinalIgnoreCase));

        return match ?? "Tech";
    }

    private static string NormalizeLanguage(string? language)
    {
        var match = Languages.FirstOrDefault(item =>
            string.Equals(item, language?.Trim(), StringComparison.OrdinalIgnoreCase));

        return match ?? "English";
    }

    private static string BuildSlug(string title)
    {
        var chars = title
            .ToLowerInvariant()
            .Select(ch => char.IsLetterOrDigit(ch) ? ch : '-')
            .ToArray();

        var raw = new string(chars);
        while (raw.Contains("--", StringComparison.Ordinal))
        {
            raw = raw.Replace("--", "-", StringComparison.Ordinal);
        }

        return raw.Trim('-');
    }

    private async Task<string> BuildUniqueSlugAsync(string title, string? existingId = null)
    {
        var baseSlug = BuildSlug(title);
        if (string.IsNullOrWhiteSpace(baseSlug))
        {
            baseSlug = $"post-{Guid.NewGuid():N}"[..13];
        }

        var slug = baseSlug;
        var suffix = 2;

        while (await SlugExistsAsync(slug, existingId))
        {
            slug = $"{baseSlug}-{suffix}";
            suffix++;
        }

        return slug;
    }

    private async Task<bool> SlugExistsAsync(string slug, string? existingId = null)
    {
        var filter = Builders<BlogPost>.Filter.Eq(post => post.Slug, slug);

        if (!string.IsNullOrWhiteSpace(existingId))
        {
            filter &= Builders<BlogPost>.Filter.Ne(post => post.Id, existingId);
        }

        return await _posts.Find(filter).AnyAsync();
    }

    private static string NormalizeReadingTime(string? readingTime, string content)
    {
        if (!string.IsNullOrWhiteSpace(readingTime))
        {
            return readingTime.Trim();
        }

        var words = content
            .Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Length;

        var minutes = Math.Max(1, (int)Math.Ceiling(words / 180d));
        return $"{minutes} min read";
    }

    private static List<BlogPost> BuildSeedPosts()
    {
        return
        [
            new BlogPost
            {
                Title = "AI chips are redrawing the global tech supply map",
                Slug = "ai-chips-are-redrawing-the-global-tech-supply-map",
                Category = "Tech",
                Language = "English",
                Excerpt = "Chip strategy, cloud demand, and device-side AI are creating a new race for market control.",
                Content = "From data centers to handheld devices, AI acceleration is no longer a niche investment. Companies are redesigning supply chains around high-bandwidth memory, custom silicon, and faster deployment cycles.",
                Author = "Editorial Desk",
                CoverImageUrl = "https://images.unsplash.com/photo-1518770660439-4636190af475?auto=format&fit=crop&w=1200&q=80",
                ReadingTime = "6 min read",
                IsFeatured = true,
                IsTrending = true,
                ViewCount = 2840,
                PublishedAtUtc = DateTime.UtcNow.AddDays(-1)
            },
            new BlogPost
            {
                Title = "বৈদ্যুতিক গাড়ির ব্যাটারি প্রযুক্তি ও অটোপাইলট যেভাবে সড়ক বদলে দিচ্ছে",
                Slug = "ev-battery-and-autopilot-changing-roads-bn",
                Category = "Car",
                Language = "Bangla",
                Excerpt = "দ্রুত চার্জিং, সলিড-স্টেট ব্যাটারি এবং স্মার্ট ড্রাইভিং সিস্টেম নিয়ে অটোমোবাইল শিল্পের নতুন দৌড়।",
                Content = "আধুনিক অটোমোবাইল খাতে এখন সবচেয়ে বড় প্রতিযোগিতা চলছে ব্যাটারির স্থায়িত্ব, দ্রুত চার্জিং এবং কৃত্রিম বুদ্ধিমত্তানির্ভর নিরাপত্তা ফিচার নিয়ে। নির্মাতারা এখন এমন হালকা ও টেকসই প্ল্যাটফর্ম তৈরি করছে যা একবার চার্জেই দীর্ঘ পথ পাড়ি দিতে সক্ষম।",
                Author = "Mobility Editor",
                CoverImageUrl = "https://images.unsplash.com/photo-1492144534655-ae79c964c9d7?auto=format&fit=crop&w=1200&q=80",
                ReadingTime = "৪ মিনিট",
                IsFeatured = true,
                IsTrending = false,
                ViewCount = 1940,
                PublishedAtUtc = DateTime.UtcNow.AddDays(-2)
            },
            new BlogPost
            {
                Title = "Title races now hinge on squad depth more than star power",
                Slug = "title-races-now-hinge-on-squad-depth-more-than-star-power",
                Category = "Sports",
                Language = "English",
                Excerpt = "Data-driven rotation plans are making the difference during long, high-pressure seasons.",
                Content = "Elite clubs are leaning on sports science, load management, and matchup-specific tactics to stay competitive from start to finish.",
                Author = "Sports Bureau",
                CoverImageUrl = "https://images.unsplash.com/photo-1547347298-4074fc3086f0?auto=format&fit=crop&w=1200&q=80",
                ReadingTime = "4 min read",
                IsFeatured = false,
                IsTrending = true,
                ViewCount = 2210,
                PublishedAtUtc = DateTime.UtcNow.AddDays(-3)
            },
            new BlogPost
            {
                Title = "নদীমাতৃক বদ্বীপ অঞ্চলের ভৌগোলিক পরিবর্তন ও জলবায়ু প্রভাব",
                Slug = "delta-geography-and-climate-shift-bn",
                Category = "Geography",
                Language = "Bangla",
                Excerpt = "নদীর গতিপথ, পলি জমা এবং উপকূলীয় অঞ্চলের ভূপ্রকৃতিতে সময়ের সাথে আসা পরিবর্তনের বিশ্লেষণ।",
                Content = "দক্ষিণ এশিয়ার বদ্বীপ অঞ্চলগুলোর ভূগোল প্রতিনিয়ত নদী প্রবাহ ও জলবায়ু পরিবর্তনের সাথে সাথে বদলে যাচ্ছে। স্যাটেলাইট ম্যাপিং ও আধুনিক ভৌগোলিক তথ্য ব্যবস্থা এখন দুর্যোগ মোকাবিলায় গুরুত্বপূর্ণ ভূমিকা রাখছে।",
                Author = "Atlas Team",
                CoverImageUrl = "https://images.unsplash.com/photo-1473448912268-2022ce9509d8?auto=format&fit=crop&w=1200&q=80",
                ReadingTime = "৫ মিনিট",
                IsFeatured = true,
                IsTrending = false,
                ViewCount = 1620,
                PublishedAtUtc = DateTime.UtcNow.AddDays(-4)
            },
            new BlogPost
            {
                Title = "Coalition politics is reshaping campaign messaging",
                Slug = "coalition-politics-is-reshaping-campaign-messaging",
                Category = "Politics",
                Language = "English",
                Excerpt = "Modern campaign teams are optimizing for fragmented audiences and faster news cycles.",
                Content = "Political messaging is becoming more modular, more local, and more responsive to rapid shifts in public sentiment across digital platforms.",
                Author = "Policy Watch",
                CoverImageUrl = "https://images.unsplash.com/photo-1529107386315-e1a2ed48a620?auto=format&fit=crop&w=1200&q=80",
                ReadingTime = "6 min read",
                IsFeatured = false,
                IsTrending = true,
                ViewCount = 1760,
                PublishedAtUtc = DateTime.UtcNow.AddDays(-5)
            },
            new BlogPost
            {
                Title = "বৈশ্বিক সরবরাহ ব্যবস্থা ও নতুন বাজার অর্থনীতির সমীকরণ",
                Slug = "global-supply-chain-and-emerging-economy-bn",
                Category = "Economy",
                Language = "Bangla",
                Excerpt = "আন্তর্জাতিক বাণিজ্য রুট, ডিজিটাল পেমেন্ট এবং স্থানীয় শিল্পের বিকাশে অর্থনীতির নতুন গতিপথ।",
                Content = "বিশ্ব অর্থনীতিতে উৎপাদন কেন্দ্রের বিকেন্দ্রীকরণ ও প্রযুক্তি খাতে বিনিয়োগ উদীয়মান দেশগুলোর জন্য নতুন সুযোগ তৈরি করছে। দ্রুত লজিস্টিকস এবং দক্ষ মানবসম্পদ এখন প্রতিযোগিতায় টিকে থাকার মূল চাবিকাঠি।",
                Author = "Market Analyst",
                CoverImageUrl = "https://images.unsplash.com/photo-1520607162513-77705c0f0d4a?auto=format&fit=crop&w=1200&q=80",
                ReadingTime = "৫ মিনিট",
                IsFeatured = true,
                IsTrending = true,
                ViewCount = 2480,
                PublishedAtUtc = DateTime.UtcNow.AddDays(-6)
            },
            new BlogPost
            {
                Title = "Compact robots are quietly becoming the next workplace platform",
                Slug = "compact-robots-are-quietly-becoming-the-next-workplace-platform",
                Category = "Tech",
                Language = "English",
                Excerpt = "Automation is shifting from giant factory floors to flexible, service-friendly environments.",
                Content = "Smaller form factors, stronger sensors, and cheaper training data are moving robotics into retail, logistics, and healthcare workflows.",
                Author = "Editorial Desk",
                CoverImageUrl = "https://images.unsplash.com/photo-1485827404703-89b55fcc595e?auto=format&fit=crop&w=1200&q=80",
                ReadingTime = "4 min read",
                IsFeatured = false,
                IsTrending = true,
                ViewCount = 2015,
                PublishedAtUtc = DateTime.UtcNow.AddDays(-7)
            },
            new BlogPost
            {
                Title = "আধুনিক ওয়েব অ্যাপ্লিকেশনে অ্যাঙ্গুলার এবং মঙ্গোডিবি আর্কিটেকচার",
                Slug = "modern-angular-and-mongodb-architecture-bn",
                Category = "Tech",
                Language = "Bangla",
                Excerpt = "দ্রুত ও স্কেলেবল ব্লগ প্ল্যাটফর্ম তৈরিতে ফ্রন্টএন্ড স্টেট ম্যানেজমেন্ট ও MongoDB ডেটা মডেলের ব্যবহার।",
                Content = "একটি আধুনিক ব্লগ সিস্টেম বানাতে ফ্রন্টএন্ডে দ্রুত রেন্ডারিংয়ের পাশাপাশি ব্যাকএন্ডে নমনীয় ডেটাবেজ কাঠামো জরুরি। ASP.NET Core এবং MongoDB একসাথে ব্যবহার করলে পারফরম্যান্স ও স্কেলেবিলিটি দুটোই সহজে পাওয়া যায়।",
                Author = "Editorial Desk",
                CoverImageUrl = "https://images.unsplash.com/photo-1516321318423-f06f85e504b3?auto=format&fit=crop&w=1200&q=80",
                ReadingTime = "৪ মিনিট",
                IsFeatured = false,
                IsTrending = true,
                ViewCount = 1350,
                PublishedAtUtc = DateTime.UtcNow.AddDays(-8)
            }
        ];
    }
}
