using System.ComponentModel.DataAnnotations;

namespace SquareBlog.Api.Contracts;

public class CreatePostRequest
{
    [Required]
    public string Title { get; set; } = string.Empty;

    [Required]
    public string Category { get; set; } = string.Empty;

    public string Language { get; set; } = "English";

    [Required]
    public string Excerpt { get; set; } = string.Empty;

    [Required]
    public string Content { get; set; } = string.Empty;

    [Required]
    public string Author { get; set; } = string.Empty;

    [Required]
    [Url]
    public string CoverImageUrl { get; set; } = string.Empty;

    public string ReadingTime { get; set; } = string.Empty;

    public bool IsFeatured { get; set; }

    public bool IsTrending { get; set; }
}
