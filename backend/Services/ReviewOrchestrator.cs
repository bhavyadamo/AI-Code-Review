using System.Text.Json;
using AICodeReview.Models;
using AICodeReview.Services.Interfaces;

namespace AICodeReview.Services;

public class ReviewOrchestrator : IReviewOrchestrator
{
    private readonly IAzureDevOpsService _azureDevOps;
    private readonly IAIReviewService _aiReview;
    private readonly ISonarQubeService _sonarQube;
    private readonly ProjectPatternService _projectPatterns;
    private readonly ILogger<ReviewOrchestrator> _logger;

    private static readonly string _cacheFilePath = Path.Combine(
        AppContext.BaseDirectory, "review-cache.json");

    private static readonly Dictionary<int, ReviewResultDto> _reviewCache = new();
    private static readonly SemaphoreSlim _reviewLock = new(1, 1);

    private static readonly Dictionary<string, int> SeverityWeights = new()
    {
        { "Critical", 10 },
        { "High", 6 },
        { "Medium", 3 },
        { "Low", 1 }
    };

    public ReviewOrchestrator(
        IAzureDevOpsService azureDevOps,
        IAIReviewService aiReview,
        ISonarQubeService sonarQube,
        ProjectPatternService projectPatterns,
        ILogger<ReviewOrchestrator> logger)
    {
        _azureDevOps = azureDevOps;
        _aiReview = aiReview;
        _sonarQube = sonarQube;
        _projectPatterns = projectPatterns;
        _logger = logger;
        LoadCacheFromDisk();
    }

    public async Task<ReviewResultDto> RunFullReviewAsync(int prId)
    {
        await _reviewLock.WaitAsync();
        try
        {
        _logger.LogInformation("Starting full review for PR {PrId}", prId);

        var pr = await _azureDevOps.GetPullRequestByIdAsync(prId);
        var changedFiles = await _azureDevOps.GetChangedFilesAsync(prId);

        _logger.LogInformation("PR {PrId} has {Count} changed files", prId, changedFiles.Count);

        // Review each changed file in parallel (limit to 10 files, 4 concurrent)
        var filesToReview = changedFiles
            .Where(f => !IsExcludedFile(f))
            .Take(10)
            .ToList();

        var semaphore = new SemaphoreSlim(4); // max 4 concurrent Gemini calls
        var issuesBag = new System.Collections.Concurrent.ConcurrentBag<ReviewIssueDto>();

        var reviewTasks = filesToReview.Select(async filePath =>
        {
            await semaphore.WaitAsync();
            try
            {
                _logger.LogInformation("Reviewing file: {FilePath}", filePath);
                var fileContent = await _azureDevOps.GetFileContentAsync(filePath, pr.SourceBranch);

                if (string.IsNullOrWhiteSpace(fileContent))
                {
                    _logger.LogWarning("Empty content for file: {FilePath}", filePath);
                    return;
                }

                // Fetch SonarQube issues for this file (empty list if SonarQube not configured)
                var sonarIssues = await _sonarQube.GetIssuesForFileAsync(filePath, pr.SourceBranch);

                // Map SonarQube issues to ReviewIssueDto and add them directly
                foreach (var si in MapSonarIssuesToDto(sonarIssues, filePath))
                    issuesBag.Add(si);

                // Get project/layer context for pattern & convention checks
                var projectContext = _projectPatterns.GetContextForFile(filePath);
                _logger.LogInformation("Applying pattern context for {FilePath}", filePath);

                // Run AI review with SonarQube context and project pattern context
                var reviewResult = await _aiReview.ReviewCodeAsync(filePath, fileContent, sonarIssues, projectContext);
                foreach (var issue in reviewResult.Issues)
                    issuesBag.Add(issue);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error reviewing file {FilePath}", filePath);
            }
            finally
            {
                semaphore.Release();
            }
        });

        await Task.WhenAll(reviewTasks);
        var allIssues = MergeAndDeduplicateIssues(issuesBag.ToList());

        // Calculate risk
        var riskScore = CalculateRiskScore(allIssues);
        var riskLevel = GetRiskLevel(riskScore);
        var mergeRecommendation = GetMergeRecommendation(allIssues);

        // Count by severity
        var criticalCount = allIssues.Count(i => i.Severity == "Critical");
        var highCount = allIssues.Count(i => i.Severity == "High");
        var mediumCount = allIssues.Count(i => i.Severity == "Medium");
        var lowCount = allIssues.Count(i => i.Severity == "Low");

        // Generate AI summary
        var aiSummary = await _aiReview.GeneratePrSummaryAsync(allIssues, pr.Title);

        // Build RCA
        var rca = BuildRca(allIssues, riskScore, riskLevel, mergeRecommendation, aiSummary,
            criticalCount, highCount, mediumCount, lowCount);

        // Post inline comments to Azure DevOps
        await PostInlineCommentsAsync(prId, allIssues);

        // Update PR description with RCA summary
        await UpdatePrWithRcaAsync(prId, pr, rca);

        var result = new ReviewResultDto
        {
            Summary = aiSummary,
            RiskScore = riskScore,
            RiskLevel = riskLevel,
            MergeRecommendation = mergeRecommendation,
            CriticalCount = criticalCount,
            HighCount = highCount,
            MediumCount = mediumCount,
            LowCount = lowCount,
            Issues = allIssues,
            Rca = rca,
            SonarQubeCount = allIssues.Count(i => i.Source == "SonarQube" || i.Source == "Both"),
            AiCount = allIssues.Count(i => i.Source == "AI" || i.Source == "Both")
        };

        // Cache result in memory and persist to disk
        _reviewCache[prId] = result;
        SaveCacheToDisk();

        _logger.LogInformation("Review completed for PR {PrId}. Risk: {RiskScore} ({RiskLevel}), Issues: {Count}",
            prId, riskScore, riskLevel, allIssues.Count);

        return result;
        }
        finally
        {
            _reviewLock.Release();
        }
    }

