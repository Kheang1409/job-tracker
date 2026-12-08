using System.Security.Cryptography;
using JobTracker.SharedKernel.Domain;

namespace JobTracker.UserService.Domain.Entities;

public class EmailDeliveryPreferences : AggregateRoot
{
    public string Id { get; private set; } = string.Empty;
    public string UserId { get; private set; } = string.Empty;

    // Email notification preferences
    public bool EmailNotificationsEnabled { get; private set; } = true;

    // Daily Job Discovery Digest
    public bool DailyDigestEnabled { get; private set; } = false;
    public TimeSpan DailyDigestTime { get; private set; } = new(8, 0, 0); // 8:00 AM
    public DigestFrequency DailyDigestFrequency { get; private set; } = DigestFrequency.Daily;
    public int DailyDigestMaxJobs { get; private set; } = 10;
    public bool DailyDigestIncludeMatchesOnly { get; private set; } = true;

    // Tailored Document Delivery
    public bool DocumentDeliveryEnabled { get; private set; } = true;
    public DocumentDeliveryMode DocumentDeliveryMode { get; private set; } = DocumentDeliveryMode.Immediate;
    public bool IncludeResumeInDelivery { get; private set; } = true;
    public bool IncludeCoverLetterInDelivery { get; private set; } = true;

    // Application Status Notifications
    public bool ApplicationStatusNotificationsEnabled { get; private set; } = true;
    public List<string> ApplicationStatusesToNotify { get; private set; } = ["Applied", "Interview", "Offer", "Rejected"];

    // Automation Notifications
    public bool NotifyOnNewMatches { get; private set; } = true;
    public bool NotifyOnDocumentReady { get; private set; } = true;
    public bool NotifyOnApplicationStatusChange { get; private set; } = true;
    public bool IncludeJobsInDigest { get; private set; } = true;

    // Unsubscribe and preference management
    public string UnsubscribeToken { get; private set; } = string.Empty;
    public DateTime CreatedAt { get; private set; }
    public DateTime? UpdatedAt { get; private set; }

    private EmailDeliveryPreferences()
    {
        Id = NewObjectId();
        UnsubscribeToken = GenerateUnsubscribeToken();
    }

    public EmailDeliveryPreferences(string userId)
    {
        Id = NewObjectId();
        UserId = NormalizeRequired(userId, nameof(userId));
        UnsubscribeToken = GenerateUnsubscribeToken();
        CreatedAt = DateTime.UtcNow;
    }

    public void UpdateSettings(
        bool? emailNotificationsEnabled = null,
        bool? dailyDigestEnabled = null,
        TimeSpan? dailyDigestTime = null,
        DigestFrequency? dailyDigestFrequency = null,
        int? dailyDigestMaxJobs = null,
        bool? dailyDigestIncludeMatchesOnly = null,
        bool? documentDeliveryEnabled = null,
        DocumentDeliveryMode? documentDeliveryMode = null,
        bool? includeResumeInDelivery = null,
        bool? includeCoverLetterInDelivery = null,
        bool? applicationStatusNotificationsEnabled = null,
        List<string>? applicationStatusesToNotify = null,
        bool? notifyOnNewMatches = null,
        bool? notifyOnDocumentReady = null,
        bool? notifyOnApplicationStatusChange = null,
        bool? includeJobsInDigest = null)
    {
        if (emailNotificationsEnabled.HasValue) EmailNotificationsEnabled = emailNotificationsEnabled.Value;
        if (dailyDigestEnabled.HasValue) DailyDigestEnabled = dailyDigestEnabled.Value;
        if (dailyDigestTime.HasValue) DailyDigestTime = dailyDigestTime.Value;
        if (dailyDigestFrequency.HasValue) DailyDigestFrequency = dailyDigestFrequency.Value;
        if (dailyDigestMaxJobs.HasValue) DailyDigestMaxJobs = Math.Max(1, Math.Min(dailyDigestMaxJobs.Value, 50));
        if (dailyDigestIncludeMatchesOnly.HasValue) DailyDigestIncludeMatchesOnly = dailyDigestIncludeMatchesOnly.Value;
        if (documentDeliveryEnabled.HasValue) DocumentDeliveryEnabled = documentDeliveryEnabled.Value;
        if (documentDeliveryMode.HasValue) DocumentDeliveryMode = documentDeliveryMode.Value;
        if (includeResumeInDelivery.HasValue) IncludeResumeInDelivery = includeResumeInDelivery.Value;
        if (includeCoverLetterInDelivery.HasValue) IncludeCoverLetterInDelivery = includeCoverLetterInDelivery.Value;
        if (applicationStatusNotificationsEnabled.HasValue) ApplicationStatusNotificationsEnabled = applicationStatusNotificationsEnabled.Value;
        if (applicationStatusesToNotify != null) ApplicationStatusesToNotify = applicationStatusesToNotify.Where(s => !string.IsNullOrWhiteSpace(s)).Select(s => s.Trim()).ToList();
        if (notifyOnNewMatches.HasValue) NotifyOnNewMatches = notifyOnNewMatches.Value;
        if (notifyOnDocumentReady.HasValue) NotifyOnDocumentReady = notifyOnDocumentReady.Value;
        if (notifyOnApplicationStatusChange.HasValue) NotifyOnApplicationStatusChange = notifyOnApplicationStatusChange.Value;
        if (includeJobsInDigest.HasValue) IncludeJobsInDigest = includeJobsInDigest.Value;

        UpdatedAt = DateTime.UtcNow;
    }

    public void RegenerateUnsubscribeToken()
    {
        UnsubscribeToken = GenerateUnsubscribeToken();
        UpdatedAt = DateTime.UtcNow;
    }

    public bool IsUnsubscribed(string token) => UnsubscribeToken == token;

    private static string GenerateUnsubscribeToken()
    {
        return Convert.ToHexString(RandomNumberGenerator.GetBytes(32)).ToLowerInvariant();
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

public enum DigestFrequency
{
    Daily,
    Weekly,
    Monthly
}

public enum DocumentDeliveryMode
{
    Immediate,
    Batched,
    DigestOnly
}