using JobTracker.JobDiscoveryService.Domain.Entities;

namespace JobTracker.JobDiscoveryService.Application.Services;

public interface IJobMatchingService
{
    Task<double> CalculateMatchingScoreAsync(string userId, JobPosting job, CancellationToken ct = default);
    Task<JobMatchResult> GetDetailedMatchAsync(string userId, JobPosting job, CancellationToken ct = default);
}

public sealed class JobMatchResult
{
    public double Score { get; set; }
    public string[] MatchedSkills { get; set; } = [];
    public string[] MissingSkills { get; set; } = [];
    public string[] MatchedExperience { get; set; } = [];
    public string[] MatchedPreferences { get; set; } = [];
}