    public Task<ReviewResultDto?> GetCachedReviewAsync(int prId)
    {
        _reviewCache.TryGetValue(prId, out var cached);
        return Task.FromResult(cached);
    }

    public async Task<RiskAssessmentDto> GetRiskAssessmentAsync(int prId)
    {
        if (_reviewCache.TryGetValue(prId, out var cached))
        {
            return new RiskAssessmentDto
            {
                PrId = prId,
                RiskScore = cached.RiskScore,
                RiskLevel = cached.RiskLevel,
                MergeRecommendation = cached.MergeRecommendation,
                CriticalCount = cached.CriticalCount,
                HighCount = cached.HighCount,
                MediumCount = cached.MediumCount,
                LowCount = cached.LowCount,
                Reasoning = cached.Summary
            };
        }

        return new RiskAssessmentDto
        {
            PrId = prId,
            RiskScore = 0,
            RiskLevel = "NONE",
            MergeRecommendation = null,
            Reasoning = "Review not yet run. Click 'Run Review' to analyse this PR."
        };
    }

    public Task<RcaDetailsDto> GetRcaAsync(int prId)
    {
        if (_reviewCache.TryGetValue(prId, out var cached) && cached.Rca != null)
            return Task.FromResult(cached.Rca);

        return Task.FromResult(new RcaDetailsDto());
    }

    private static int CalculateRiskScore(List<ReviewIssueDto> issues)
    {
        if (issues.Count == 0) return 0;

        var score = issues.Sum(i => SeverityWeights.TryGetValue(i.Severity, out var weight) ? weight : 1);
        return Math.Min(score, 100);
    }

    private static string GetRiskLevel(int score) => score switch
    {
        >= 30 => "CRITICAL",
        >= 20 => "HIGH",
        >= 10 => "MEDIUM",
        > 0 => "LOW",
        _ => "NONE"
    };

    private static string GetMergeRecommendation(List<ReviewIssueDto> issues)
    {
        var criticalCount = issues.Count(i => i.Severity == "Critical");
        var highCount = issues.Count(i => i.Severity == "High");

        if (criticalCount > 0)
            return "NOT SAFE TO MERGE - Critical issues must be resolved first";
        if (highCount > 3)
            return "FIX BEFORE MERGE - Multiple high-severity issues detected";
        if (highCount > 0)
            return "REVIEW REQUIRED - High-severity issues present";
        return "SAFE TO MERGE - No critical or high severity issues found";
    }

    private static RcaDetailsDto BuildRca(
        List<ReviewIssueDto> issues, int riskScore, string riskLevel,
        string mergeRecommendation, string aiSummary,
        int criticalCount, int highCount, int mediumCount, int lowCount)
    {
        var primaryCauses = ExtractPrimaryCauses(issues);

        return new RcaDetailsDto
        {
            TotalIssues = issues.Count,
            CriticalCount = criticalCount,
            HighCount = highCount,
            MediumCount = mediumCount,
            LowCount = lowCount,
            RiskScore = riskScore,
            RiskLevel = riskLevel,
            AiSummary = aiSummary,
            PrimaryCauses = primaryCauses,
            MergeRecommendation = mergeRecommendation
        };
    }

