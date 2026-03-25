using AICodeReview.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace AICodeReview.Controllers;

[ApiController]
[Route("api/review")]
public class ReviewController : ControllerBase
{
    private readonly IReviewOrchestrator _orchestrator;
    private readonly ILogger<ReviewController> _logger;

    public ReviewController(IReviewOrchestrator orchestrator, ILogger<ReviewController> logger)
    {
        _orchestrator = orchestrator;
        _logger = logger;
    }

    /// <summary>POST /api/review/{prId}/run - Run full AI review for a PR</summary>
    [HttpPost("{prId:int}/run")]
    public async Task<IActionResult> RunReview(int prId)
    {
        _logger.LogInformation("Running AI review for PR {PrId}", prId);
        var result = await _orchestrator.RunFullReviewAsync(prId);
        return Ok(new { success = true, data = result });
    }

    /// <summary>GET /api/review/{prId}/result - Get cached full review result</summary>
    [HttpGet("{prId:int}/result")]
    public async Task<IActionResult> GetCachedResult(int prId)
    {
        var result = await _orchestrator.GetCachedReviewAsync(prId);
        return Ok(new { success = true, data = result });
    }

    /// <summary>GET /api/review/{prId}/risk - Get risk assessment for a PR</summary>
    [HttpGet("{prId:int}/risk")]
    public async Task<IActionResult> GetRiskAssessment(int prId)
    {
        var risk = await _orchestrator.GetRiskAssessmentAsync(prId);
        return Ok(new { success = true, data = risk });
    }

    /// <summary>GET /api/review/{prId}/rca - Get root cause analysis for a PR</summary>
    [HttpGet("{prId:int}/rca")]
    public async Task<IActionResult> GetRca(int prId)
    {
        var rca = await _orchestrator.GetRcaAsync(prId);
        return Ok(new { success = true, data = rca });
    }
}
