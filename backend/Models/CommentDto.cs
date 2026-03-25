namespace AICodeReview.Models;

public class CommentDto
{
    public int Id { get; set; }
    public int ThreadId { get; set; }
    public string Author { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public string? FilePath { get; set; }
    public int? Line { get; set; }
    public bool IsAI { get; set; }
    public DateTime PublishedDate { get; set; }
    public string? ThreadStatus { get; set; }
}

public class AzureDevOpsThreadsResponse
{
    public List<AzureDevOpsThread> Value { get; set; } = new();
}

public class AzureDevOpsThread
{
    public int Id { get; set; }
    public string Status { get; set; } = string.Empty;
    public AzureDevOpsThreadContext? ThreadContext { get; set; }
    public List<AzureDevOpsComment> Comments { get; set; } = new();
}

public class AzureDevOpsThreadContext
{
    public string? FilePath { get; set; }
    public AzureDevOpsPosition? RightFileStart { get; set; }
    public AzureDevOpsPosition? RightFileEnd { get; set; }
}

public class AzureDevOpsPosition
{
    public int Line { get; set; }
    public int Offset { get; set; }
}

public class AzureDevOpsComment
{
    public int Id { get; set; }
    public string Content { get; set; } = string.Empty;
    public AzureDevOpsIdentity Author { get; set; } = new();
    public DateTime PublishedDate { get; set; }
    public string CommentType { get; set; } = string.Empty;
    public bool IsDeleted { get; set; }
}

public class CreateThreadRequest
{
    public List<CreateCommentRequest> Comments { get; set; } = new();
    public string Status { get; set; } = "active";
    public CreateThreadContextRequest? ThreadContext { get; set; }
}

public class CreateCommentRequest
{
    public string ParentCommentId { get; set; } = "0";
    public string Content { get; set; } = string.Empty;
    public int CommentType { get; set; } = 1;
}

public class CreateThreadContextRequest
{
    public string FilePath { get; set; } = string.Empty;
    public CreatePositionRequest RightFileStart { get; set; } = new();
    public CreatePositionRequest RightFileEnd { get; set; } = new();
}

public class CreatePositionRequest
{
    public int Line { get; set; }
    public int Offset { get; set; } = 1;
}
