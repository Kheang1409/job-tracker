using JobTracker.UserService.Application.Repositories;
using JobTracker.UserService.Domain.Entities;
using MediatR;

namespace JobTracker.UserService.Application.Jobs.Queries;

public record SearchJobsQuery(
    string UserId,
    string? Query = null,
    string? Location = null,
    bool? Remote = null,
    List<string>? ExperienceLevel = null,
    List<string>? JobType = null,
    decimal? SalaryMin = null,
    decimal? SalaryMax = null,
    string DatePosted = "week",
    int PageNumber = 1,
    int PageSize = 20,
    string SortBy = "relevance") : IRequest<PagedJobSearchResult>;

public record PagedJobSearchResult(
    List<JobSearchResult> Items,
    int TotalCount,
    int PageNumber,
    int PageSize,
    int TotalPages,
    bool HasNextPage,
    bool HasPreviousPage);

public record JobSearchResult(
    string Id,
    string Title,
    string Company,
    string? CompanyLogo,
    string Location,
    bool IsRemote,
    List<string> JobType,
    string ExperienceLevel,
    decimal? SalaryMin,
    decimal? SalaryMax,
    string SalaryCurrency,
    string Description,
    List<string> Requirements,
    List<string> Benefits,
    DateTime? PostedDate,
    string Source,
    string SourceUrl,
    int? MatchingScore,
    DuplicateClassification DuplicateClassification,
    string? DuplicateOfJobId);

public record GetJobDetailQuery(
    string UserId,
    string JobId) : IRequest<JobDetail?>;

public record JobDetail(
    string Id,
    string Title,
    string Company,
    string? CompanyLogo,
    string Location,
    bool IsRemote,
    List<string> JobType,
    string ExperienceLevel,
    decimal? SalaryMin,
    decimal? SalaryMax,
    string SalaryCurrency,
    string Description,
    string FullDescription,
    string ApplicationUrl,
    string? CompanyDescription,
    string? CompanySize,
    string? CompanyIndustry,
    List<string> Skills,
    List<string> MatchedSkills,
    List<string> MissingSkills,
    int? MatchingScore,
    DuplicateClassification DuplicateClassification,
    string? DuplicateOfJobId);

public record GetMatchingScoreQuery(
    string UserId,
    string JobId) : IRequest<MatchingScoreResult>;

public record MatchingScoreResult(
    string JobId,
    int Score,
    List<string> MatchedSkills,
    List<string> MissingSkills);

public record CheckDuplicateQuery(
    string UserId,
    string Company,
    string Title,
    string? Location) : IRequest<DuplicateCheckResult>;

public record DuplicateCheckResult(
    bool IsDuplicate,
    string? DuplicateOfJobId,
    string? ExistingJobId);

public class SearchJobsQueryHandler : IRequestHandler<SearchJobsQuery, PagedJobSearchResult>
{
    private readonly IJobRepository _jobRepository;

    public SearchJobsQueryHandler(IJobRepository jobRepository)
    {
        _jobRepository = jobRepository;
    }

    public async Task<PagedJobSearchResult> Handle(SearchJobsQuery request, CancellationToken cancellationToken)
    {
        // For now, return mock data - in production, this would query an external job API or database
        var mockJobs = CreateMockJobs(request.UserId);

        // Apply filters
        var filteredJobs = ApplyFilters(mockJobs, request);

        // Apply sorting
        filteredJobs = ApplySorting(filteredJobs, request.SortBy);

        // Pagination
        var totalCount = filteredJobs.Count;
        var totalPages = (int)Math.Ceiling((double)totalCount / request.PageSize);
        var pagedJobs = filteredJobs
            .Skip((request.PageNumber - 1) * request.PageSize)
            .Take(request.PageSize)
            .ToList();

        var results = pagedJobs.Select(j => new JobSearchResult(
            j.Id,
            j.Title,
            j.Company,
            j.CompanyLogo,
            j.Location ?? string.Empty,
            j.IsRemote,
            j.JobType,
            j.ExperienceLevel,
            j.SalaryMin,
            j.SalaryMax,
            j.SalaryCurrency,
            j.Description,
            j.Requirements,
            j.Benefits,
            j.PostedDate,
            j.Source,
            j.SourceUrl,
            j.MatchingScore,
            j.DuplicateClassification,
            j.DuplicateOfJobId)).ToList();

        return new PagedJobSearchResult(
            results,
            totalCount,
            request.PageNumber,
            request.PageSize,
            totalPages,
            request.PageNumber < totalPages,
            request.PageNumber > 1);
    }

