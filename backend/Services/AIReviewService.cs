using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using AICodeReview.Models;
using AICodeReview.Services.Interfaces;

namespace AICodeReview.Services;

public class AIReviewService : IAIReviewService
{
    private readonly HttpClient _httpClient;
    private readonly IConfiguration _config;
    private readonly ILogger<AIReviewService> _logger;
    private readonly string _apiKey;
    private readonly string _model;
    private readonly string _baseUrl;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public AIReviewService(HttpClient httpClient, IConfiguration config, ILogger<AIReviewService> logger)
    {
        _httpClient = httpClient;
        _config = config;
        _logger = logger;
        _apiKey = config["AI:GeminiApiKey"] ?? throw new InvalidOperationException("AI:GeminiApiKey not configured");
        _model = config["AI:GeminiModel"] ?? "gemini-2.5-flash";
        _baseUrl = config["AI:GeminiBaseUrl"] ?? "https://generativelanguage.googleapis.com/v1beta/models";
        _httpClient.Timeout = TimeSpan.FromSeconds(120);
    }

    public async Task<AIReviewResponse> ReviewCodeAsync(string fileName, string fileContent, List<SonarIssueSummary>? sonarIssues = null, string? projectContext = null)
    {
        if (string.IsNullOrWhiteSpace(fileContent))
            return new AIReviewResponse { Summary = "No content to review", Issues = new List<ReviewIssueDto>() };

        if (fileContent.Length > 8000)
            fileContent = fileContent[..8000] + "\n... [truncated for review]";

        var prompt = BuildReviewPrompt(fileName, fileContent, sonarIssues, projectContext);
        var rawResponse = await CallGeminiAsync(prompt);
        var result = ParseReviewResponse(rawResponse, fileName);

        // Tag all AI-generated issues
        foreach (var issue in result.Issues)
            issue.Source = "AI";

        return result;
    }

    public async Task<FixSuggestionDto> SuggestFixAsync(FixSuggestionRequest request)
    {
        var prompt = "You are an expert software engineer. Suggest a fix for the following code issue.\n\n"
            + "File: " + request.FilePath + "\n"
            + "Issue: " + request.IssueDescription + "\n\n"
            + "Original Code:\n```\n" + request.CodeSnippet + "\n```\n\n"
            + "Return ONLY valid JSON (no markdown, no explanation outside JSON) in this exact format:\n"
            + "{\n"
            + "  \"originalCode\": \"the original problematic code snippet\",\n"
            + "  \"fixedCode\": \"the corrected version of the code\",\n"
            + "  \"explanation\": \"clear explanation of what was changed and why\"\n"
            + "}";

        var rawResponse = await CallGeminiAsync(prompt);
        return ParseFixResponse(rawResponse, request);
    }

    public async Task<string> GeneratePrSummaryAsync(List<ReviewIssueDto> issues, string prTitle)
    {
        if (issues.Count == 0) return "No issues found. Code looks clean.";

        var issuesSummary = string.Join("\n", issues.Take(10).Select(i =>
            $"- [{i.Severity}] {i.FileName}: {i.Description}"));

        var prompt = "You are a senior engineering lead. Generate a concise PR summary.\n\n"
            + "PR Title: " + prTitle + "\n\n"
            + "Issues Found:\n" + issuesSummary + "\n\n"
            + "Write a professional 2-3 sentence executive summary covering code quality, key risks, and recommended action.\n"
            + "Return ONLY the summary text, no JSON, no markdown formatting.";

        return await CallGeminiAsync(prompt);
    }