    private static List<string> ExtractPrimaryCauses(List<ReviewIssueDto> issues)
    {
        if (issues.Count == 0) return new List<string> { "No issues detected" };

        // Group root causes and take top 5 unique ones
        return issues
            .Where(i => !string.IsNullOrWhiteSpace(i.RootCause))
            .GroupBy(i => i.RootCause.Trim())
            .OrderByDescending(g => g.Count())
            .Take(5)
            .Select(g => g.Key)
            .ToList();
    }

    private async Task PostInlineCommentsAsync(int prId, List<ReviewIssueDto> issues)
    {
        // Fetch existing AI comments to avoid duplicating on re-run
        HashSet<(string filePath, int line)> existingLocations;
        try
        {
            var existingComments = await _azureDevOps.GetPrCommentsAsync(prId);
            existingLocations = existingComments
                .Where(c => c.IsAI && c.FilePath != null)
                .Select(c => (c.FilePath!, c.Line ?? 1))
                .ToHashSet();
        }
        catch
        {
            existingLocations = new HashSet<(string, int)>();
        }

        var issuesWithLocation = issues
            .Where(i => !string.IsNullOrEmpty(i.FileName))
            .Take(15) // Limit to avoid spam
            .ToList();

        foreach (var issue in issuesWithLocation)
        {
            try
            {
                var line = issue.LineNumber > 0 ? issue.LineNumber : 1;
                var key = (issue.FileName, line);

                // Skip if this file+line already has an AI comment
                if (existingLocations.Contains(key))
                {
                    _logger.LogInformation("Skipping duplicate comment for {File}:{Line}", issue.FileName, line);
                    continue;
                }

                var icon = issue.Severity switch
                {
                    "Critical" => "🔴",
                    "High"     => "🟠",
                    "Medium"   => "🟡",
                    _          => "🔵"
                };

                var commentContent = BuildCommentContent(icon, issue);

                await _azureDevOps.PostInlineCommentAsync(prId, issue.FileName, line, commentContent);
                existingLocations.Add(key); // Prevent same-run duplicates too
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to post comment for issue in {File}", issue.FileName);
            }
        }
    }

    private async Task UpdatePrWithRcaAsync(int prId, PrDto pr, RcaDetailsDto rca)
    {
        try
        {
            var rcaSection = $"""

---

## AI Root Cause Analysis Summary

> Generated automatically by AI Code Review Platform

**Total Issues:** {rca.TotalIssues} | **Risk Score:** {rca.RiskScore} | **Risk Level:** {rca.RiskLevel}

| Severity | Count |
|----------|-------|
| Critical | {rca.CriticalCount} |
| High | {rca.HighCount} |
| Medium | {rca.MediumCount} |
| Low | {rca.LowCount} |

**Merge Recommendation:** {rca.MergeRecommendation}

**Primary Root Causes:**
{string.Join("\n", rca.PrimaryCauses.Select(c => $"- {c}"))}

**AI Summary:**
{rca.AiSummary}
""";

            var existingDesc = pr.Description ?? string.Empty;
            // Remove old AI section if exists
            var newDesc = System.Text.RegularExpressions.Regex.Replace(
                existingDesc,
                @"---\s*## AI Root Cause Analysis Summary[\s\S]*$",
                "",
                System.Text.RegularExpressions.RegexOptions.Multiline
            ).TrimEnd() + rcaSection;

            await _azureDevOps.UpdatePrDescriptionAsync(prId, newDesc);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to update PR description with RCA for PR {PrId}", prId);
        }
    }

    private static string BuildCommentContent(string icon, ReviewIssueDto issue)
    {
        var sb = new System.Text.StringBuilder();
        var sourceBadge = issue.Source switch
        {
            "SonarQube" => "[SonarQube]",
            "Both"      => "[AI + SonarQube]",
            _           => "[AI]"
        };
        sb.AppendLine($"{icon} **{sourceBadge} [{issue.Severity}] {issue.Description}**");
        if (!string.IsNullOrEmpty(issue.RuleKey))
            sb.AppendLine($"*Rule: {issue.RuleKey}*");
        sb.AppendLine();

        if (!string.IsNullOrWhiteSpace(issue.RootCause))
        {
            sb.AppendLine($"**Root Cause:** {issue.RootCause}");
            sb.AppendLine();
        }

        if (!string.IsNullOrWhiteSpace(issue.Impact))
        {
            sb.AppendLine($"**Impact:** {issue.Impact}");
            sb.AppendLine();
        }

        sb.AppendLine($"**Suggested Fix:** {issue.SuggestedFix}");

        if (!string.IsNullOrWhiteSpace(issue.OriginalCode))
        {
            sb.AppendLine();
            sb.AppendLine("**Problematic Code:**");
            sb.AppendLine("```");
            sb.AppendLine(issue.OriginalCode.Trim());
            sb.AppendLine("```");
        }

        if (!string.IsNullOrWhiteSpace(issue.FixedCode))
        {
            sb.AppendLine();
            sb.AppendLine("**Fixed Code:**");
            sb.AppendLine("```");
            sb.AppendLine(issue.FixedCode.Trim());
            sb.AppendLine("```");
        }

        if (!string.IsNullOrWhiteSpace(issue.PreventionGuideline))
        {
            sb.AppendLine();
            sb.AppendLine($"**Prevention:** {issue.PreventionGuideline}");
        }

        return sb.ToString().TrimEnd();
    }