    private List<Job> CreateMockJobs(string userId)
    {
        return new List<Job>
        {
            new Job(
                userId,
                "Google",
                "Senior Software Engineer",
                "Mountain View, CA",
                false,
                ["full-time"],
                "senior",
                180000,
                250000,
                "USD",
                "Join our team to build next-generation products.",
                ["C#", "TypeScript", "Angular", "Cloud"],
                ["Health insurance", "401k", "Stock options"],
                DateTime.UtcNow.AddDays(-2),
                "LinkedIn",
                "https://linkedin.com/jobs/123",
                "https://logo.google.com",
                "Google LLC",
                "100000+",
                "Technology",
                ["C#", "TypeScript", "Angular", "AWS", "GCP"]),
            new Job(
                userId,
                "Microsoft",
                "Full Stack Developer",
                "Redmond, WA",
                true,
                ["full-time"],
                "mid",
                140000,
                200000,
                "USD",
                "Build amazing applications with .NET and Azure.",
                ["C#", ".NET", "Azure", "React"],
                ["Health insurance", "Flexible hours", "Remote work"],
                DateTime.UtcNow.AddDays(-5),
                "Indeed",
                "https://indeed.com/jobs/456",
                "https://logo.microsoft.com",
                "Microsoft Corporation",
                "100000+",
                "Technology",
                ["C#", ".NET", "Azure", "React", "TypeScript"]),
            new Job(
                userId,
                "StartupXYZ",
                "Frontend Engineer",
                "San Francisco, CA",
                false,
                ["full-time", "contract"],
                "lead",
                160000,
                220000,
                "USD",
                "Lead frontend architecture for a fast-growing startup.",
                ["TypeScript", "React", "Next.js", "GraphQL"],
                ["Equity", "Health insurance", "Unlimited PTO"],
                DateTime.UtcNow.AddDays(-1),
                "LinkedIn",
                "https://linkedin.com/jobs/789",
                "https://logo.startupxyz.com",
                "StartupXYZ Inc",
                "50-200",
                "Technology",
                ["TypeScript", "React", "Next.js", "GraphQL", "Tailwind"]),
            new Job(
                userId,
                "Amazon",
                "Software Development Engineer II",
                "Seattle, WA",
                false,
                ["full-time"],
                "mid",
                150000,
                220000,
                "USD",
                "Work on scalable distributed systems.",
                ["Java", "Python", "AWS", "Distributed Systems"],
                ["Health insurance", "401k", "Stock options"],
                DateTime.UtcNow.AddDays(-3),
                "LinkedIn",
                "https://linkedin.com/jobs/101",
                "https://logo.amazon.com",
                "Amazon.com Inc",
                "100000+",
                "Technology",
                ["Java", "Python", "AWS", "Docker", "Kubernetes"]),
            new Job(
                userId,
                "Meta",
                "Frontend Software Engineer",
                "Menlo Park, CA",
                true,
                ["full-time"],
                "senior",
                190000,
                280000,
                "USD",
                "Build products used by billions of people.",
                ["React", "TypeScript", "GraphQL", "Jest"],
                ["Health insurance", "401k", "Free meals"],
                DateTime.UtcNow.AddDays(-7),
                "Indeed",
                "https://indeed.com/jobs/202",
                "https://logo.meta.com",
                "Meta Platforms Inc",
                "100000+",
                "Technology",
                ["React", "TypeScript", "GraphQL", "Jest", "Flow"])
        };
    }

    private List<Job> ApplyFilters(List<Job> jobs, SearchJobsQuery request)
    {
        var result = jobs;

        if (!string.IsNullOrWhiteSpace(request.Query))
        {
            var query = request.Query.ToLowerInvariant();
            result = result.Where(j =>
                j.Title.ToLowerInvariant().Contains(query) ||
                j.Company.ToLowerInvariant().Contains(query) ||
                j.Description.ToLowerInvariant().Contains(query)).ToList();
        }

        if (!string.IsNullOrWhiteSpace(request.Location))
        {
            var location = request.Location.ToLowerInvariant();
            result = result.Where(j =>
                j.Location?.ToLowerInvariant().Contains(location) ?? false).ToList();
        }

        if (request.Remote.HasValue)
        {
            result = result.Where(j => j.IsRemote == request.Remote.Value).ToList();
        }

        if (request.ExperienceLevel?.Count > 0)
        {
            result = result.Where(j => request.ExperienceLevel!.Contains(j.ExperienceLevel)).ToList();
        }

        if (request.JobType?.Count > 0)
        {
            result = result.Where(j => j.JobType.Any(t => request.JobType!.Contains(t))).ToList();
        }

        if (request.SalaryMin.HasValue)
        {
            result = result.Where(j => (j.SalaryMax ?? j.SalaryMin ?? 0) >= request.SalaryMin.Value).ToList();
        }

        if (request.SalaryMax.HasValue)
        {
            result = result.Where(j => (j.SalaryMin ?? j.SalaryMax ?? 0) <= request.SalaryMax.Value).ToList();
        }

        // Date posted filter - simplified
        if (request.DatePosted != "any")
        {
            var daysBack = request.DatePosted switch
            {
                "24h" => 1,
                "week" => 7,
                "month" => 30,
                _ => 7
            };
            var cutoff = DateTime.UtcNow.AddDays(-daysBack);
            result = result.Where(j => j.PostedDate >= cutoff).ToList();
        }

        return result;
    }

