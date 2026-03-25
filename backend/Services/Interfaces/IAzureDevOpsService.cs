using AICodeReview.Models;

namespace AICodeReview.Services.Interfaces;

public interface IAzureDevOpsService
{
    Task<List<PrDto>> GetActivePullRequestsAsync();
    Task<PrDto> GetPullRequestByIdAsync(int prId);
    Task<List<string>> GetChangedFilesAsync(int prId);
    Task<string> GetFileContentAsync(string filePath, string branch);
    Task PostInlineCommentAsync(int prId, string filePath, int line, string content);
    Task UpdatePrDescriptionAsync(int prId, string description);
    Task<List<CommentDto>> GetPrCommentsAsync(int prId);
    Task<string> GetBranchHeadCommitAsync(string branchRef);
    Task<ApplyFixesResponse> ApplyFixesAsync(ApplyFixesRequest request);
    Task ResolveThreadAsync(int prId, int threadId);
    Task<bool> DeleteCommentAsync(int prId, int threadId, int commentId);
}
