using System.Security.Cryptography;

namespace JobTracker.UserService.Domain.Entities;

public sealed class TailoredResume
{
    public string Id { get; private set; }
    public string UserId { get; private set; } = string.Empty;
    public string JobId { get; private set; } = string.Empty;
    public string MasterProfileId { get; private set; } = string.Empty;
    public string JobApplicationId { get; private set; } = string.Empty;
    public string Content { get; private set; } = string.Empty;
    public string OriginalContent { get; private set; } = string.Empty;
    public string Format { get; private set; } = "Markdown";
    public DocumentStatus Status { get; private set; } = DocumentStatus.Generating;
    public int Progress { get; private set; }
    public string CurrentStep { get; private set; } = string.Empty;
    public string? Error { get; private set; }
    public string ModelUsed { get; private set; } = string.Empty;
    public int TokensUsed { get; private set; }
    public DateTime GeneratedAt { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? UpdatedAt { get; private set; }
    public DateTime? ApprovedAt { get; private set; }
    public string? ApprovalFeedback { get; private set; }

    private TailoredResume()
    {
        Id = NewObjectId();
    }

    public TailoredResume(
        string userId,
        string jobId,
        string masterProfileId,
        string jobApplicationId,
        string content,
        string format,
        string modelUsed,
        int tokensUsed)
    {
        Id = NewObjectId();
        UserId = NormalizeRequired(userId, nameof(userId));
        JobId = NormalizeRequired(jobId, nameof(jobId));
        MasterProfileId = NormalizeRequired(masterProfileId, nameof(masterProfileId));
        JobApplicationId = NormalizeRequired(jobApplicationId, nameof(jobApplicationId));
        Content = NormalizeRequired(content, nameof(content));
        Format = format;
        ModelUsed = modelUsed;
        TokensUsed = tokensUsed;
        Status = DocumentStatus.Ready;
        Progress = 100;
        GeneratedAt = DateTime.UtcNow;
        CreatedAt = DateTime.UtcNow;
    }

    public void UpdateProgress(int progress, string currentStep)
    {
        Progress = Math.Clamp(progress, 0, 100);
        CurrentStep = currentStep;
        UpdatedAt = DateTime.UtcNow;
    }

    public void MarkFailed(string error)
    {
        Status = DocumentStatus.Failed;
        Error = error;
        UpdatedAt = DateTime.UtcNow;
    }

    public void MarkReady(string content, string originalContent, string modelUsed, int tokensUsed)
    {
        Content = content;
        OriginalContent = originalContent;
        ModelUsed = modelUsed;
        TokensUsed = tokensUsed;
        Status = DocumentStatus.Ready;
        Progress = 100;
        GeneratedAt = DateTime.UtcNow;
        UpdatedAt = DateTime.UtcNow;
    }

    public void Approve(string? feedback = null)
    {
        Status = DocumentStatus.Approved;
        ApprovedAt = DateTime.UtcNow;
        ApprovalFeedback = feedback;
        UpdatedAt = DateTime.UtcNow;
    }

    public void Reject(string feedback)
    {
        Status = DocumentStatus.Rejected;
        ApprovalFeedback = feedback;
        UpdatedAt = DateTime.UtcNow;
    }

    public void Regenerate(string customInstructions)
    {
        Status = DocumentStatus.Generating;
        Progress = 0;
        CurrentStep = "Regenerating with feedback...";
        UpdatedAt = DateTime.UtcNow;
    }

    private static string NormalizeRequired(string value, string parameterName)
    {
        var normalized = value?.Trim();
        return string.IsNullOrWhiteSpace(normalized)
            ? throw new ArgumentException("Value cannot be empty.", parameterName)
            : normalized;
    }

    private static string NewObjectId() =>
        Convert.ToHexString(RandomNumberGenerator.GetBytes(12)).ToLowerInvariant();
}

public sealed class CoverLetter
{
    public string Id { get; private set; }
    public string UserId { get; private set; } = string.Empty;
    public string JobId { get; private set; } = string.Empty;
    public string MasterProfileId { get; private set; } = string.Empty;
    public string JobApplicationId { get; private set; } = string.Empty;
    public string Content { get; private set; } = string.Empty;
    public string OriginalContent { get; private set; } = string.Empty;
    public string Format { get; private set; } = "Markdown";
    public DocumentStatus Status { get; private set; } = DocumentStatus.Generating;
    public int Progress { get; private set; }
    public string CurrentStep { get; private set; } = string.Empty;
    public string? Error { get; private set; }
    public string ModelUsed { get; private set; } = string.Empty;
    public int TokensUsed { get; private set; }
    public DateTime GeneratedAt { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? UpdatedAt { get; private set; }
    public DateTime? ApprovedAt { get; private set; }
    public string? ApprovalFeedback { get; private set; }

    private CoverLetter()
    {
        Id = NewObjectId();
    }

    public CoverLetter(
        string userId,
        string jobId,
        string masterProfileId,
        string jobApplicationId,
        string content,
        string format,
        string modelUsed,
        int tokensUsed)
    {
        Id = NewObjectId();
        UserId = NormalizeRequired(userId, nameof(userId));
        JobId = NormalizeRequired(jobId, nameof(jobId));
        MasterProfileId = NormalizeRequired(masterProfileId, nameof(masterProfileId));
        JobApplicationId = NormalizeRequired(jobApplicationId, nameof(jobApplicationId));
        Content = NormalizeRequired(content, nameof(content));
        Format = format;
        ModelUsed = modelUsed;
        TokensUsed = tokensUsed;
        Status = DocumentStatus.Ready;
        Progress = 100;
        GeneratedAt = DateTime.UtcNow;
        CreatedAt = DateTime.UtcNow;
    }

    public void UpdateProgress(int progress, string currentStep)
    {
        Progress = Math.Clamp(progress, 0, 100);
        CurrentStep = currentStep;
        UpdatedAt = DateTime.UtcNow;
    }

    public void MarkFailed(string error)
    {
        Status = DocumentStatus.Failed;
        Error = error;
        UpdatedAt = DateTime.UtcNow;
    }

    public void MarkReady(string content, string originalContent, string modelUsed, int tokensUsed)
    {
        Content = content;
        OriginalContent = originalContent;
        ModelUsed = modelUsed;
        TokensUsed = tokensUsed;
        Status = DocumentStatus.Ready;
        Progress = 100;
        GeneratedAt = DateTime.UtcNow;
        UpdatedAt = DateTime.UtcNow;
    }

    public void Approve(string? feedback = null)
    {
        Status = DocumentStatus.Approved;
        ApprovedAt = DateTime.UtcNow;
        ApprovalFeedback = feedback;
        UpdatedAt = DateTime.UtcNow;
    }

    public void Reject(string feedback)
    {
        Status = DocumentStatus.Rejected;
        ApprovalFeedback = feedback;
        UpdatedAt = DateTime.UtcNow;
    }

    public void Regenerate(string customInstructions)
    {
        Status = DocumentStatus.Generating;
        Progress = 0;
        CurrentStep = "Regenerating with feedback...";
        UpdatedAt = DateTime.UtcNow;
    }

    private static string NormalizeRequired(string value, string parameterName)
    {
        var normalized = value?.Trim();
        return string.IsNullOrWhiteSpace(normalized)
            ? throw new ArgumentException("Value cannot be empty.", parameterName)
            : normalized;
    }

    private static string NewObjectId() =>
        Convert.ToHexString(RandomNumberGenerator.GetBytes(12)).ToLowerInvariant();
}

public enum DocumentStatus
{
    Generating,
    Ready,
    Failed,
    Approved,
    Rejected
}

public sealed class DocumentComparison
{
    public string Original { get; set; } = string.Empty;
    public string Tailored { get; set; } = string.Empty;
    public List<DiffSegment> Additions { get; set; } = [];
    public List<DiffSegment> Deletions { get; set; } = [];
    public List<DiffSegment> Modifications { get; set; } = [];
}

public sealed class DiffSegment
{
    public DiffType Type { get; set; }
    public string? OriginalText { get; set; }
    public string? NewText { get; set; }
    public int Position { get; set; }
    public string? Context { get; set; }
}

public enum DiffType
{
    Added,
    Removed,
    Modified
}