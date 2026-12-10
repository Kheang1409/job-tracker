using JobTracker.JobDiscoveryService.Application.Services;
using JobTracker.JobDiscoveryService.Domain.Entities;
using Microsoft.Extensions.Logging;
using MongoDB.Driver;

namespace JobTracker.JobDiscoveryService.Infrastructure.Services;

public sealed class JobMatchingService : IJobMatchingService
{
    private readonly ILogger<JobMatchingService> _logger;
    private readonly IUserProfileService _userProfileService;

    public JobMatchingService(ILogger<JobMatchingService> logger, IUserProfileService userProfileService)
    {
        _logger = logger;
        _userProfileService = userProfileService;
    }

    public async Task<double> CalculateMatchingScoreAsync(string userId, JobPosting job, CancellationToken ct = default)
    {
        var profile = await _userProfileService.GetProfileAsync(userId, ct);
        if (profile is null)
            return 0;

        return CalculateScore(profile, job);
    }

    public async Task<JobMatchResult> GetDetailedMatchAsync(string userId, JobPosting job, CancellationToken ct = default)
    {
        var profile = await _userProfileService.GetProfileAsync(userId, ct);
        if (profile is null)
        {
            return new JobMatchResult { Score = 0 };
        }

        return CalculateDetailedMatch(profile, job);
    }

    private double CalculateScore(UserProfile profile, JobPosting job)
    {
        var weights = new
        {
            Skills = 0.40,
            Experience = 0.20,
            Location = 0.15,
            JobType = 0.10,
            Salary = 0.10,
            Keywords = 0.05
        };

        var skillScore = CalculateSkillMatch(profile.Skills, job);
        var experienceScore = CalculateExperienceMatch(profile.ExperienceLevel, job.ExperienceLevel);
        var locationScore = CalculateLocationMatch(profile, job);
        var jobTypeScore = CalculateJobTypeMatch(profile.PreferredJobTypes, job.JobTypes);
        var salaryScore = CalculateSalaryMatch(profile.SalaryExpectationMin, profile.SalaryExpectationMax, job.SalaryMin, job.SalaryMax);
        var keywordScore = CalculateKeywordMatch(profile.Keywords, job);

        var totalScore = (skillScore * weights.Skills) +
                        (experienceScore * weights.Experience) +
                        (locationScore * weights.Location) +
                        (jobTypeScore * weights.JobType) +
                        (salaryScore * weights.Salary) +
                        (keywordScore * weights.Keywords);

        return Math.Round(totalScore * 100, 1);
    }

    private JobMatchResult CalculateDetailedMatch(UserProfile profile, JobPosting job)
    {
        var matchedSkills = profile.Skills.Intersect(job.MatchedSkills.Concat(job.MissingSkills), StringComparer.OrdinalIgnoreCase).ToArray();
        var allJobSkills = job.MatchedSkills.Concat(job.MissingSkills).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        var missingSkills = allJobSkills.Except(profile.Skills, StringComparer.OrdinalIgnoreCase).ToArray();

        return new JobMatchResult
        {
            Score = CalculateScore(profile, job),
            MatchedSkills = matchedSkills,
            MissingSkills = missingSkills,
            MatchedExperience = profile.ExperienceLevel == job.ExperienceLevel ? [profile.ExperienceLevel.ToString()] : [],
            MatchedPreferences = GetMatchedPreferences(profile, job)
        };
    }

    private static double CalculateSkillMatch(string[] userSkills, JobPosting job)
    {
        if (userSkills.Length == 0 || (job.MatchedSkills.Length == 0 && job.MissingSkills.Length == 0))
            return 0.5; // Neutral if no data

        var allJobSkills = job.MatchedSkills.Concat(job.MissingSkills).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        if (allJobSkills.Length == 0)
            return 0.5;

        var matched = userSkills.Intersect(allJobSkills, StringComparer.OrdinalIgnoreCase).Count();
        return (double)matched / allJobSkills.Length;
    }

    private static double CalculateExperienceMatch(ExperienceLevel userLevel, ExperienceLevel jobLevel)
    {
        var userIndex = (int)userLevel;
        var jobIndex = (int)jobLevel;
        var diff = Math.Abs(userIndex - jobIndex);

        return diff switch
        {
            0 => 1.0,
            1 => 0.75,
            2 => 0.5,
            _ => 0.25
        };
    }

