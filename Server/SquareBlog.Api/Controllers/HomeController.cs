using Microsoft.AspNetCore.Mvc;
using SquareBlog.Api.Services;

namespace SquareBlog.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class HomeController : ControllerBase
{
    private readonly BlogRepository _repository;

    public HomeController(BlogRepository repository)
    {
        _repository = repository;
    }

    [HttpGet]
    public async Task<IActionResult> Get()
    {
        var response = await _repository.GetHomeAsync();
        return Ok(response);
    }
}
