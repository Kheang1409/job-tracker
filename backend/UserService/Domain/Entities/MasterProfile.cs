using System.Security.Cryptography;
using JobTracker.SharedKernel.Domain;

namespace JobTracker.UserService.Domain.Entities;

public class MasterProfile : AggregateRoot
{
    public string Id { get; private set; }
    public string UserId { get; private set; } = string.Empty;
    public MasterProfileStatus Status { get; private set; } = MasterProfileStatus.Draft;

    // Original resume info
    public string OriginalResumeFileName { get; private set; } = string.Empty;
    public string OriginalResumeContentType { get; private set; } = string.Empty;
    public long OriginalResumeSize { get; private set; }
    public byte[]? OriginalResumeContent { get; private set; }

    // Extracted data from AI
    public ExtractedProfileData? ExtractedData { get; private set; }

    // Approved data by user
    public ApprovedProfileData? ApprovedData { get; private set; }

    public DateTime CreatedAt { get; private set; }
    public DateTime? UpdatedAt { get; private set; }
    public DateTime? ApprovedAt { get; private set; }
    public string? RejectionReason { get; private set; }

    private MasterProfile()
    {
        Id = NewObjectId();
    }

    public MasterProfile(
        string userId,
        string originalResumeFileName,
        string originalResumeContentType,
        long originalResumeSize,
        byte[] originalResumeContent)
    {
        Id = NewObjectId();
        UserId = NormalizeRequired(userId, nameof(userId));
        OriginalResumeFileName = NormalizeRequired(originalResumeFileName, nameof(originalResumeFileName));
        OriginalResumeContentType = NormalizeRequired(originalResumeContentType, nameof(originalResumeContentType));
        OriginalResumeSize = originalResumeSize;
        OriginalResumeContent = originalResumeContent ?? throw new ArgumentNullException(nameof(originalResumeContent));
        Status = MasterProfileStatus.PendingReview;
        CreatedAt = DateTime.UtcNow;
    }

    public void SetExtractedData(ExtractedProfileData extractedData)
    {
        ExtractedData = extractedData ?? throw new ArgumentNullException(nameof(extractedData));
        Status = MasterProfileStatus.PendingReview;
        UpdatedAt = DateTime.UtcNow;
    }

    public void Approve(ApprovedProfileData approvedData)
    {
        if (Status != MasterProfileStatus.PendingReview || ExtractedData == null)
            throw new InvalidOperationException("Profile must be in PendingReview status with extracted data to approve.");

        ApprovedData = approvedData ?? throw new ArgumentNullException(nameof(approvedData));
        Status = MasterProfileStatus.Approved;
        ApprovedAt = DateTime.UtcNow;
        UpdatedAt = DateTime.UtcNow;
    }

    public void Reject(string reason)
    {
        if (string.IsNullOrWhiteSpace(reason))
            throw new ArgumentException("Rejection reason is required.", nameof(reason));

        Status = MasterProfileStatus.Rejected;
        RejectionReason = reason.Trim();
        UpdatedAt = DateTime.UtcNow;
    }

