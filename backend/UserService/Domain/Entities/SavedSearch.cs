using System.Security.Cryptography;

namespace JobTracker.UserService.Domain.Entities;

public sealed class SavedSearch
{
    public string Id { get; private set; }
    public string UserId { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public JobSearchFilters Filters { get; private set; } = new();
    public bool AlertEnabled { get; private set; }
    public AlertFrequency AlertFrequency { get; private set; } = AlertFrequency.Daily;
    public DateTime CreatedAt { get; private set; }
    public DateTime? LastRunAt { get; private set; }
    public DateTime? UpdatedAt { get; private set; }

    private SavedSearch()
    {
        Id = NewObjectId();
    }

    public SavedSearch(
        string userId,
        string name,
        JobSearchFilters filters,
        bool alertEnabled = false,
        AlertFrequency alertFrequency = AlertFrequency.Daily)
    {
        Id = NewObjectId();
        UserId = NormalizeRequired(userId, nameof(userId));
        Name = NormalizeRequired(name, nameof(name));
        Filters = filters ?? throw new ArgumentNullException(nameof(filters));
        AlertEnabled = alertEnabled;
        AlertFrequency = alertFrequency;
        CreatedAt = DateTime.UtcNow;
    }

    public void UpdateFilters(JobSearchFilters filters)
    {
        Filters = filters ?? throw new ArgumentNullException(nameof(filters));
        UpdatedAt = DateTime.UtcNow;
    }

    public void UpdateAlertSettings(bool alertEnabled, AlertFrequency alertFrequency)
    {
        AlertEnabled = alertEnabled;
        AlertFrequency = alertFrequency;
        UpdatedAt = DateTime.UtcNow;
    }

    public void UpdateName(string name)
    {
        Name = NormalizeRequired(name, nameof(name));
        UpdatedAt = DateTime.UtcNow;
    }

    public void RecordRun()
    {
        LastRunAt = DateTime.UtcNow;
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

public sealed class JobSearchFilters
{
    public string? Query { get; set; }
    public string? Location { get; set; }
    public bool? Remote { get; set; }
    public List<string> ExperienceLevel { get; set; } = [];
    public List<string> JobType { get; set; } = [];
    public decimal? SalaryMin { get; set; }
    public decimal? SalaryMax { get; set; }
    public string DatePosted { get; set; } = "week";
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 20;
    public string SortBy { get; set; } = "relevance";
}

public enum AlertFrequency
{
    Daily,
    Weekly
}

public sealed class JobAlert
{
    public string Id { get; private set; }
    public string UserId { get; private set; } = string.Empty;
    public string SearchId { get; private set; } = string.Empty;
    public string JobId { get; private set; } = string.Empty;
    public string JobTitle { get; private set; } = string.Empty;
    public string Company { get; private set; } = string.Empty;
    public DateTime SentAt { get; private set; }
    public bool Read { get; private set; }

    private JobAlert()
    {
        Id = NewObjectId();
    }

    public JobAlert(
        string userId,
        string searchId,
        string jobId,
        string jobTitle,
        string company)
    {
        Id = NewObjectId();
        UserId = NormalizeRequired(userId, nameof(userId));
        SearchId = NormalizeRequired(searchId, nameof(searchId));
        JobId = NormalizeRequired(jobId, nameof(jobId));
        JobTitle = NormalizeRequired(jobTitle, nameof(jobTitle));
        Company = NormalizeRequired(company, nameof(company));
        SentAt = DateTime.UtcNow;
        Read = false;
    }

    public void MarkAsRead()
    {
        Read = true;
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