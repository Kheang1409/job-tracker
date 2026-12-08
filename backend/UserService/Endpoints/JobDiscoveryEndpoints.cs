using JobTracker.UserService.Application.Jobs.Commands;
using JobTracker.UserService.Application.Jobs.Queries;
using JobTracker.UserService.Domain.Entities;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace JobTracker.UserService.API.Endpoints;

public static class JobDiscoveryEndpoints
{
    public static IEndpointRouteBuilder MapJobDiscoveryEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var jobDiscovery = endpoints.MapGroup("/api/job-discovery").RequireAuthorization();

        // Job Search
        jobDiscovery.MapGet("/search", SearchJobs)
            .Produces<PagedJobSearchResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status401Unauthorized);

        jobDiscovery.MapGet("/jobs/{jobId}", GetJobDetail)
            .Produces<JobDetailResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status401Unauthorized);

        jobDiscovery.MapGet("/jobs/{jobId}/matching-score", GetMatchingScore)
            .Produces<MatchingScoreResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status401Unauthorized);

        jobDiscovery.MapPost("/check-duplicate", CheckDuplicate)
            .Produces<DuplicateCheckResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status401Unauthorized);

        // Saved Searches
        jobDiscovery.MapGet("/saved-searches", GetSavedSearches)
            .Produces<List<SavedSearchResponse>>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status401Unauthorized);

        jobDiscovery.MapPost("/saved-searches", CreateSavedSearch)
            .Produces<SavedSearchResponse>(StatusCodes.Status201Created)
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status401Unauthorized);

        jobDiscovery.MapPut("/saved-searches/{id}", UpdateSavedSearch)
            .Produces<SavedSearchResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status401Unauthorized);

        jobDiscovery.MapDelete("/saved-searches/{id}", DeleteSavedSearch)
            .Produces(StatusCodes.Status204NoContent)
            .Produces(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status401Unauthorized);

        jobDiscovery.MapPost("/saved-searches/{id}/run", RunSavedSearch)
            .Produces<PagedJobSearchResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status401Unauthorized);

        // Job Alerts
        jobDiscovery.MapGet("/alerts", GetJobAlerts)
            .Produces<List<JobAlertResponse>>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status401Unauthorized);

        jobDiscovery.MapPost("/alerts/{id}/read", MarkAlertAsRead)
            .Produces(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status401Unauthorized);

        jobDiscovery.MapDelete("/alerts/{id}", DismissAlert)
            .Produces(StatusCodes.Status204NoContent)
            .Produces(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status401Unauthorized);

        // Capture from extension
        jobDiscovery.MapPost("/capture", CaptureJobFromExtension)
            .Produces<JobSearchResultResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status401Unauthorized);

        return endpoints;
    }

    private static async Task<Results<Ok<PagedJobSearchResponse>, UnauthorizedHttpResult>> SearchJobs(
        HttpContext context,
        IMediator mediator,
        [FromQuery] string? query,
        [FromQuery] string? location,
        [FromQuery] bool? remote,
        [FromQuery] string? experienceLevel,
        [FromQuery] string? jobType,
        [FromQuery] decimal? salaryMin,
        [FromQuery] decimal? salaryMax,
        [FromQuery] string datePosted = "week",
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string sortBy = "relevance")
    {
        var userId = context.GetUserId();

        var expLevels = string.IsNullOrWhiteSpace(experienceLevel) ? null : experienceLevel.Split(',').ToList();
        var jobTypes = string.IsNullOrWhiteSpace(jobType) ? null : jobType.Split(',').ToList();

        var queryObj = new SearchJobsQuery(
            userId, query, location, remote, expLevels, jobTypes,
            salaryMin, salaryMax, datePosted, pageNumber, pageSize, sortBy);

        var result = await mediator.Send(queryObj);

        var response = new PagedJobSearchResponse(
            result.Items.Select(MapToJobSearchResult).ToList(),
            result.TotalCount,
            result.PageNumber,
            result.PageSize,
            result.TotalPages,
            result.HasNextPage,
            result.HasPreviousPage);

        return TypedResults.Ok(response);
    }

    private static async Task<Results<Ok<JobDetailResponse>, NotFound, UnauthorizedHttpResult>> GetJobDetail(
        string jobId,
        HttpContext context,
        IMediator mediator)
    {
        var userId = context.GetUserId();
        var job = await mediator.Send(new GetJobDetailQuery(userId, jobId));

        if (job == null)
            return TypedResults.NotFound();

        var response = new JobDetailResponse(
            job.Id, job.Title, job.Company, job.CompanyLogo, job.Location, job.IsRemote,
            job.JobType, job.ExperienceLevel, job.SalaryMin, job.SalaryMax, job.SalaryCurrency,
            job.Description, job.FullDescription, job.ApplicationUrl,
            job.CompanyDescription, job.CompanySize, job.CompanyIndustry,
            job.Skills, job.MatchedSkills, job.MissingSkills,
            job.MatchingScore, job.DuplicateClassification.ToString(), job.DuplicateOfJobId);

        return TypedResults.Ok(response);
    }

    private static async Task<Results<Ok<MatchingScoreResponse>, NotFound, UnauthorizedHttpResult>> GetMatchingScore(
        string jobId,
        HttpContext context,
        IMediator mediator)
    {
        var userId = context.GetUserId();
        var result = await mediator.Send(new GetMatchingScoreQuery(userId, jobId));

        var response = new MatchingScoreResponse(result.JobId, result.Score, result.MatchedSkills, result.MissingSkills);
        return TypedResults.Ok(response);
    }

    private static async Task<Results<Ok<DuplicateCheckResponse>, UnauthorizedHttpResult>> CheckDuplicate(
        HttpContext context,
        IMediator mediator,
        [FromBody] CheckDuplicateRequest request)
    {
        var userId = context.GetUserId();
        var result = await mediator.Send(new CheckDuplicateQuery(userId, request.Company, request.Title, request.Location));

        var response = new DuplicateCheckResponse(result.IsDuplicate, result.DuplicateOfJobId, result.ExistingJobId);
        return TypedResults.Ok(response);
    }

    private static async Task<Results<Ok<List<SavedSearchResponse>>, UnauthorizedHttpResult>> GetSavedSearches(
        HttpContext context,
        IMediator mediator)
    {
        var userId = context.GetUserId();
        var searches = await mediator.Send(new GetSavedSearchesQuery(userId));

        var response = searches.Select(s => new SavedSearchResponse(
            s.Id, s.Name, MapToJobSearchFilters(s.Filters), s.AlertEnabled, s.AlertFrequency.ToString(),
            s.CreatedAt, s.LastRunAt)).ToList();

        return TypedResults.Ok(response);
    }

    private static async Task<Results<Created<SavedSearchResponse>, BadRequest<string>, UnauthorizedHttpResult>> CreateSavedSearch(
        HttpContext context,
        IMediator mediator,
        [FromBody] CreateSavedSearchRequest request)
    {
        var userId = context.GetUserId();

        if (string.IsNullOrWhiteSpace(request.Name))
            return TypedResults.BadRequest("Name is required.");

        var command = new CreateSavedSearchCommand(
            userId, request.Name, MapToJobSearchFilters(request.Filters), request.AlertEnabled,
            Enum.Parse<AlertFrequency>(request.AlertFrequency, true));

        var savedSearch = await mediator.Send(command);

        var response = new SavedSearchResponse(
            savedSearch.Id, savedSearch.Name, new JobSearchFilters(
                request.Filters.Query, request.Filters.Location, request.Filters.Remote,
                request.Filters.ExperienceLevel, request.Filters.JobType,
                request.Filters.SalaryMin, request.Filters.SalaryMax,
                request.Filters.DatePosted, request.Filters.PageNumber,
                request.Filters.PageSize, request.Filters.SortBy),
            savedSearch.AlertEnabled, savedSearch.AlertFrequency.ToString(),
            savedSearch.CreatedAt, savedSearch.LastRunAt);

        return TypedResults.Created($"/api/job-discovery/saved-searches/{savedSearch.Id}", response);
    }

    private static async Task<Results<Ok<SavedSearchResponse>, NotFound, BadRequest<string>, UnauthorizedHttpResult>> UpdateSavedSearch(
        string id,
        HttpContext context,
        IMediator mediator,
        [FromBody] UpdateSavedSearchRequest request)
    {
        var userId = context.GetUserId();

        var command = new UpdateSavedSearchCommand(
            userId, id, request.Name,
            request.Filters != null ? MapToJobSearchFilters(request.Filters) : null,
            request.AlertEnabled,
            request.AlertFrequency != null ? Enum.Parse<AlertFrequency>(request.AlertFrequency, true) : null);

        try
        {
            var savedSearch = await mediator.Send(command);
            var response = new SavedSearchResponse(
                savedSearch.Id, savedSearch.Name, MapToJobSearchFilters(savedSearch.Filters),
                savedSearch.AlertEnabled, savedSearch.AlertFrequency.ToString(),
                savedSearch.CreatedAt, savedSearch.LastRunAt);

            return TypedResults.Ok(response);
        }
        catch (InvalidOperationException)
        {
            return TypedResults.NotFound();
        }
        catch (UnauthorizedAccessException)
        {
            return TypedResults.NotFound();
        }
    }

    private static async Task<Results<NoContent, NotFound, UnauthorizedHttpResult>> DeleteSavedSearch(
        string id,
        HttpContext context,
        IMediator mediator)
    {
        var userId = context.GetUserId();

        try
        {
            await mediator.Send(new DeleteSavedSearchCommand(userId, id));
            return TypedResults.NoContent();
        }
        catch (InvalidOperationException)
        {
            return TypedResults.NotFound();
        }
        catch (UnauthorizedAccessException)
        {
            return TypedResults.NotFound();
        }
    }

    private static async Task<Results<Ok<PagedJobSearchResponse>, NotFound, UnauthorizedHttpResult>> RunSavedSearch(
        string id,
        HttpContext context,
        IMediator mediator)
    {
        var userId = context.GetUserId();

        try
        {
            var result = await mediator.Send(new RunSavedSearchCommand(userId, id));
            var response = new PagedJobSearchResponse(
                result.Items.Select(MapToJobSearchResult).ToList(),
                result.TotalCount, result.PageNumber, result.PageSize,
                result.TotalPages, result.HasNextPage, result.HasPreviousPage);

            return TypedResults.Ok(response);
        }
        catch (InvalidOperationException)
        {
            return TypedResults.NotFound();
        }
        catch (UnauthorizedAccessException)
        {
            return TypedResults.NotFound();
        }
    }

    private static async Task<Results<Ok<List<JobAlertResponse>>, UnauthorizedHttpResult>> GetJobAlerts(
        HttpContext context,
        IMediator mediator,
        [FromQuery] bool unreadOnly = false)
    {
        var userId = context.GetUserId();
        var alerts = await mediator.Send(new GetJobAlertsQuery(userId, unreadOnly));

        var response = alerts.Select(a => new JobAlertResponse(
            a.Id, a.SearchId, a.JobId, a.JobTitle, a.Company, a.SentAt, a.Read)).ToList();

        return TypedResults.Ok(response);
    }

    private static async Task<Results<Ok, NotFound, UnauthorizedHttpResult>> MarkAlertAsRead(
        string id,
        HttpContext context,
        IMediator mediator)
    {
        var userId = context.GetUserId();

        try
        {
            await mediator.Send(new MarkAlertAsReadCommand(userId, id));
            return TypedResults.Ok();
        }
        catch (InvalidOperationException)
        {
            return TypedResults.NotFound();
        }
        catch (UnauthorizedAccessException)
        {
            return TypedResults.NotFound();
        }
    }

    private static async Task<Results<NoContent, NotFound, UnauthorizedHttpResult>> DismissAlert(
        string id,
        HttpContext context,
        IMediator mediator)
    {
        var userId = context.GetUserId();

        try
        {
            await mediator.Send(new DismissAlertCommand(userId, id));
            return TypedResults.NoContent();
        }
        catch (InvalidOperationException)
        {
            return TypedResults.NotFound();
        }
        catch (UnauthorizedAccessException)
        {
            return TypedResults.NotFound();
        }
    }

    private static async Task<Results<Ok<JobSearchResultResponse>, BadRequest<string>, UnauthorizedHttpResult>> CaptureJobFromExtension(
        HttpContext context,
        IMediator mediator,
        [FromBody] CaptureJobFromExtensionRequest request)
    {
        var userId = context.GetUserId();

        var command = new CaptureJobFromExtensionCommand(
            userId, request.Company, request.Title, request.Location, request.IsRemote,
            request.JobType, request.ExperienceLevel, request.SalaryMin, request.SalaryMax,
            request.SalaryCurrency, request.Description, request.Requirements, request.Benefits,
            request.PostedDate, request.Source, request.SourceUrl, request.CompanyLogo,
            request.CompanyDescription, request.CompanySize, request.CompanyIndustry, request.Skills);

        var result = await mediator.Send(command);

        var response = new JobSearchResultResponse(
            result.Id, result.Title, result.Company, result.CompanyLogo, result.Location, result.IsRemote,
            result.JobType, result.ExperienceLevel, result.SalaryMin, result.SalaryMax, result.SalaryCurrency,
            result.Description, result.Requirements, result.Benefits, result.PostedDate, result.Source,
            result.SourceUrl, result.MatchingScore, result.DuplicateClassification.ToString(), result.DuplicateOfJobId);

        return TypedResults.Ok(response);
    }

    private static JobSearchResultResponse MapToJobSearchResult(JobSearchResult j) => new(
        j.Id, j.Title, j.Company, j.CompanyLogo, j.Location, j.IsRemote, j.JobType,
        j.ExperienceLevel, j.SalaryMin, j.SalaryMax, j.SalaryCurrency, j.Description,
        j.Requirements, j.Benefits, j.PostedDate, j.Source, j.SourceUrl,
        j.MatchingScore, j.DuplicateClassification.ToString(), j.DuplicateOfJobId);

    private static JobTracker.UserService.Domain.Entities.JobSearchFilters MapToJobSearchFilters(JobSearchFiltersRequest request) => new JobTracker.UserService.Domain.Entities.JobSearchFilters()
    {
        Query = request.Query,
        Location = request.Location,
        Remote = request.Remote,
        ExperienceLevel = request.ExperienceLevel ?? [],
        JobType = request.JobType ?? [],
        SalaryMin = request.SalaryMin,
        SalaryMax = request.SalaryMax,
        DatePosted = request.DatePosted,
        PageNumber = request.PageNumber,
        PageSize = request.PageSize,
        SortBy = request.SortBy
    };

    private static JobSearchFilters MapToJobSearchFilters(JobTracker.UserService.Domain.Entities.JobSearchFilters s) => new JobSearchFilters(
    s.Query, s.Location, s.Remote,
    s.ExperienceLevel, s.JobType,
    s.SalaryMin, s.SalaryMax,
    s.DatePosted, s.PageNumber,
    s.PageSize, s.SortBy);
}