    private static List<ReviewIssueDto> MapSonarIssuesToDto(List<SonarIssueSummary> sonarIssues, string filePath)
    {
        return sonarIssues.Select(i => new ReviewIssueDto
        {
            FileName = filePath,
            LineNumber = i.Line,
            Severity = i.Severity,
            Description = $"[{i.Type}] {i.Message}",
            RootCause = string.Empty,
            Impact = string.Empty,
            SuggestedFix = $"See SonarQube rule {i.Rule} for remediation guidance.",
            OriginalCode = string.Empty,
            FixedCode = string.Empty,
            PreventionGuideline = string.Empty,
            Source = "SonarQube",
            RuleKey = i.Rule
        }).ToList();
    }

    private static List<ReviewIssueDto> MergeAndDeduplicateIssues(List<ReviewIssueDto> allIssues)
    {
        const int lineWindow = 3;
        var sonarIssues = allIssues.Where(i => i.Source == "SonarQube").ToList();
        var aiIssues = allIssues.Where(i => i.Source == "AI").ToList();

        var mergedAiIssues = new List<ReviewIssueDto>();
        var consumedSonarIndices = new HashSet<int>();

        foreach (var aiIssue in aiIssues)
        {
            // Check if a SonarQube issue covers the same file+line (within ±3 lines)
            var matchIdx = sonarIssues
                .Select((si, idx) => (si, idx))
                .FirstOrDefault(x =>
                    !consumedSonarIndices.Contains(x.idx) &&
                    string.Equals(x.si.FileName, aiIssue.FileName, StringComparison.OrdinalIgnoreCase) &&
                    Math.Abs(x.si.LineNumber - aiIssue.LineNumber) <= lineWindow);

            if (matchIdx.si is not null)
            {
                // AI version has richer context — keep it, mark as Both
                aiIssue.Source = "Both";
                if (string.IsNullOrEmpty(aiIssue.RuleKey))
                    aiIssue.RuleKey = matchIdx.si.RuleKey;
                consumedSonarIndices.Add(matchIdx.idx);
            }

            mergedAiIssues.Add(aiIssue);
        }

        // SonarQube issues not matched by AI — keep them as-is
        var unmatchedSonar = sonarIssues
            .Where((_, idx) => !consumedSonarIndices.Contains(idx))
            .ToList();

        return mergedAiIssues.Concat(unmatchedSonar).ToList();
    }

    private void LoadCacheFromDisk()
    {
        try
        {
            if (!File.Exists(_cacheFilePath)) return;

            var json = File.ReadAllText(_cacheFilePath);
            var loaded = JsonSerializer.Deserialize<Dictionary<int, ReviewResultDto>>(json);
            if (loaded == null) return;

            foreach (var (prId, result) in loaded)
                _reviewCache[prId] = result;

            _logger.LogInformation("Loaded {Count} cached review(s) from disk", loaded.Count);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Could not load review cache from disk — starting fresh");
        }
    }

    private void SaveCacheToDisk()
    {
        try
        {
            var json = JsonSerializer.Serialize(_reviewCache,
                new JsonSerializerOptions { WriteIndented = false });
            File.WriteAllText(_cacheFilePath, json);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Could not persist review cache to disk");
        }
    }

    private static bool IsExcludedFile(string path)
    {
        var excluded = new[] { ".png", ".jpg", ".jpeg", ".gif", ".ico", ".svg", ".pdf",
            ".min.js", ".min.css", ".lock", ".json", "package-lock", "yarn.lock",
            ".csproj", ".sln", ".md", ".txt", ".gitignore", ".editorconfig" };

        return excluded.Any(ext => path.EndsWith(ext, StringComparison.OrdinalIgnoreCase));
    }
}
