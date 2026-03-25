using AICodeReview.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace AICodeReview.Controllers;

[ApiController]
[Route("api/comments")]
public class CommentsController : ControllerBase
{
    private readonly IAzureDevOpsService _azureDevOps;
    private readonly ILogger<CommentsController> _logger;

    public CommentsController(IAzureDevOpsService azureDevOps, ILogger<CommentsController> logger)
    {
        _azureDevOps = azureDevOps;
        _logger = logger;
    }

    /// <summary>DELETE /api/comments/{prId}/{threadId}/{commentId}</summary>
    [HttpDelete("{prId:int}/{threadId:int}/{commentId:int}")]
    public async Task<IActionResult> DeleteComment(int prId, int threadId, int commentId)
    {
        _logger.LogInformation("Deleting comment {CommentId} in thread {ThreadId} on PR {PrId}", commentId, threadId, prId);
        var success = await _azureDevOps.DeleteCommentAsync(prId, threadId, commentId);
        if (!success)
            return BadRequest(new { success = false, message = "Failed to delete comment." });
        return Ok(new { success = true, message = "Comment deleted." });
    }

    /// <summary>GET /api/comments/{prId} - Get all comments for a PR</summary>
    [HttpGet("{prId:int}")]
    public async Task<IActionResult> GetComments(int prId)
    {
        _logger.LogInformation("Fetching comments for PR {PrId}", prId);
        var comments = await _azureDevOps.GetPrCommentsAsync(prId);

        var aiComments = comments.Where(c => c.IsAI).ToList();
        var manualComments = comments.Where(c => !c.IsAI).ToList();

        return Ok(new
        {
            success = true,
            data = new
            {
                all = comments,
                ai = aiComments,
                manual = manualComments,
                totalCount = comments.Count,
                aiCount = aiComments.Count,
                manualCount = manualComments.Count
            }
        });
    }
}