    public void ResetToDraft()
    {
        Status = MasterProfileStatus.Draft;
        ExtractedData = null;
        ApprovedData = null;
        RejectionReason = null;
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

public enum MasterProfileStatus
{
    Draft,
    PendingReview,
    Approved,
    Rejected
}

public sealed class ExtractedProfileData
{
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string Location { get; set; } = string.Empty;
    public string Summary { get; set; } = string.Empty;
    public List<string> Skills { get; set; } = [];
    public List<ExtractedExperience> Experiences { get; set; } = [];
    public List<ExtractedEducation> Education { get; set; } = [];
    public List<ExtractedProject> Projects { get; set; } = [];
    public List<ExtractedCertification> Certifications { get; set; } = [];
    public List<ExtractedLanguage> Languages { get; set; } = [];
    public List<ExtractedLink> Links { get; set; } = [];
}

public sealed class ExtractedExperience
{
    public string Company { get; set; } = string.Empty;
    public string Position { get; set; } = string.Empty;
    public string StartDate { get; set; } = string.Empty;
    public string? EndDate { get; set; }
    public bool IsCurrent { get; set; }
    public string Description { get; set; } = string.Empty;
    public string Location { get; set; } = string.Empty;
}

public sealed class ExtractedEducation
{
    public string Institution { get; set; } = string.Empty;
    public string Degree { get; set; } = string.Empty;
    public string FieldOfStudy { get; set; } = string.Empty;
    public string StartDate { get; set; } = string.Empty;
    public string? EndDate { get; set; }
    public string? Gpa { get; set; }
    public string Location { get; set; } = string.Empty;
}

public sealed class ExtractedProject
{
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string StartDate { get; set; } = string.Empty;
    public string? EndDate { get; set; }
    public string Url { get; set; } = string.Empty;
    public List<string> Technologies { get; set; } = [];
}

public sealed class ExtractedCertification
{
    public string Name { get; set; } = string.Empty;
    public string Issuer { get; set; } = string.Empty;
    public string IssueDate { get; set; } = string.Empty;
    public string? ExpiryDate { get; set; }
    public string? CredentialId { get; set; }
    public string Url { get; set; } = string.Empty;
}

public sealed class ExtractedLanguage
{
    public string Language { get; set; } = string.Empty;
    public string Proficiency { get; set; } = string.Empty;
}

public sealed class ExtractedLink
{
    public string Type { get; set; } = string.Empty;
    public string Url { get; set; } = string.Empty;
    public string Label { get; set; } = string.Empty;
}

public sealed class ApprovedProfileData
{
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string Location { get; set; } = string.Empty;
    public string Summary { get; set; } = string.Empty;
    public List<string> Skills { get; set; } = [];
    public List<ApprovedExperience> Experiences { get; set; } = [];
    public List<ApprovedEducation> Education { get; set; } = [];
    public List<ApprovedProject> Projects { get; set; } = [];
    public List<ApprovedCertification> Certifications { get; set; } = [];
    public List<ApprovedLanguage> Languages { get; set; } = [];
    public List<ApprovedLink> Links { get; set; } = [];
}

public sealed class ApprovedExperience
{
    public string Company { get; set; } = string.Empty;
    public string Position { get; set; } = string.Empty;
    public string StartDate { get; set; } = string.Empty;
    public string? EndDate { get; set; }
    public bool IsCurrent { get; set; }
    public string Description { get; set; } = string.Empty;
    public string Location { get; set; } = string.Empty;
    public List<string> BulletPoints { get; set; } = [];
}

public sealed class ApprovedEducation
{
    public string Institution { get; set; } = string.Empty;
    public string Degree { get; set; } = string.Empty;
    public string FieldOfStudy { get; set; } = string.Empty;
    public string StartDate { get; set; } = string.Empty;
    public string? EndDate { get; set; }
    public string? Gpa { get; set; }
    public string Location { get; set; } = string.Empty;
}

public sealed class ApprovedProject
{
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string StartDate { get; set; } = string.Empty;
    public string? EndDate { get; set; }
    public string Url { get; set; } = string.Empty;
    public List<string> Technologies { get; set; } = [];
}

public sealed class ApprovedCertification
{
    public string Name { get; set; } = string.Empty;
    public string Issuer { get; set; } = string.Empty;
    public string IssueDate { get; set; } = string.Empty;
    public string? ExpiryDate { get; set; }
    public string? CredentialId { get; set; }
    public string Url { get; set; } = string.Empty;
}

public sealed class ApprovedLanguage
{
    public string Language { get; set; } = string.Empty;
    public string Proficiency { get; set; } = string.Empty;
}

public sealed class ApprovedLink
{
    public string Type { get; set; } = string.Empty;
    public string Url { get; set; } = string.Empty;
    public string Label { get; set; } = string.Empty;
}

public sealed class ProfileExtractionStatus
{
    public string MasterProfileId { get; set; } = string.Empty;
    public ExtractionStatus Status { get; set; }
    public int Progress { get; set; }
    public string? Error { get; set; }
}

public enum ExtractionStatus
{
    Processing,
    Completed,
    Failed
}