// Contracts
public record PagedJobSearchResponse(
    List<JobSearchResultResponse> Items,
    int TotalCount, int PageNumber, int PageSize, int TotalPages,
    bool HasNextPage, bool HasPreviousPage);

public record JobSearchResultResponse(
    string Id, string Title, string Company, string? CompanyLogo, string Location, bool IsRemote,
    List<string> JobType, string ExperienceLevel,
    decimal? SalaryMin, decimal? SalaryMax, string SalaryCurrency,
    string Description, List<string> Requirements, List<string> Benefits,
    DateTime? PostedDate, string Source, string SourceUrl,
    int? MatchingScore, string DuplicateClassification, string? DuplicateOfJobId);

public record JobDetailResponse(
    string Id, string Title, string Company, string? CompanyLogo, string Location, bool IsRemote,
    List<string> JobType, string ExperienceLevel,
    decimal? SalaryMin, decimal? SalaryMax, string SalaryCurrency,
    string Description, string FullDescription, string ApplicationUrl,
    string? CompanyDescription, string? CompanySize, string? CompanyIndustry,
    List<string> Skills, List<string> MatchedSkills, List<string> MissingSkills,
    int? MatchingScore, string DuplicateClassification, string? DuplicateOfJobId);

public record MatchingScoreResponse(string JobId, int Score, List<string> MatchedSkills, List<string> MissingSkills);

