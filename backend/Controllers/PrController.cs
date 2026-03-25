using AICodeReview.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace AICodeReview.Controllers;

[ApiController]
[Route("api/prs")]
public class PrController : ControllerBase
{
    private readonly IAzureDevOpsService _azureDevOps;
    private readonly ILogger<PrController> _logger;

    public PrController(IAzureDevOpsService azureDevOps, ILogger<PrController> logger)
    {
        _azureDevOps = azureDevOps;
        _logger = logger;
    }

    /// <summary>GET /api/prs - Get all active pull requests</summary>
    [HttpGet]
    public async Task<IActionResult> GetActivePrs()
    {
        _logger.LogInformation("Fetching active PRs");
        var prs = await _azureDevOps.GetActivePullRequestsAsync();
        return Ok(new { success = true, data = prs, count = prs.Count });
    }

    /// <summary>GET /api/prs/{id} - Get a specific PR by ID</summary>
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetPr(int id)
    {
        var pr = await _azureDevOps.GetPullRequestByIdAsync(id);
        return Ok(new { success = true, data = pr });
    }

    /// <summary>GET /api/prs/{id}/files - Get changed files for a PR</summary>
    [HttpGet("{id:int}/files")]
    public async Task<IActionResult> GetChangedFiles(int id)
    {
        var files = await _azureDevOps.GetChangedFilesAsync(id);
        return Ok(new { success = true, data = files, count = files.Count });
    }
}
