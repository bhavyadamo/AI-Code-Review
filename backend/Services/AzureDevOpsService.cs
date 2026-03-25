using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using AICodeReview.Models;
using AICodeReview.Services.Interfaces;

namespace AICodeReview.Services;

public class AzureDevOpsService : IAzureDevOpsService
{
    private readonly HttpClient _httpClient;
    private readonly IConfiguration _config;
    private readonly ILogger<AzureDevOpsService> _logger;
    private readonly string _org;
    private readonly string _project;
    private readonly string _repo;
    private readonly string _baseUrl;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public AzureDevOpsService(HttpClient httpClient, IConfiguration config, ILogger<AzureDevOpsService> logger)
    {
        _httpClient = httpClient;
        _config = config;
        _logger = logger;
        _org = config["AzureDevOps:Organization"] ?? throw new InvalidOperationException("AzureDevOps:Organization not configured");
        _project = config["AzureDevOps:Project"] ?? throw new InvalidOperationException("AzureDevOps:Project not configured");
        _repo = config["AzureDevOps:Repo"] ?? throw new InvalidOperationException("AzureDevOps:Repo not configured");
        _baseUrl = $"https://dev.azure.com/{_org}/{_project}/_apis/git/repositories/{_repo}";

        var pat = config["AzureDevOps:PAT"] ?? throw new InvalidOperationException("AzureDevOps:PAT not configured");
        var encoded = Convert.ToBase64String(Encoding.ASCII.GetBytes($":{pat}"));
        _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Basic", encoded);
        _httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        _httpClient.Timeout = TimeSpan.FromSeconds(30);
    }

    public async Task<List<PrDto>> GetActivePullRequestsAsync()
    {
        var url = $"{_baseUrl}/pullRequests?searchCriteria.status=active&api-version=7.0";
        _logger.LogInformation("Fetching active PRs from: {Url}", url);

        var response = await _httpClient.GetAsync(url);
        var content = await response.Content.ReadAsStringAsync();

        if (!response.IsSuccessStatusCode)
        {
            _logger.LogError("Azure DevOps API error: {Status} - {Content}", response.StatusCode, content);
            throw new HttpRequestException($"Azure DevOps returned {response.StatusCode}: {content}");
        }

        var result = JsonSerializer.Deserialize<AzureDevOpsPrResponse>(content, JsonOptions);
        if (result == null) return new List<PrDto>();

        return result.Value.Select(pr => new PrDto
        {
            Id = pr.PullRequestId,
            Title = pr.Title,
            Author = pr.CreatedBy.DisplayName,
            SourceBranch = pr.SourceRefName.Replace("refs/heads/", ""),
            TargetBranch = pr.TargetRefName.Replace("refs/heads/", ""),
            CreatedDate = pr.CreationDate,
            Status = pr.Status,
            Description = pr.Description
        }).ToList();
    }

    public async Task<PrDto> GetPullRequestByIdAsync(int prId)
    {
        var url = $"{_baseUrl}/pullRequests/{prId}?api-version=7.0";
        var response = await _httpClient.GetAsync(url);
        var content = await response.Content.ReadAsStringAsync();

        if (!response.IsSuccessStatusCode)
            throw new HttpRequestException($"Failed to get PR {prId}: {response.StatusCode}");

        var pr = JsonSerializer.Deserialize<AzureDevOpsPr>(content, JsonOptions)
            ?? throw new InvalidOperationException($"PR {prId} not found");

        return new PrDto
        {
            Id = pr.PullRequestId,
            Title = pr.Title,
            Author = pr.CreatedBy.DisplayName,
            SourceBranch = pr.SourceRefName.Replace("refs/heads/", ""),
            TargetBranch = pr.TargetRefName.Replace("refs/heads/", ""),
            CreatedDate = pr.CreationDate,
            Status = pr.Status,
            Description = pr.Description
        };
    }

