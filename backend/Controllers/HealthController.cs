using Microsoft.AspNetCore.Mvc;

namespace AICodeReview.Controllers;

[ApiController]
[Route("api/[controller]")]
public class HealthController : ControllerBase
{
    [HttpGet]
    public IActionResult Get()
    {
        return Ok(new
        {
            status = "healthy",
            service = "AI Code Review Platform",
            version = "1.0.0",
            timestamp = DateTime.UtcNow
        });
    }
}