    public async Task<GuidanceDto> GenerateImplementationGuidanceAsync(GuidanceRequest request)
    {
        var codeSection = string.IsNullOrWhiteSpace(request.OriginalCode)
            ? string.Empty
            : $"\n\nProblematic Code:\n```\n{request.OriginalCode}\n```";

        var prompt = "You are a senior software engineer and technical mentor.\n\n"
            + $"A developer has a [{request.Severity}] issue in file `{request.FileName}`:\n"
            + $"Issue: {request.IssueDescription}\n"
            + $"Suggested Fix: {request.SuggestedFix}"
            + codeSection + "\n\n"
            + "Provide a practical, step-by-step implementation guide so the developer knows exactly how to fix this properly.\n\n"
            + "Return ONLY valid JSON (no markdown, no text outside JSON) in this exact format:\n"
            + "{\n"
            + "  \"overview\": \"1-2 sentence explanation of why this needs to be fixed and the right approach\",\n"
            + "  \"steps\": [\n"
            + "    \"Step 1: ...\",\n"
            + "    \"Step 2: ...\",\n"
            + "    \"Step 3: ...\"\n"
            + "  ],\n"
            + "  \"bestPractice\": \"The key principle or pattern to remember going forward\"\n"
            + "}\n\n"
            + "Steps should be concrete and actionable (3-6 steps). No markdown inside the strings.";

        var rawResponse = await CallGeminiAsync(prompt);

        var cleaned = StripMarkdownCodeBlock(rawResponse);
        try
        {
            var result = JsonSerializer.Deserialize<GuidanceDto>(cleaned, JsonOptions);
            if (result != null) return result;
        }
        catch (JsonException ex)
        {
            _logger.LogWarning(ex, "Failed to parse guidance JSON");
        }

        return new GuidanceDto
        {
            Overview = rawResponse.Length > 300 ? rawResponse[..300] : rawResponse,
            Steps = new List<string>(),
            BestPractice = string.Empty
        };
    }