    private static double CalculateLocationMatch(UserProfile profile, JobPosting job)
    {
        if (job.IsRemote && profile.RemotePreference)
            return 1.0;

        if (job.IsRemote && !profile.RemotePreference)
            return 0.3;

        if (!job.IsRemote && profile.RemotePreference)
            return 0.4;

        // Both on-site - check location match
        if (string.IsNullOrWhiteSpace(profile.PreferredLocation) || string.IsNullOrWhiteSpace(job.Location))
            return 0.5;

        return profile.PreferredLocation.Equals(job.Location, StringComparison.OrdinalIgnoreCase) ? 1.0 : 0.3;
    }

    private static double CalculateJobTypeMatch(JobType[] preferred, JobType[] jobTypes)
    {
        if (preferred.Length == 0 || jobTypes.Length == 0)
            return 0.5;

        var match = preferred.Intersect(jobTypes).Any();
        return match ? 1.0 : 0.2;
    }

    private static double CalculateSalaryMatch(decimal? userMin, decimal? userMax, decimal? jobMin, decimal? jobMax)
    {
        if (!userMin.HasValue && !userMax.HasValue)
            return 0.5;

        if (!jobMin.HasValue && !jobMax.HasValue)
            return 0.5;

        var userRange = (userMin ?? 0, userMax ?? decimal.MaxValue);
        var jobRange = (jobMin ?? 0, jobMax ?? decimal.MaxValue);

        // Check overlap
        var overlapMin = Math.Max(userRange.Item1, jobRange.Item1);
        var overlapMax = Math.Min(userRange.Item2, jobRange.Item2);

        if (overlapMin > overlapMax)
            return 0.2; // No overlap

        // Calculate overlap ratio
        var userSpan = userRange.Item2 - userRange.Item1;
        var jobSpan = jobRange.Item2 - jobRange.Item1;
        var overlapSpan = overlapMax - overlapMin;

        if (userSpan == 0 || jobSpan == 0)
            return 0.5;

        var ratio = (double)overlapSpan / Math.Max((double)userSpan, (double)jobSpan);
        return Math.Min(1.0, ratio * 1.5);
    }

    private static double CalculateKeywordMatch(string[] keywords, JobPosting job)
    {
        if (keywords.Length == 0)
            return 0.5;

        var searchText = $"{job.Title} {job.Company} {job.Description}".ToLowerInvariant();
        var matches = keywords.Count(k => searchText.Contains(k.ToLowerInvariant()));

        return (double)matches / keywords.Length;
    }

    private static string[] GetMatchedPreferences(UserProfile profile, JobPosting job)
    {
        var matches = new List<string>();

        if (job.IsRemote && profile.RemotePreference)
            matches.Add("Remote work");

        if (profile.PreferredJobTypes.Intersect(job.JobTypes).Any())
            matches.Add("Preferred job type");

        if (!string.IsNullOrWhiteSpace(profile.PreferredLocation) &&
            profile.PreferredLocation.Equals(job.Location, StringComparison.OrdinalIgnoreCase))
            matches.Add("Preferred location");

        return matches.ToArray();
    }
}

// User profile service interface and implementation
public interface IUserProfileService
{
    Task<UserProfile?> GetProfileAsync(string userId, CancellationToken ct = default);
}

public sealed class UserProfile
{
    public string UserId { get; set; } = string.Empty;
    public string[] Skills { get; set; } = [];
    public ExperienceLevel ExperienceLevel { get; set; } = ExperienceLevel.Mid;
    public string? PreferredLocation { get; set; }
    public bool RemotePreference { get; set; }
    public JobType[] PreferredJobTypes { get; set; } = [];
    public decimal? SalaryExpectationMin { get; set; }
    public decimal? SalaryExpectationMax { get; set; }
    public string[] Keywords { get; set; } = [];
}

public sealed class UserProfileService : IUserProfileService
{
    private readonly IMongoDatabase _database;
    private readonly ILogger<UserProfileService> _logger;

    public UserProfileService(IMongoDatabase database, ILogger<UserProfileService> logger)
    {
        _database = database;
        _logger = logger;
    }

    public async Task<UserProfile?> GetProfileAsync(string userId, CancellationToken ct = default)
    {
        var collection = _database.GetCollection<UserProfile>("user_profiles");
        return await collection.Find(p => p.UserId == userId).FirstOrDefaultAsync(ct);
    }
}