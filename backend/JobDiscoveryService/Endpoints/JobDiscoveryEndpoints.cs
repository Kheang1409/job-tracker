using JobTracker.JobDiscoveryService.Application.Repositories;
using JobTracker.JobDiscoveryService.Domain.Entities;
using JobTracker.JobDiscoveryService.Application.Services;
using JobTracker.SharedKernel.Extensions;
using Microsoft.AspNetCore.Mvc;

namespace JobTracker.JobDiscoveryService.Endpoints;

public static class JobDiscoveryEndpoints
{
    public static IEndpointRouteBuilder MapJobDiscoveryEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/job-discovery")
            .WithTags("Job Discovery")
            .RequireAuthorization();

        // Job search
        group.MapGet("/search", SearchJobsAsync)
            .WithName("SearchJobs")
            .WithSummary("Search job postings")
            .Produces<PagedJobSearchResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status401Unauthorized);

        group.MapGet("/jobs/{id}", GetJobDetailAsync)
            .WithName("GetJobDetail")
            .WithSummary("Get job details by ID")
            .Produces<JobPosting>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status401Unauthorized);

        group.MapGet("/jobs/{id}/matching-score", GetMatchingScoreAsync)
            .WithName("GetMatchingScore")
            .WithSummary("Get matching score for a job")
            .Produces(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status401Unauthorized);

        group.MapPost("/check-duplicate", CheckDuplicateAsync)
            .WithName("CheckDuplicate")
            .WithSummary("Check if job is duplicate of existing application")
            .Produces(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status401Unauthorized);

        // Saved searches
        group.MapGet("/saved-searches", GetSavedSearchesAsync)
            .WithName("GetSavedSearches")
            .WithSummary("Get user's saved searches")
            .Produces<SavedSearch[]>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status401Unauthorized);

        group.MapPost("/saved-searches", CreateSavedSearchAsync)
            .WithName("CreateSavedSearch")
            .WithSummary("Create a new saved search")
            .Produces<SavedSearch>(StatusCodes.Status201Created)
            .Produces(StatusCodes.Status401Unauthorized);

        group.MapPut("/saved-searches/{id}", UpdateSavedSearchAsync)
            .WithName("UpdateSavedSearch")
            .WithSummary("Update a saved search")
            .Produces<SavedSearch>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status401Unauthorized);

        group.MapDelete("/saved-searches/{id}", DeleteSavedSearchAsync)
            .WithName("DeleteSavedSearch")
            .WithSummary("Delete a saved search")
            .Produces(StatusCodes.Status204NoContent)
            .Produces(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status401Unauthorized);

        group.MapPost("/saved-searches/{id}/run", RunSavedSearchAsync)
            .WithName("RunSavedSearch")
            .WithSummary("Run a saved search")
            .Produces<PagedJobSearchResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status401Unauthorized);

        // Job alerts
        group.MapGet("/alerts", GetJobAlertsAsync)
            .WithName("GetJobAlerts")
            .WithSummary("Get job alerts for user")
            .Produces<JobAlert[]>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status401Unauthorized);

        group.MapPost("/alerts/{id}/read", MarkAlertAsReadAsync)
            .WithName("MarkAlertAsRead")
            .WithSummary("Mark alert as read")
            .Produces(StatusCodes.Status204NoContent)
            .Produces(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status401Unauthorized);

        group.MapDelete("/alerts/{id}", DismissAlertAsync)
            .WithName("DismissAlert")
            .WithSummary("Dismiss a job alert")
            .Produces(StatusCodes.Status204NoContent)
            .Produces(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status401Unauthorized);

        // Extension capture
        group.MapPost("/capture", CaptureJobFromExtensionAsync)
            .WithName("CaptureJobFromExtension")
            .WithSummary("Capture job from browser extension")
            .Produces<JobPosting>(StatusCodes.Status201Created)
            .Produces(StatusCodes.Status401Unauthorized);

        // Admin: Trigger sync
        group.MapPost("/admin/sync", TriggerSyncAsync)
            .WithName("TriggerSync")
            .WithSummary("Manually trigger job sync")
            .RequireAuthorization("Admin")
            .Produces(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden);

        // Admin: Trigger expiration check
        group.MapPost("/admin/expire", TriggerExpirationAsync)
            .WithName("TriggerExpiration")
            .WithSummary("Manually trigger job expiration check")
            .RequireAuthorization("Admin")
            .Produces(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden);

        // Public: Get sync status
        group.MapGet("/sync-status", GetSyncStatusAsync)
            .WithName("GetSyncStatus")
            .WithSummary("Get last job sync status")
            .Produces<SyncStatusResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status401Unauthorized);

        return app;
    }

    private static async Task<IResult> SearchJobsAsync(
        [AsParameters] JobSearchFilters filters,
        IJobPostingRepository repository,
        HttpContext httpContext,
        CancellationToken ct)
    {
        var userId = httpContext.GetUserId();
        if (string.IsNullOrEmpty(userId))
            return Results.Unauthorized();

        filters.PageNumber = Math.Max(1, filters.PageNumber);
        filters.PageSize = Math.Clamp(filters.PageSize, 1, 100);

        var response = await repository.SearchAsync(filters, ct);
        return Results.Ok(response);
    }

    private static async Task<IResult> GetJobDetailAsync(
        string id,
        IJobPostingRepository repository,
        HttpContext httpContext,
        CancellationToken ct)
    {
        var userId = httpContext.GetUserId();
        if (string.IsNullOrEmpty(userId))
            return Results.Unauthorized();

        var job = await repository.GetByIdAsync(id, ct);
        return job is not null ? Results.Ok(job) : Results.NotFound();
    }

    private static async Task<IResult> GetMatchingScoreAsync(
        string id,
        IJobPostingRepository repository,
        IJobMatchingService matchingService,
        HttpContext httpContext,
        CancellationToken ct)
    {
        var userId = httpContext.GetUserId();
        if (string.IsNullOrEmpty(userId))
            return Results.Unauthorized();

        var job = await repository.GetByIdAsync(id, ct);
        if (job is null)
            return Results.NotFound();

        var score = await matchingService.CalculateMatchingScoreAsync(userId, job, ct);
        return Results.Ok(new { jobId = id, score });
    }

    private static async Task<IResult> CheckDuplicateAsync(
        [FromBody] JobSearchResultDto job,
        IJobPostingRepository repository,
        IJobApplicationRepository jobAppRepository,
        HttpContext httpContext,
        CancellationToken ct)
    {
        var userId = httpContext.GetUserId();
        if (string.IsNullOrEmpty(userId))
            return Results.Unauthorized();

        // Check if similar job exists in user's applications
        var isDuplicate = await jobAppRepository.ExistsAsync(userId, job.Company, job.Title, ct);

        return Results.Ok(new
        {
            isDuplicate,
            duplicateOf = isDuplicate ? $"{job.Company} - {job.Title}" : null,
            existingJobId = isDuplicate ? "existing-id" : null
        });
    }

    private static async Task<IResult> GetSavedSearchesAsync(
        ISavedSearchRepository repository,
        HttpContext httpContext,
        CancellationToken ct)
    {
        var userId = httpContext.GetUserId();
        if (string.IsNullOrEmpty(userId))
            return Results.Unauthorized();

        var searches = await repository.GetByUserIdAsync(userId, ct);
        return Results.Ok(searches);
    }

    private static async Task<IResult> CreateSavedSearchAsync(
        [FromBody] CreateSavedSearchRequest request,
        ISavedSearchRepository repository,
        HttpContext httpContext,
        CancellationToken ct)
    {
        var userId = httpContext.GetUserId();
        if (string.IsNullOrEmpty(userId))
            return Results.Unauthorized();

        var search = new SavedSearch
        {
            UserId = userId,
            Name = request.Name,
            Filters = request.Filters,
            AlertEnabled = request.AlertEnabled,
            AlertFrequency = request.AlertFrequency
        };

        await repository.CreateAsync(search, ct);
        return Results.Created($"/api/job-discovery/saved-searches/{search.Id}", search);
    }

    private static async Task<IResult> UpdateSavedSearchAsync(
        string id,
        [FromBody] UpdateSavedSearchRequest request,
        ISavedSearchRepository repository,
        HttpContext httpContext,
        CancellationToken ct)
    {
        var userId = httpContext.GetUserId();
        if (string.IsNullOrEmpty(userId))
            return Results.Unauthorized();

        var search = await repository.GetByIdAsync(id, ct);
        if (search is null || search.UserId != userId)
            return Results.NotFound();

        search.Name = request.Name ?? search.Name;
        search.Filters = request.Filters ?? search.Filters;
        search.AlertEnabled = request.AlertEnabled ?? search.AlertEnabled;
        search.AlertFrequency = request.AlertFrequency ?? search.AlertFrequency;

        await repository.UpdateAsync(search, ct);
        return Results.Ok(search);
    }

    private static async Task<IResult> DeleteSavedSearchAsync(
        string id,
        ISavedSearchRepository repository,
        HttpContext httpContext,
        CancellationToken ct)
    {
        var userId = httpContext.GetUserId();
        if (string.IsNullOrEmpty(userId))
            return Results.Unauthorized();

        var search = await repository.GetByIdAsync(id, ct);
        if (search is null || search.UserId != userId)
            return Results.NotFound();

        await repository.DeleteAsync(id, ct);
        return Results.NoContent();
    }

    private static async Task<IResult> RunSavedSearchAsync(
        string id,
        ISavedSearchRepository searchRepository,
        IJobPostingRepository jobRepository,
        HttpContext httpContext,
        CancellationToken ct)
    {
        var userId = httpContext.GetUserId();
        if (string.IsNullOrEmpty(userId))
            return Results.Unauthorized();

        var search = await searchRepository.GetByIdAsync(id, ct);
        if (search is null || search.UserId != userId)
            return Results.NotFound();

        search.LastRunAt = DateTime.UtcNow;
        search.RunCount++;
        await searchRepository.UpdateAsync(search, ct);

        var response = await jobRepository.SearchAsync(search.Filters, ct);
        return Results.Ok(response);
    }

    private static async Task<IResult> GetJobAlertsAsync(
        bool unreadOnly,
        IJobAlertRepository repository,
        HttpContext httpContext,
        CancellationToken ct)
    {
        var userId = httpContext.GetUserId();
        if (string.IsNullOrEmpty(userId))
            return Results.Unauthorized();

        var alerts = await repository.GetByUserIdAsync(userId, unreadOnly, ct);
        return Results.Ok(alerts);
    }

    private static async Task<IResult> MarkAlertAsReadAsync(
        string id,
        IJobAlertRepository repository,
        HttpContext httpContext,
        CancellationToken ct)
    {
        var userId = httpContext.GetUserId();
        if (string.IsNullOrEmpty(userId))
            return Results.Unauthorized();

        await repository.MarkAsReadAsync(id, userId, ct);
        return Results.NoContent();
    }

    private static async Task<IResult> DismissAlertAsync(
        string id,
        IJobAlertRepository repository,
        HttpContext httpContext,
        CancellationToken ct)
    {
        var userId = httpContext.GetUserId();
        if (string.IsNullOrEmpty(userId))
            return Results.Unauthorized();

        await repository.DeleteAsync(id, userId, ct);
        return Results.NoContent();
    }

    private static async Task<IResult> CaptureJobFromExtensionAsync(
        [FromBody] CaptureJobRequest request,
        IJobPostingRepository repository,
        HttpContext httpContext,
        CancellationToken ct)
    {
        var userId = httpContext.GetUserId();
        if (string.IsNullOrEmpty(userId))
            return Results.Unauthorized();

        var job = new JobPosting
        {
            Title = request.Title,
            Company = request.Company,
            CompanyLogoUrl = request.CompanyLogoUrl ?? string.Empty,
            Location = request.Location,
            IsRemote = request.IsRemote,
            JobTypes = request.JobTypes,
            ExperienceLevel = request.ExperienceLevel,
            SalaryMin = request.SalaryMin,
            SalaryMax = request.SalaryMax,
            SalaryCurrency = request.SalaryCurrency,
            Description = request.Description,
            Requirements = request.Requirements,
            Benefits = request.Benefits,
            PostedDate = request.PostedDate,
            Source = "extension",
            SourceUrl = request.SourceUrl,
            ExternalId = request.ExternalId ?? Guid.NewGuid().ToString(),
            Status = JobStatus.Active
        };

        await repository.CreateAsync(job, ct);
        return Results.Created($"/api/job-discovery/jobs/{job.Id}", job);
    }

    private static async Task<IResult> TriggerSyncAsync(
        IJobSyncService syncService,
        CancellationToken ct)
    {
        await syncService.SyncAllSourcesAsync(ct);
        return Results.Ok(new { message = "Sync triggered successfully" });
    }

    private static async Task<IResult> TriggerExpirationAsync(
        IJobSyncService syncService,
        CancellationToken ct)
    {
        var count = await syncService.ExpireOldJobsAsync(ct);
        return Results.Ok(new { message = $"Marked {count} jobs as expired" });
    }

    private static Task<IResult> GetSyncStatusAsync(
        ISyncStatusService syncStatus,
        HttpContext httpContext,
        CancellationToken ct)
    {
        var userId = httpContext.GetUserId();
        if (string.IsNullOrEmpty(userId))
            return Task.FromResult(Results.Unauthorized());

        var response = new SyncStatusResponse
        {
            LastSyncTime = syncStatus.LastSyncTime,
            LastSyncJobCount = syncStatus.LastSyncJobCount,
            LastSyncTimeAgo = syncStatus.LastSyncTime.HasValue
                ? FormatTimeAgo(syncStatus.LastSyncTime.Value)
                : "Never"
        };

        return Task.FromResult(Results.Ok(response));
    }

    private static string FormatTimeAgo(DateTime utcTime)
    {
        var diff = DateTime.UtcNow - utcTime;
        if (diff.TotalMinutes < 1) return "Just now";
        if (diff.TotalMinutes < 60) return $"{(int)diff.TotalMinutes} min ago";
        if (diff.TotalHours < 24) return $"{(int)diff.TotalHours} hr ago";
        return $"{(int)diff.TotalDays} day ago";
    }
}