public record DuplicateCheckResponse(bool IsDuplicate, string? DuplicateOfJobId, string? ExistingJobId);

public record CheckDuplicateRequest(string Company, string Title, string? Location);

public record SavedSearchResponse(
    string Id, string Name, JobSearchFilters Filters, bool AlertEnabled, string AlertFrequency,
    DateTime CreatedAt, DateTime? LastRunAt);

public record JobSearchFiltersRequest(
    string? Query, string? Location, bool? Remote, List<string>? ExperienceLevel, List<string>? JobType,
    decimal? SalaryMin, decimal? SalaryMax, string DatePosted, int PageNumber, int PageSize, string SortBy);

public record JobSearchFilters(
    string? Query, string? Location, bool? Remote, List<string>? ExperienceLevel, List<string>? JobType,
    decimal? SalaryMin, decimal? SalaryMax, string DatePosted, int PageNumber, int PageSize, string SortBy);

public record CreateSavedSearchRequest(
    string Name, JobSearchFiltersRequest Filters, bool AlertEnabled, string AlertFrequency);

public record UpdateSavedSearchRequest(
    string? Name, JobSearchFiltersRequest? Filters, bool? AlertEnabled, string? AlertFrequency);

public record JobAlertResponse(string Id, string SearchId, string JobId, string JobTitle, string Company, DateTime SentAt, bool Read);

public record CaptureJobFromExtensionRequest(
    string Company, string Title, string? Location, bool IsRemote,
    List<string> JobType, string ExperienceLevel,
    decimal? SalaryMin, decimal? SalaryMax, string SalaryCurrency,
    string Description, List<string> Requirements, List<string> Benefits,
    DateTime? PostedDate, string Source, string SourceUrl,
    string? CompanyLogo, string? CompanyDescription, string? CompanySize, string? CompanyIndustry,
    List<string> Skills);