using System.Security.Cryptography;
using JobTracker.SharedKernel.Domain;

namespace JobTracker.UserService.Domain.Entities;

public class Job : AggregateRoot
{
    public string Id { get; private set; } = default!;
    public string UserId { get; private set; } = string.Empty;
    public string Company { get; private set; } = string.Empty;
    public string Title { get; private set; } = string.Empty;
    public string? Location { get; private set; }
    public bool IsRemote { get; private set; }
    public List<string> JobType { get; private set; } = [];
    public string ExperienceLevel { get; private set; } = string.Empty;
    public decimal? SalaryMin { get; private set; }
    public decimal? SalaryMax { get; private set; }
    public string SalaryCurrency { get; private set; } = "USD";
    public string Description { get; private set; } = string.Empty;
    public List<string> Requirements { get; private set; } = [];
    public List<string> Benefits { get; private set; } = [];
    public DateTime? PostedDate { get; private set; }
    public string Source { get; private set; } = string.Empty;
    public string SourceUrl { get; private set; } = string.Empty;
    public string CompanyLogo { get; private set; } = string.Empty;
    public string CompanyDescription { get; private set; } = string.Empty;
    public string CompanySize { get; private set; } = string.Empty;
    public string CompanyIndustry { get; private set; } = string.Empty;
    public List<string> Skills { get; private set; } = [];

    // AI Matching
    public int? MatchingScore { get; private set; }
    public List<string> MatchedSkills { get; private set; } = [];
    public List<string> MissingSkills { get; private set; } = [];
    public string? ProfileVersionUsed { get; private set; }
    public DateTime? MatchedAt { get; private set; }

    // Duplicate detection
    public DuplicateClassification DuplicateClassification { get; private set; } = DuplicateClassification.Unique;
    public string? DuplicateOfJobId { get; private set; }
    public double? SimilarityScore { get; private set; }

    // Generated Documents
    public string? TailoredResumeId { get; private set; }
    public string? CoverLetterId { get; private set; }
    public DateTime? DocumentsGeneratedAt { get; private set; }

    // Application
    public string? ApplicationId { get; private set; }
    public string ApplicationStatus { get; private set; } = "Discovered";
    public DateTime? AppliedAt { get; private set; }
    public string? ApplicationUrl { get; private set; }

    public DateTime DiscoveredAt { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? UpdatedAt { get; private set; }

    private Job() { }

    public Job(
        string userId,
        string company,
        string title,
        string? location,
        bool isRemote,
        List<string> jobType,
        string experienceLevel,
        decimal? salaryMin,
        decimal? salaryMax,
        string salaryCurrency,
        string description,
        List<string> requirements,
        List<string> benefits,
        DateTime? postedDate,
        string source,
        string sourceUrl,
        string companyLogo,
        string companyDescription,
        string companySize,
        string companyIndustry,
        List<string> skills)
    {
        Id = NewObjectId();
        UserId = NormalizeRequired(userId, nameof(userId));
        Company = NormalizeRequired(company, nameof(company));
        Title = NormalizeRequired(title, nameof(title));
        Location = location?.Trim();
        IsRemote = isRemote;
        JobType = jobType?.Where(t => !string.IsNullOrWhiteSpace(t)).Select(t => t.Trim()).ToList() ?? [];
        ExperienceLevel = NormalizeRequired(experienceLevel, nameof(experienceLevel));
        SalaryMin = salaryMin;
        SalaryMax = salaryMax;
        SalaryCurrency = NormalizeRequired(salaryCurrency, nameof(salaryCurrency));
        Description = NormalizeRequired(description, nameof(description));
        Requirements = requirements?.Where(r => !string.IsNullOrWhiteSpace(r)).Select(r => r.Trim()).ToList() ?? [];
        Benefits = benefits?.Where(b => !string.IsNullOrWhiteSpace(b)).Select(b => b.Trim()).ToList() ?? [];
        PostedDate = postedDate;
        Source = NormalizeRequired(source, nameof(source));
        SourceUrl = NormalizeRequired(sourceUrl, nameof(sourceUrl));
        CompanyLogo = companyLogo?.Trim() ?? string.Empty;
        CompanyDescription = companyDescription?.Trim() ?? string.Empty;
        CompanySize = companySize?.Trim() ?? string.Empty;
        CompanyIndustry = companyIndustry?.Trim() ?? string.Empty;
        Skills = skills?.Where(s => !string.IsNullOrWhiteSpace(s)).Select(s => s.Trim()).ToList() ?? [];
        DiscoveredAt = DateTime.UtcNow;
        CreatedAt = DateTime.UtcNow;
    }

    public void UpdateMatchingResult(
        int matchingScore,
        List<string> matchedSkills,
        List<string> missingSkills,
        string profileVersion)
    {
        MatchingScore = matchingScore;
        MatchedSkills = matchedSkills ?? [];
        MissingSkills = missingSkills ?? [];
        ProfileVersionUsed = profileVersion;
        MatchedAt = DateTime.UtcNow;
        UpdatedAt = DateTime.UtcNow;
    }

    public void SetDuplicateClassification(DuplicateClassification classification, string? duplicateOfJobId = null, double? similarityScore = null)
    {
        DuplicateClassification = classification;
        DuplicateOfJobId = duplicateOfJobId;
        SimilarityScore = similarityScore;
        UpdatedAt = DateTime.UtcNow;
    }

    public void SetGeneratedDocuments(string tailoredResumeId, string coverLetterId)
    {
        TailoredResumeId = tailoredResumeId;
        CoverLetterId = coverLetterId;
        DocumentsGeneratedAt = DateTime.UtcNow;
        UpdatedAt = DateTime.UtcNow;
    }

    public void SetApplication(string applicationId, string applicationUrl)
    {
        ApplicationId = applicationId;
        ApplicationUrl = applicationUrl;
        ApplicationStatus = "Applied";
        AppliedAt = DateTime.UtcNow;
        UpdatedAt = DateTime.UtcNow;
    }

    public void UpdateApplicationStatus(string status)
    {
        ApplicationStatus = status;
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

public enum DuplicateClassification
{
    Unique,
    PotentialDuplicate,
    ConfirmedDuplicate
}