// DTOs
public sealed record JobSearchResultDto
{
    public string Company { get; init; } = string.Empty;
    public string Title { get; init; } = string.Empty;
}

public sealed record CreateSavedSearchRequest
{
    public string Name { get; init; } = string.Empty;
    public JobSearchFilters Filters { get; init; } = new();
    public bool AlertEnabled { get; init; }
    public string AlertFrequency { get; init; } = "daily";
}

public sealed record UpdateSavedSearchRequest
{
    public string? Name { get; init; }
    public JobSearchFilters? Filters { get; init; }
    public bool? AlertEnabled { get; init; }
    public string? AlertFrequency { get; init; }
}

public sealed record CaptureJobRequest
{
    public string Title { get; init; } = string.Empty;
    public string Company { get; init; } = string.Empty;
    public string? CompanyLogoUrl { get; init; }
    public string Location { get; init; } = string.Empty;
    public bool IsRemote { get; init; }
    public JobType[] JobTypes { get; init; } = [];
    public ExperienceLevel ExperienceLevel { get; init; }
    public decimal? SalaryMin { get; init; }
    public decimal? SalaryMax { get; init; }
    public string SalaryCurrency { get; init; } = "USD";
    public string Description { get; init; } = string.Empty;
    public string Requirements { get; init; } = string.Empty;
    public string Benefits { get; init; } = string.Empty;
    public DateTime PostedDate { get; init; }
    public string SourceUrl { get; init; } = string.Empty;
    public string? ExternalId { get; init; }
}

public sealed record SyncStatusResponse
{
    public DateTime? LastSyncTime { get; init; }
    public int LastSyncJobCount { get; init; }
    public string LastSyncTimeAgo { get; init; } = string.Empty;
}