    private string BuildReviewPrompt(string fileName, string fileContent, List<SonarIssueSummary>? sonarIssues = null, string? projectContext = null)
    {
        var jsonTemplate =
            "{\n"
            + "  \"summary\": \"brief overall assessment of code quality\",\n"
            + "  \"riskScore\": 0,\n"
            + "  \"issues\": [\n"
            + "    {\n"
            + "      \"fileName\": \"" + fileName + "\",\n"
            + "      \"lineNumber\": 1,\n"
            + "      \"severity\": \"Critical\",\n"
            + "      \"description\": \"clear description of the issue\",\n"
            + "      \"rootCause\": \"why this problem exists\",\n"
            + "      \"impact\": \"what could go wrong if not fixed\",\n"
            + "      \"suggestedFix\": \"how to fix it in one sentence\",\n"
            + "      \"originalCode\": \"the exact original problematic lines as they appear verbatim in the file\",\n"
            + "      \"fixedCode\": \"the corrected replacement for those exact lines\",\n"
            + "      \"preventionGuideline\": \"how to prevent this in future\"\n"
            + "    }\n"
            + "  ]\n"
            + "}";

        var sonarContext = string.Empty;
        if (sonarIssues != null && sonarIssues.Count > 0)
        {
            var sonarLines = sonarIssues
                .Select(i => $"  Line {i.Line}: [{i.Type}] {i.Message} (rule: {i.Rule}, severity: {i.Severity})")
                .ToList();

            sonarContext = "\nSonarQube has already detected the following issues in this file. "
                + "Do NOT duplicate them exactly. "
                + "Focus on additional issues SonarQube missed, OR provide deeper rootCause/impact/fixedCode context for overlapping concerns:\n"
                + string.Join("\n", sonarLines)
                + "\n\n";
        }

        var patternSection = !string.IsNullOrEmpty(projectContext)
            ? "\n" + projectContext + "\n"
            : string.Empty;

        var patternCheckBullet = !string.IsNullOrEmpty(projectContext)
            ? "- Project-specific pattern & convention compliance (see PROJECT CONVENTIONS section below)\n"
            : string.Empty;

        var languageRules = BuildLanguageSpecificRules(fileName);

        return "You are a senior software engineer and static analysis expert performing a comprehensive code review.\n\n"
            + "Analyze the following code file and identify ALL issues across these categories:\n\n"
            + "--- BUGS (like SonarQube Bug rules) ---\n"
            + "- Null pointer / null reference dereference\n"
            + "- Resource leaks (streams, connections, disposables not closed)\n"
            + "- Unreachable code or dead code\n"
            + "- Wrong operator usage (= vs ==, & vs &&, bitwise errors)\n"
            + "- Off-by-one errors in loops or array access\n"
            + "- Incorrect exception handling (swallowing exceptions, catching base Exception)\n"
            + "- Async/await misuse (async void, missing await, .Result/.Wait() causing deadlock)\n"
            + "- Thread safety issues (shared state without synchronization)\n\n"
            + "--- VULNERABILITIES (like SonarQube Vulnerability rules) ---\n"
            + "- SQL injection (string concatenation in queries)\n"
            + "- Hardcoded credentials, API keys, passwords, connection strings\n"
            + "- XSS — unencoded user input rendered in HTML/JS\n"
            + "- Insecure deserialization\n"
            + "- Path traversal (user input used in file paths)\n"
            + "- Weak cryptography (MD5, SHA1, DES, ECB mode)\n"
            + "- Missing input validation at system boundaries\n"
            + "- Sensitive data in logs\n\n"
            + "--- SECURITY HOTSPOTS (like SonarQube Hotspot rules) ---\n"
            + "- HTTP requests without TLS/HTTPS\n"
            + "- Cookies missing HttpOnly or Secure flag\n"
            + "- CORS misconfiguration (wildcard origins)\n"
            + "- Weak random number generation (Math.Random for security use)\n"
            + "- Missing authorization checks on sensitive operations\n\n"
            + "--- CODE SMELLS (like SonarQube Code Smell rules) ---\n"
            + "- Cognitive complexity too high (deeply nested if/loops/switches)\n"
            + "- Methods too long (doing too many things)\n"
            + "- Duplicate code blocks that should be extracted\n"
            + "- Unused variables, parameters, imports, or private methods\n"
            + "- Magic numbers/strings — use named constants\n"
            + "- Too many parameters on a method (more than 4-5)\n"
            + "- Boolean parameters that control logic flow (use separate methods)\n"
            + "- Inconsistent naming (camelCase vs PascalCase violations)\n"
            + "- Empty catch blocks or catch blocks with only a comment\n"
            + "- Commented-out code left in the codebase\n\n"
            + languageRules
            + "- Best practice violations (SOLID principles, clean code, design patterns)\n"
            + patternCheckBullet
            + "\nFile: " + fileName + "\n\n"
            + "```\n" + fileContent + "\n```\n"
            + patternSection
            + sonarContext
            + "Return ONLY valid JSON (no markdown code blocks, no explanation outside JSON) in this EXACT format:\n"
            + jsonTemplate + "\n\n"
            + "Severity levels: Critical, High, Medium, Low\n"
            + "riskScore: integer 0-100 representing overall risk\n"
            + "lineNumber: MUST be the EXACT line number in the file above where the issue occurs. Count lines carefully from line 1.\n"
            + "originalCode: copy the EXACT lines from the file that contain the problem (1-3 lines max).\n"
            + "fixedCode: the corrected replacement for those exact lines only.\n"
            + "Only include real issues. If no issues exist, return empty issues array with riskScore 0.\n"
            + "IMPORTANT: Return a MAXIMUM of 10 issues. Prioritize by severity (Critical first, then High, Medium, Low).\n"
            + "IMPORTANT: Ensure the JSON is complete and valid. Do NOT truncate the response.";
    }