    private List<Job> ApplySorting(List<Job> jobs, string sortBy)
    {
        return sortBy switch
        {
            "date" => jobs.OrderByDescending(j => j.PostedDate ?? j.DiscoveredAt).ToList(),
            "salary" => jobs.OrderByDescending(j => j.SalaryMax ?? j.SalaryMin ?? 0).ToList(),
            _ => jobs.OrderByDescending(j => j.MatchingScore ?? 0).ThenByDescending(j => j.PostedDate ?? j.DiscoveredAt).ToList()
        };
    }
}

public class GetJobDetailQueryHandler : IRequestHandler<GetJobDetailQuery, JobDetail?>
{
    private readonly IJobRepository _jobRepository;

    public GetJobDetailQueryHandler(IJobRepository jobRepository)
    {
        _jobRepository = jobRepository;
    }

    public async Task<JobDetail?> Handle(GetJobDetailQuery request, CancellationToken cancellationToken)
    {
        var job = await _jobRepository.GetByIdAsync(request.JobId, cancellationToken);

        if (job == null || job.UserId != request.UserId)
            return null;

        return new JobDetail(
            job.Id,
            job.Title,
            job.Company,
            job.CompanyLogo,
            job.Location ?? string.Empty,
            job.IsRemote,
            job.JobType,
            job.ExperienceLevel,
            job.SalaryMin,
            job.SalaryMax,
            job.SalaryCurrency,
            job.Description,
            job.Description, // Full description
            job.SourceUrl,
            job.CompanyDescription,
            job.CompanySize,
            job.CompanyIndustry,
            job.Skills,
            job.MatchedSkills,
            job.MissingSkills,
            job.MatchingScore,
            job.DuplicateClassification,
            job.DuplicateOfJobId);
    }
}

public class GetMatchingScoreQueryHandler : IRequestHandler<GetMatchingScoreQuery, MatchingScoreResult>
{
    private readonly IJobRepository _jobRepository;
    private readonly IMasterProfileRepository _masterProfileRepository;

    public GetMatchingScoreQueryHandler(IJobRepository jobRepository, IMasterProfileRepository masterProfileRepository)
    {
        _jobRepository = jobRepository;
        _masterProfileRepository = masterProfileRepository;
    }

    public async Task<MatchingScoreResult> Handle(GetMatchingScoreQuery request, CancellationToken cancellationToken)
    {
        var job = await _jobRepository.GetByIdAsync(request.JobId, cancellationToken);

        if (job == null)
            throw new InvalidOperationException("Job not found.");

        // If already calculated, return cached
        if (job.MatchingScore.HasValue)
        {
            return new MatchingScoreResult(
                job.Id,
                job.MatchingScore.Value,
                job.MatchedSkills,
                job.MissingSkills);
        }

        // Calculate matching score based on master profile skills
        var masterProfile = await _masterProfileRepository.GetByUserIdAsync(job.UserId, cancellationToken);
        var userSkills = masterProfile?.ApprovedData?.Skills ?? masterProfile?.ExtractedData?.Skills ?? new List<string>();

        var jobSkills = job.Skills.Select(s => s.ToLowerInvariant()).ToHashSet();
        var userSkillSet = userSkills.Select(s => s.ToLowerInvariant()).ToHashSet();

        var matchedSkills = jobSkills.Intersect(userSkillSet).ToList();
        var missingSkills = jobSkills.Except(userSkillSet).ToList();

        var score = jobSkills.Count > 0
            ? (int)Math.Round((double)matchedSkills.Count / jobSkills.Count * 100)
            : 0;

        // Update job with calculated score
        job.UpdateMatchingResult(score, matchedSkills, missingSkills, masterProfile?.Id ?? "unknown");
        await _jobRepository.UpdateAsync(job, cancellationToken);

        return new MatchingScoreResult(job.Id, score, matchedSkills, missingSkills);
    }
}

public class CheckDuplicateQueryHandler : IRequestHandler<CheckDuplicateQuery, DuplicateCheckResult>
{
    private readonly IJobRepository _jobRepository;

    public CheckDuplicateQueryHandler(IJobRepository jobRepository)
    {
        _jobRepository = jobRepository;
    }

    public async Task<DuplicateCheckResult> Handle(CheckDuplicateQuery request, CancellationToken cancellationToken)
    {
        var existingJob = await _jobRepository.CheckDuplicateAsync(
            request.UserId, request.Company, request.Title, request.Location, cancellationToken);

        if (existingJob != null)
        {
            return new DuplicateCheckResult(true, existingJob.Id, existingJob.Id);
        }

        return new DuplicateCheckResult(false, null, null);
    }
}