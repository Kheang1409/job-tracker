using System.Security.Cryptography;
using JobTracker.SharedKernel.Domain;

namespace JobTracker.UserService.Domain.Entities;

public class Donation : AggregateRoot
{
    public string Id { get; private set; } = string.Empty;
    public string? UserId { get; private set; } // Optional - donations can be anonymous
    public string Email { get; private set; } = string.Empty; // For receipt
    public string Name { get; private set; } = string.Empty; // Donor name (optional)
    public decimal Amount { get; private set; }
    public string Currency { get; private set; } = "USD";
    public DonationType Type { get; private set; } = DonationType.OneTime;
    public DonationStatus Status { get; private set; } = DonationStatus.Pending;
    public string Provider { get; private set; } = string.Empty; // "stripe", "buymeacoffee", "kofi"
    public string ProviderTransactionId { get; private set; } = string.Empty;
    public string ProviderSessionId { get; private set; } = string.Empty;
    public string? Metadata { get; private set; } // JSON for provider-specific data
    public DateTime CreatedAt { get; private set; }
    public DateTime? CompletedAt { get; private set; }
    public DateTime? FailedAt { get; private set; }
    public string? FailureReason { get; private set; }
    public bool IsAnonymous { get; private set; }
    public string? Message { get; private set; } // Optional message from donor

    private Donation()
    {
        Id = NewObjectId();
    }

    public Donation(
        string? userId,
        string email,
        string name,
        decimal amount,
        string currency,
        DonationType type,
        string provider,
        string providerSessionId,
        bool isAnonymous = false,
        string? message = null)
    {
        Id = NewObjectId();
        UserId = userId;
        Email = NormalizeRequired(email, nameof(email));
        Name = name?.Trim() ?? string.Empty;
        Amount = amount;
        Currency = NormalizeRequired(currency, nameof(currency));
        Type = type;
        Provider = NormalizeRequired(provider, nameof(provider));
        ProviderSessionId = NormalizeRequired(providerSessionId, nameof(providerSessionId));
        IsAnonymous = isAnonymous;
        Message = message?.Trim();
        Status = DonationStatus.Pending;
        CreatedAt = DateTime.UtcNow;
    }

    public void MarkCompleted(string providerTransactionId, string? metadata = null)
    {
        if (Status == DonationStatus.Completed)
            return; // Idempotent

        Status = DonationStatus.Completed;
        ProviderTransactionId = NormalizeRequired(providerTransactionId, nameof(providerTransactionId));
        CompletedAt = DateTime.UtcNow;
        Metadata = metadata;
    }

    public void MarkFailed(string reason)
    {
        Status = DonationStatus.Failed;
        FailedAt = DateTime.UtcNow;
        FailureReason = reason?.Trim() ?? "Unknown error";
    }

    public void SetProviderTransactionId(string providerTransactionId)
    {
        ProviderTransactionId = NormalizeRequired(providerTransactionId, nameof(providerTransactionId));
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

public enum DonationType
{
    OneTime,
    Recurring
}

public enum DonationStatus
{
    Pending,
    Completed,
    Failed,
    Refunded,
    Cancelled
}