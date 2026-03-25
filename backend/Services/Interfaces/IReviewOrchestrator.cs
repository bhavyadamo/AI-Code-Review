using AICodeReview.Models;

namespace AICodeReview.Services.Interfaces;

public interface IReviewOrchestrator
{
    Task<ReviewResultDto> RunFullReviewAsync(int prId);
    Task<ReviewResultDto?> GetCachedReviewAsync(int prId);
    Task<RiskAssessmentDto> GetRiskAssessmentAsync(int prId);
    Task<RcaDetailsDto> GetRcaAsync(int prId);
}
