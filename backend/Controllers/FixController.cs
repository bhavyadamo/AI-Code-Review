using AICodeReview.Models;
using AICodeReview.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace AICodeReview.Controllers;

[ApiController]
[Route("api/fixes")]
public class FixController : ControllerBase
{
    private readonly IAzureDevOpsService _azureDevOps;
    private readonly IAIReviewService _aiReview;
    private readonly ILogger<FixController> _logger;

    public FixController(
        IAzureDevOpsService azureDevOps,
        IAIReviewService aiReview,
        ILogger<FixController> logger)
    {
        _azureDevOps = azureDevOps;
        _aiReview = aiReview;
        _logger = logger;
    }

    /// <summary>POST /api/fixes/suggest - Get AI fix suggestion for a code snippet</summary>
    [HttpPost("suggest")]
    public async Task<IActionResult> SuggestFix([FromBody] FixSuggestionRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.FilePath))
            return BadRequest(new { success = false, message = "FilePath is required" });

        if (string.IsNullOrWhiteSpace(request.CodeSnippet))
            return BadRequest(new { success = false, message = "CodeSnippet is required" });

        _logger.LogInformation("Suggesting fix for file: {FilePath}", request.FilePath);
        var suggestion = await _aiReview.SuggestFixAsync(request);

        return Ok(new { success = true, data = suggestion });
    }

    /// <summary>POST /api/fixes/guidance - Get step-by-step implementation guidance for an issue</summary>
    [HttpPost("guidance")]
    public async Task<IActionResult> GetGuidance([FromBody] GuidanceRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.IssueDescription))
            return BadRequest(new { success = false, message = "IssueDescription is required" });

        _logger.LogInformation("Generating implementation guidance for issue in {FileName}", request.FileName);
        var guidance = await _aiReview.GenerateImplementationGuidanceAsync(request);
        return Ok(new { success = true, data = guidance });
    }

    /// <summary>POST /api/fixes/apply - Apply fixes to the PR branch as a single commit</summary>
    [HttpPost("apply")]
    public async Task<IActionResult> ApplyFixes([FromBody] ApplyFixesRequest request)
    {
        if (request.PrId <= 0)
            return BadRequest(new { success = false, message = "Valid PrId is required" });

        if (request.Fixes == null || request.Fixes.Count == 0)
            return BadRequest(new { success = false, message = "At least one fix is required" });

        _logger.LogInformation("Applying {Count} fixes for PR {PrId}", request.Fixes.Count, request.PrId);
        var result = await _azureDevOps.ApplyFixesAsync(request);

        if (!result.Success)
            return BadRequest(new { success = false, message = result.Message });

        return Ok(new { success = true, data = result });
    }
}
