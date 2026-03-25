using AICodeReview.Models;

namespace AICodeReview.Services.Interfaces;

public interface ISonarQubeService
{
    bool IsConfigured { get; }
    Task<List<SonarIssueSummary>> GetIssuesForFileAsync(string filePath, string branch);
}