    private static string BuildLanguageSpecificRules(string fileName)
    {
        var ext = Path.GetExtension(fileName).ToLowerInvariant();

        if (ext is ".cs")
            return "--- C# / .NET SPECIFIC RULES ---\n"
                + "- IDisposable objects not wrapped in using or disposed in finally\n"
                + "- async void methods (use async Task instead)\n"
                + "- Calling .Result or .Wait() on a Task (deadlock risk — use await)\n"
                + "- Missing ConfigureAwait(false) in library code\n"
                + "- Mutable static fields without thread safety\n"
                + "- LINQ queries that cause multiple enumeration of IEnumerable\n"
                + "- String concatenation in loops (use StringBuilder)\n"
                + "- Catching System.Exception or System.SystemException directly\n"
                + "- Empty finalizers or destructors\n"
                + "- Missing cancellation token propagation in async chains\n\n";

        if (ext is ".ts" or ".tsx")
            return "--- TypeScript / Angular SPECIFIC RULES ---\n"
                + "- Use of 'any' type — defeats TypeScript type safety\n"
                + "- Missing null/undefined checks before property access\n"
                + "- Observable subscriptions without unsubscribe (memory leaks)\n"
                + "- Direct DOM manipulation instead of Angular bindings\n"
                + "- Mutable shared state outside of state management (NGXS/NGRX)\n"
                + "- Promises used instead of Observables for HTTP calls\n"
                + "- console.log statements left in production code\n"
                + "- Missing trackBy in *ngFor (performance)\n"
                + "- Importing from internal lib paths instead of barrel exports\n\n";

        if (ext is ".js")
            return "--- JavaScript SPECIFIC RULES ---\n"
                + "- == instead of === (type coercion bugs)\n"
                + "- var declarations (use const/let)\n"
                + "- Callback hell — use Promises or async/await\n"
                + "- console.log statements left in code\n"
                + "- Prototype pollution risks\n"
                + "- Missing error handling in Promise chains (.catch)\n\n";

        if (ext is ".sql")
            return "--- SQL SPECIFIC RULES ---\n"
                + "- Dynamic SQL built with string concatenation (SQL injection)\n"
                + "- Missing SET NOCOUNT ON in stored procedures\n"
                + "- SELECT * instead of explicit column list\n"
                + "- Missing WHERE clause on UPDATE or DELETE\n"
                + "- Implicit type conversions causing index scans\n"
                + "- Missing TenantId filter (multi-tenancy violation)\n\n";

        return string.Empty;
    }

    private async Task<string> CallGeminiAsync(string prompt)
    {
        var url = $"{_baseUrl}/{_model}:generateContent?key={_apiKey}";

        var requestBody = new
        {
            contents = new[]
            {
                new
                {
                    parts = new[] { new { text = prompt } }
                }
            },
            generationConfig = new
            {
                temperature = 0.1,
                topK = 40,
                topP = 0.95,
                maxOutputTokens = 16384
            }
        };

        var json = JsonSerializer.Serialize(requestBody);
        var content = new StringContent(json, Encoding.UTF8, "application/json");

        _logger.LogInformation("Calling Gemini API with model: {Model}", _model);

        HttpResponseMessage response = null!;
        string responseContent = string.Empty;
        for (int attempt = 1; attempt <= 3; attempt++)
        {
            response = await _httpClient.PostAsync(url, content);
            responseContent = await response.Content.ReadAsStringAsync();
            if (response.IsSuccessStatusCode) break;
            if ((int)response.StatusCode == 429 && attempt < 3)
            {
                _logger.LogWarning("Gemini rate limited. Waiting 60s before retry {Attempt}/3...", attempt);
                await Task.Delay(60000);
                content = new StringContent(json, Encoding.UTF8, "application/json");
            }
            else
            {
                _logger.LogError("Gemini API error: {Status} - {Content}", response.StatusCode, responseContent);
                throw new HttpRequestException($"Gemini API returned {response.StatusCode}: {responseContent}");
            }
        }

        return ExtractGeminiText(responseContent);
    }