    public async Task<List<string>> GetChangedFilesAsync(int prId)
    {
        // Get iterations
        var iterUrl = $"{_baseUrl}/pullRequests/{prId}/iterations?api-version=7.0";
        var iterResponse = await _httpClient.GetAsync(iterUrl);
        var iterContent = await iterResponse.Content.ReadAsStringAsync();

        if (!iterResponse.IsSuccessStatusCode)
            throw new HttpRequestException($"Failed to get iterations for PR {prId}: {iterResponse.StatusCode}");

        var iterations = JsonSerializer.Deserialize<AzureDevOpsIterationsResponse>(iterContent, JsonOptions);
        if (iterations == null || iterations.Value.Count == 0)
            return new List<string>();

        var latestIteration = iterations.Value.OrderByDescending(i => i.Id).First();

        // Get changes for latest iteration
        var changesUrl = $"{_baseUrl}/pullRequests/{prId}/iterations/{latestIteration.Id}/changes?api-version=7.0";
        var changesResponse = await _httpClient.GetAsync(changesUrl);
        var changesContent = await changesResponse.Content.ReadAsStringAsync();

        if (!changesResponse.IsSuccessStatusCode)
            throw new HttpRequestException($"Failed to get changes for PR {prId}: {changesResponse.StatusCode}");

        var changesResult = JsonSerializer.Deserialize<AzureDevOpsChangesResponse>(changesContent, JsonOptions);
        if (changesResult == null) return new List<string>();

        return changesResult.ChangeEntries
            .Where(c => c.Item.GitObjectType == "blob" || string.IsNullOrEmpty(c.Item.GitObjectType))
            .Select(c => c.Item.Path)
            .Where(p => !string.IsNullOrEmpty(p))
            .Distinct()
            .ToList();
    }

    public async Task<string> GetFileContentAsync(string filePath, string branch)
    {
        var url = $"{_baseUrl}/items?path={filePath}&versionDescriptor.version={branch}&versionDescriptor.versionType=branch&api-version=7.0";

        var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.Accept.Add(new System.Net.Http.Headers.MediaTypeWithQualityHeaderValue("application/octet-stream"));
        var response = await _httpClient.SendAsync(request);
        if (!response.IsSuccessStatusCode)
        {
            _logger.LogWarning("Could not fetch file {FilePath} from branch {Branch}: {Status}", filePath, branch, response.StatusCode);
            return string.Empty;
        }

        return await response.Content.ReadAsStringAsync();
    }

    public async Task PostInlineCommentAsync(int prId, string filePath, int line, string content)
    {
        var url = $"{_baseUrl}/pullRequests/{prId}/threads?api-version=7.0";

        var threadRequest = new CreateThreadRequest
        {
            Comments = new List<CreateCommentRequest>
            {
                new CreateCommentRequest { Content = content, CommentType = 1 }
            },
            Status = "active",
            ThreadContext = new CreateThreadContextRequest
            {
                FilePath = filePath,
                RightFileStart = new CreatePositionRequest { Line = line > 0 ? line : 1, Offset = 1 },
                RightFileEnd = new CreatePositionRequest { Line = line > 0 ? line : 1, Offset = 1 }
            }
        };

        var json = JsonSerializer.Serialize(threadRequest, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase });
        var httpContent = new StringContent(json, Encoding.UTF8, "application/json");

