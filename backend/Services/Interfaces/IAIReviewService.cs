using AICodeReview.Models;

namespace AICodeReview.Services.Interfaces;

public interface IAIReviewService
{
    Task<AIReviewResponse> ReviewCodeAsync(string fileName, string fileContent, List<SonarIssueSummary>? sonarIssues = null, string? projectContext = null);
    Task<FixSuggestionDto> SuggestFixAsync(FixSuggestionRequest request);
    Task<string> GeneratePrSummaryAsync(List<ReviewIssueDto> issues, string prTitle);
    Task<GuidanceDto> GenerateImplementationGuidanceAsync(GuidanceRequest request);
}
