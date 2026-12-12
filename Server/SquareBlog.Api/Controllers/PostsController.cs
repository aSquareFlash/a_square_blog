using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SquareBlog.Api.Contracts;
using SquareBlog.Api.Models;
using SquareBlog.Api.Services;

namespace SquareBlog.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class PostsController : ControllerBase
{
    private readonly BlogRepository _repository;

    public PostsController(BlogRepository repository)
    {
        _repository = repository;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] string? category)
    {
        var posts = await _repository.GetPostsAsync(category);
        return Ok(posts);
    }

    [HttpGet("{slug}")]
    public async Task<IActionResult> GetOne(string slug)
    {
        var post = await _repository.GetBySlugAsync(slug);
        return post is null ? NotFound() : Ok(post);
    }

    [HttpGet("{slug}/metrics")]
    public async Task<IActionResult> GetMetrics(string slug)
    {
        var metrics = await _repository.GetMetricBySlugAsync(slug);
        return metrics is null ? NotFound() : Ok(metrics);
    }

    [HttpPost("{slug}/track-view")]
    public async Task<IActionResult> TrackView(string slug)
    {
        var metrics = await _repository.TrackViewBySlugAsync(slug);
        return metrics is null ? NotFound() : Ok(metrics);
    }

    [HttpPost("{slug}/track-read")]
    public async Task<IActionResult> TrackRead(string slug)
    {
        var metrics = await _repository.TrackReadBySlugAsync(slug);
        return metrics is null ? NotFound() : Ok(metrics);
    }

    [HttpPost]
    [Authorize(Policy = "CanWritePosts")]
    public async Task<IActionResult> Create([FromBody] CreatePostRequest request)
    {
        if (!HasRequiredValues(request))
        {
            ModelState.AddModelError("post", "Title, category, excerpt, content, author, and a valid cover image are required.");
            return ValidationProblem(ModelState);
        }

        var author = User.FindFirstValue(ClaimTypes.Name) ?? User.FindFirstValue(JwtRegisteredClaimNames.UniqueName);
        if (string.IsNullOrWhiteSpace(author))
        {
            return Unauthorized();
        }

        var post = await _repository.CreateAsync(request, author);
        return CreatedAtAction(nameof(GetOne), new { slug = post.Slug }, post);
    }

    [HttpPut("{id}")]
    [Authorize(Policy = "CanWritePosts")]
    public async Task<IActionResult> Update(string id, [FromBody] CreatePostRequest request)
    {
        if (!HasRequiredValues(request))
        {
            ModelState.AddModelError("post", "Title, category, excerpt, content, author, and a valid cover image are required.");
            return ValidationProblem(ModelState);
        }

        var author = User.FindFirstValue(ClaimTypes.Name) ?? User.FindFirstValue(JwtRegisteredClaimNames.UniqueName);
        if (string.IsNullOrWhiteSpace(author))
        {
            return Unauthorized();
        }

        var updated = await _repository.UpdateAsync(id, request, author, IsAdmin());
        return updated switch
        {
            UpdatePostResult.Updated => NoContent(),
            UpdatePostResult.Forbidden => Forbid(),
            _ => NotFound()
        };
    }

    [HttpDelete("{id}")]
    [Authorize(Policy = "CanModeratePosts")]
    public async Task<IActionResult> Delete(string id)
    {
        var author = User.FindFirstValue(ClaimTypes.Name) ?? User.FindFirstValue(JwtRegisteredClaimNames.UniqueName);
        if (string.IsNullOrWhiteSpace(author))
        {
            return Unauthorized();
        }

        var deleted = await _repository.DeleteAsync(id, author, IsAdmin());
        return deleted switch
        {
            DeletePostResult.Deleted => NoContent(),
            DeletePostResult.Forbidden => Forbid(),
            _ => NotFound()
        };
    }

    private static bool HasRequiredValues(CreatePostRequest request)
    {
        return !string.IsNullOrWhiteSpace(request.Title)
            && !string.IsNullOrWhiteSpace(request.Category)
            && !string.IsNullOrWhiteSpace(request.Excerpt)
            && !string.IsNullOrWhiteSpace(request.Content)
            && !string.IsNullOrWhiteSpace(request.Author)
            && Uri.TryCreate(request.CoverImageUrl, UriKind.Absolute, out _);
    }

    private bool IsAdmin()
    {
        return User.IsInRole(AppRoles.Admin);
    }
}