        var response = await _httpClient.PostAsync(url, httpContent);
        if (!response.IsSuccessStatusCode)
        {
            var errorContent = await response.Content.ReadAsStringAsync();
            _logger.LogWarning("Failed to post comment on PR {PrId}, file {FilePath}: {Status} - {Error}",
                prId, filePath, response.StatusCode, errorContent);
        }
    }

    public async Task UpdatePrDescriptionAsync(int prId, string description)
    {
        var url = $"{_baseUrl}/pullRequests/{prId}?api-version=7.0";
        var payload = new { description };
        var json = JsonSerializer.Serialize(payload);
        var content = new StringContent(json, Encoding.UTF8, "application/json");

        var request = new HttpRequestMessage(HttpMethod.Patch, url) { Content = content };
        var response = await _httpClient.SendAsync(request);

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadAsStringAsync();
            _logger.LogWarning("Failed to update PR {PrId} description: {Status} - {Error}", prId, response.StatusCode, error);
        }
    }

    public async Task<List<CommentDto>> GetPrCommentsAsync(int prId)
    {
        var url = $"{_baseUrl}/pullRequests/{prId}/threads?api-version=7.0";
        var response = await _httpClient.GetAsync(url);
        var content = await response.Content.ReadAsStringAsync();

        if (!response.IsSuccessStatusCode)
            throw new HttpRequestException($"Failed to get threads for PR {prId}: {response.StatusCode}");

        var threads = JsonSerializer.Deserialize<AzureDevOpsThreadsResponse>(content, JsonOptions);
        if (threads == null) return new List<CommentDto>();

        var comments = new List<CommentDto>();
        foreach (var thread in threads.Value)
        {
            foreach (var comment in thread.Comments.Where(c => c.CommentType != "system" && !c.IsDeleted))
            {
                if (string.IsNullOrWhiteSpace(comment.Content)) continue;

                var isAi = comment.Content.StartsWith("🔴") || comment.Content.StartsWith("🟠")
                    || comment.Content.StartsWith("🟡") || comment.Content.StartsWith("🔵")
                    || comment.Content.StartsWith("🤖 AI REVIEW")
                    || comment.Author.DisplayName.Contains("AI", StringComparison.OrdinalIgnoreCase);

                comments.Add(new CommentDto
                {
                    Id = comment.Id,
                    ThreadId = thread.Id,
                    Author = comment.Author.DisplayName,
                    Content = comment.Content,
                    FilePath = thread.ThreadContext?.FilePath,
                    Line = thread.ThreadContext?.RightFileStart?.Line,
                    IsAI = isAi,
                    PublishedDate = comment.PublishedDate,
                    ThreadStatus = thread.Status
                });
            }
        }

        return comments.OrderByDescending(c => c.PublishedDate).ToList();
    }

    public async Task<string> GetBranchHeadCommitAsync(string branchRef)
    {
        var branchName = branchRef.Replace("refs/heads/", "");
        var url = $"{_baseUrl}/refs?filter=heads/{branchName}&api-version=7.0";
        var response = await _httpClient.GetAsync(url);
        var content = await response.Content.ReadAsStringAsync();

        if (!response.IsSuccessStatusCode)
            throw new HttpRequestException($"Failed to get branch ref: {response.StatusCode}");

        using var doc = JsonDocument.Parse(content);
        var root = doc.RootElement;
        if (root.TryGetProperty("value", out var values) && values.GetArrayLength() > 0)
        {
            var first = values[0];
            if (first.TryGetProperty("objectId", out var objId))
                return objId.GetString() ?? string.Empty;
        }

        return string.Empty;
    }

    public async Task<ApplyFixesResponse> ApplyFixesAsync(ApplyFixesRequest request)
    {
        var pr = await GetPullRequestByIdAsync(request.PrId);
        var sourceBranch = pr.SourceBranch;
        var branchRef = $"refs/heads/{sourceBranch}";

        // Reject protected branches
        if (sourceBranch.Equals("main", StringComparison.OrdinalIgnoreCase) ||
            sourceBranch.Equals("master", StringComparison.OrdinalIgnoreCase) ||
            sourceBranch.Equals("develop", StringComparison.OrdinalIgnoreCase))
        {
            return new ApplyFixesResponse
            {
                Success = false,
                Message = $"Cannot apply fixes directly to protected branch '{sourceBranch}'"
            };
        }

        var headCommit = await GetBranchHeadCommitAsync(branchRef);
        if (string.IsNullOrEmpty(headCommit))
        {
            return new ApplyFixesResponse
            {
                Success = false,
                Message = "Could not determine branch head commit"
            };
        }

        // For each fix: fetch the full file, locate the original snippet, replace it, push the patched file
        var fileChanges = new List<AzureDevOpsFileChange>();
        foreach (var fix in request.Fixes)
        {
            var fullContent = await GetFileContentAsync(fix.FilePath, sourceBranch);
            if (string.IsNullOrWhiteSpace(fullContent))
            {
                _logger.LogWarning("Could not fetch {FilePath} to apply fix — skipping", fix.FilePath);
                continue;
            }

            if (string.IsNullOrWhiteSpace(fix.OriginalContent) || !fullContent.Contains(fix.OriginalContent))
            {
                _logger.LogWarning("Original snippet not found verbatim in {FilePath} — skipping", fix.FilePath);
                continue;
            }

            var patchedContent = fullContent.Replace(fix.OriginalContent, fix.FixedContent, StringComparison.Ordinal);
            _logger.LogInformation("Fix applied to {FilePath}", fix.FilePath);

            fileChanges.Add(new AzureDevOpsFileChange
            {
                ChangeType = "edit",
                Item = new AzureDevOpsFileItem { Path = fix.FilePath },
                NewContent = new AzureDevOpsNewContent { Content = patchedContent, ContentType = "rawtext" }
            });
        }

        if (fileChanges.Count == 0)
        {
            return new ApplyFixesResponse
            {
                Success = false,
                Message = "No fixes applied — original code snippets were not found verbatim in the files. Re-run the review to refresh, then try again."
            };
        }

        var pushRequest = new AzureDevOpsPushRequest
        {
            RefUpdates = new List<AzureDevOpsRefUpdate>
            {
                new() { Name = branchRef, OldObjectId = headCommit }
            },
            Commits = new List<AzureDevOpsPushCommit>
            {
                new()
                {
                    Comment = $"AI Suggested Fixes Applied ({fileChanges.Count} file(s)) — PR #{request.PrId}",
                    Changes = fileChanges
                }
            }
        };

        var url = $"{_baseUrl}/pushes?api-version=7.0";
        var json = JsonSerializer.Serialize(pushRequest, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase });
        var content = new StringContent(json, Encoding.UTF8, "application/json");

        var response = await _httpClient.PostAsync(url, content);
        var responseContent = await response.Content.ReadAsStringAsync();

        if (!response.IsSuccessStatusCode)
        {
            _logger.LogError("Failed to apply fixes: {Status} - {Content}", response.StatusCode, responseContent);
            return new ApplyFixesResponse
            {
                Success = false,
                Message = $"Failed to push fixes: {response.StatusCode}"
            };
        }

        using var doc = JsonDocument.Parse(responseContent);
        var pushId = doc.RootElement.TryGetProperty("pushId", out var pid) ? pid.GetInt32().ToString() : "unknown";

        // Auto-resolve AI comment threads for files that were fixed
        var fixedPaths = fileChanges.Select(fc => fc.Item.Path).ToHashSet(StringComparer.OrdinalIgnoreCase);
        try
        {
            var threads = await GetPrCommentsAsync(request.PrId);
            foreach (var c in threads.Where(c => c.IsAI && c.FilePath != null && fixedPaths.Contains(c.FilePath) && c.ThreadId > 0))
                await ResolveThreadAsync(request.PrId, c.ThreadId);
        }
        catch (Exception ex) { _logger.LogWarning(ex, "Failed to resolve threads after fixes for PR {PrId}", request.PrId); }

        return new ApplyFixesResponse
        {
            Success = true,
            Message = $"Fixes applied successfully in push #{pushId}",
            CommitId = pushId
        };
    }

    public async Task ResolveThreadAsync(int prId, int threadId)
    {
        var url = $"{_baseUrl}/pullRequests/{prId}/threads/{threadId}?api-version=7.0";
        var payload = new { status = "fixed" };
        var json = JsonSerializer.Serialize(payload);
        var content = new StringContent(json, Encoding.UTF8, "application/json");
        var request = new HttpRequestMessage(HttpMethod.Patch, url) { Content = content };
        var response = await _httpClient.SendAsync(request);
        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadAsStringAsync();
            _logger.LogWarning("Failed to resolve thread {ThreadId} on PR {PrId}: {Error}", threadId, prId, error);
        }
    }

    public async Task<bool> DeleteCommentAsync(int prId, int threadId, int commentId)
    {
        var url = $"{_baseUrl}/pullRequests/{prId}/threads/{threadId}/comments/{commentId}?api-version=7.0";
        var response = await _httpClient.DeleteAsync(url);
        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadAsStringAsync();
            _logger.LogWarning("Failed to delete comment {CommentId} in thread {ThreadId} on PR {PrId}: {Error}",
                commentId, threadId, prId, error);
            return false;
        }
        return true;
    }
}