    private string ExtractGeminiText(string responseJson)
    {
        try
        {
            using var doc = JsonDocument.Parse(responseJson);
            var root = doc.RootElement;

            if (root.TryGetProperty("candidates", out var candidates) && candidates.GetArrayLength() > 0)
            {
                var candidate = candidates[0];
                if (candidate.TryGetProperty("content", out var contentProp) &&
                    contentProp.TryGetProperty("parts", out var parts) &&
                    parts.GetArrayLength() > 0)
                {
                    var part = parts[0];
                    if (part.TryGetProperty("text", out var text))
                        return text.GetString() ?? string.Empty;
                }
            }

            _logger.LogWarning("Could not extract text from Gemini response");
            return string.Empty;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error parsing Gemini response");
            return string.Empty;
        }
    }

    private AIReviewResponse ParseReviewResponse(string rawResponse, string fileName)
    {
        if (string.IsNullOrWhiteSpace(rawResponse))
        {
            return new AIReviewResponse
            {
                Summary = "AI review could not be completed",
                Issues = new List<ReviewIssueDto>()
            };
        }

        var cleaned = StripMarkdownCodeBlock(rawResponse);

        try
        {
            var result = JsonSerializer.Deserialize<AIReviewResponse>(cleaned, JsonOptions);
            if (result != null)
            {
                foreach (var issue in result.Issues)
                {
                    if (string.IsNullOrEmpty(issue.FileName))
                        issue.FileName = fileName;

                    if (!IsValidSeverity(issue.Severity))
                        issue.Severity = "Medium";
                }
                return result;
            }
        }
        catch (JsonException ex)
        {
            _logger.LogWarning(ex, "Failed to parse AI review JSON for {FileName}. Raw: {Raw}",
                fileName, cleaned[..Math.Min(500, cleaned.Length)]);
        }

        return new AIReviewResponse
        {
            Summary = rawResponse.Length > 200 ? rawResponse[..200] : rawResponse,
            Issues = new List<ReviewIssueDto>()
        };
    }

    private FixSuggestionDto ParseFixResponse(string rawResponse, FixSuggestionRequest request)
    {
        if (string.IsNullOrWhiteSpace(rawResponse))
        {
            return new FixSuggestionDto
            {
                OriginalCode = request.CodeSnippet,
                FixedCode = request.CodeSnippet,
                Explanation = "AI could not generate a fix suggestion",
                FilePath = request.FilePath
            };
        }

        var cleaned = StripMarkdownCodeBlock(rawResponse);

        try
        {
            using var doc = JsonDocument.Parse(cleaned);
            var root = doc.RootElement;

            return new FixSuggestionDto
            {
                OriginalCode = root.TryGetProperty("originalCode", out var orig) ? orig.GetString() ?? request.CodeSnippet : request.CodeSnippet,
                FixedCode = root.TryGetProperty("fixedCode", out var fixed_) ? fixed_.GetString() ?? string.Empty : string.Empty,
                Explanation = root.TryGetProperty("explanation", out var expl) ? expl.GetString() ?? string.Empty : string.Empty,
                FilePath = request.FilePath
            };
        }
        catch (JsonException ex)
        {
            _logger.LogWarning(ex, "Failed to parse fix response as JSON");
            return new FixSuggestionDto
            {
                OriginalCode = request.CodeSnippet,
                FixedCode = rawResponse,
                Explanation = "See fixed code above",
                FilePath = request.FilePath
            };
        }
    }

    private static string StripMarkdownCodeBlock(string text)
    {
        var trimmed = text.Trim();
        if (trimmed.StartsWith("```"))
        {
            var firstNewline = trimmed.IndexOf('\n');
            if (firstNewline >= 0)
                trimmed = trimmed[(firstNewline + 1)..];
        }
        if (trimmed.EndsWith("```"))
            trimmed = trimmed[..^3].TrimEnd();
        return trimmed.Trim();
    }

    private static bool IsValidSeverity(string severity) =>
        severity is "Critical" or "High" or "Medium" or "Low";
}
