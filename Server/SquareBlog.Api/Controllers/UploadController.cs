using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using SquareBlog.Api.Options;

namespace SquareBlog.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class UploadController : ControllerBase
{
    private readonly CloudinaryOptions _cloudinary;

    public UploadController(IOptions<CloudinaryOptions> cloudinaryOptions)
    {
        _cloudinary = cloudinaryOptions.Value;
    }

    [HttpPost("signature")]
    [Authorize(Policy = "CanWritePosts")]
    public IActionResult CreateSignature()
    {
        if (string.IsNullOrWhiteSpace(_cloudinary.CloudName)
            || string.IsNullOrWhiteSpace(_cloudinary.ApiKey)
            || string.IsNullOrWhiteSpace(_cloudinary.ApiSecret))
        {
            return StatusCode(StatusCodes.Status503ServiceUnavailable, new
            {
                message = "Cloudinary is not configured. Set Cloudinary:CloudName, Cloudinary:ApiKey, and Cloudinary:ApiSecret."
            });
        }

        var timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        var folder = string.IsNullOrWhiteSpace(_cloudinary.Folder) ? "square-blog" : _cloudinary.Folder.Trim();
        var paramsToSign = $"folder={folder}&timestamp={timestamp}{_cloudinary.ApiSecret}";
        var hashBytes = SHA1.HashData(Encoding.UTF8.GetBytes(paramsToSign));
        var signature = Convert.ToHexStringLower(hashBytes);

        return Ok(new
        {
            cloudName = _cloudinary.CloudName,
            apiKey = _cloudinary.ApiKey,
            timestamp,
            folder,
            signature
        });
    }
}
