using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace JobTracker.JobDiscoveryService.Domain.Entities;

public enum JobStatus
{
    Active,
    Expired,
    Closed,
    Archived
}

public enum ExperienceLevel
{
    Entry,
    Mid,
    Senior,
    Lead,
    Executive
}

public enum JobType
{
    FullTime,
    PartTime,
    Contract,
    Internship,
    Temporary
}

public sealed class JobPosting
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string Id { get; set; } = string.Empty;

    public string Title { get; set; } = string.Empty;
    public string Company { get; set; } = string.Empty;
    public string CompanyLogoUrl { get; set; } = string.Empty;
    public string Location { get; set; } = string.Empty;
    public bool IsRemote { get; set; }
    public JobType[] JobTypes { get; set; } = [];
    public ExperienceLevel ExperienceLevel { get; set; }
    public decimal? SalaryMin { get; set; }
    public decimal? SalaryMax { get; set; }
    public string SalaryCurrency { get; set; } = "USD";
    public string Description { get; set; } = string.Empty;
    public string Requirements { get; set; } = string.Empty;
    public string Benefits { get; set; } = string.Empty;
    public DateTime PostedDate { get; set; }
    public string Source { get; set; } = string.Empty;
    public string SourceUrl { get; set; } = string.Empty;
    public string ExternalId { get; set; } = string.Empty;
    public JobStatus Status { get; set; } = JobStatus.Active;
    public double MatchingScore { get; set; }
    public string[] MatchedSkills { get; set; } = [];
    public string[] MissingSkills { get; set; } = [];
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ExpiredAt { get; set; }
    public int ViewCount { get; set; }
    public int ApplicationCount { get; set; }
}

public sealed class SavedSearch
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string Id { get; set; } = string.Empty;

    public string UserId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public JobSearchFilters Filters { get; set; } = new();
    public bool AlertEnabled { get; set; }
    public string AlertFrequency { get; set; } = "daily";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? LastRunAt { get; set; }
    public int RunCount { get; set; }
}

public sealed class JobAlert
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string Id { get; set; } = string.Empty;

    public string SearchId { get; set; } = string.Empty;
    public string JobId { get; set; } = string.Empty;
    public string JobTitle { get; set; } = string.Empty;
    public string Company { get; set; } = string.Empty;
    public DateTime SentAt { get; set; } = DateTime.UtcNow;
    public bool Read { get; set; }
}

public sealed class JobSearchFilters
{
    public string? Query { get; set; }
    public string? Location { get; set; }
    public bool? Remote { get; set; }
    public ExperienceLevel[] ExperienceLevels { get; set; } = [];
    public JobType[] JobTypes { get; set; } = [];
    public decimal? SalaryMin { get; set; }
    public decimal? SalaryMax { get; set; }
    public string DatePosted { get; set; } = "week";
    public string? Source { get; set; }
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 20;
    public string SortBy { get; set; } = "relevance";
}

public sealed class PagedJobSearchResponse
{
    public JobPosting[] Items { get; set; } = [];
    public long TotalCount { get; set; }
    public int PageNumber { get; set; }
    public int PageSize { get; set; }
    public int TotalPages { get; set; }
    public bool HasNextPage { get; set; }
    public bool HasPreviousPage { get; set; }
}