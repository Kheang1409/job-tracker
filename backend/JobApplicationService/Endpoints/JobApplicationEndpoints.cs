using JobTracker.JobApplicationService.Contracts.JobApplications;
using JobTracker.JobApplicationService.Domain.Entities;
using JobTracker.JobApplicationService.Hubs;
using JobTracker.JobApplicationService.Application.JobApplications;
using JobTracker.JobApplicationService.Application.Repositories;
using MediatR;
using Microsoft.AspNetCore.SignalR;

namespace JobTracker.JobApplicationService.Endpoints;

public static class JobApplicationEndpoints
{
    public static IEndpointRouteBuilder MapJobApplicationEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var applications = endpoints.MapGroup("/api/job-applications").RequireAuthorization();
        applications.MapGet("", GetApplications);
        applications.MapGet("/statistics", GetStatistics);
        applications.MapPost("/export", ExportApplications);
        applications.MapPost("", CreateApplication);
        applications.MapPut("/{id}", UpdateApplication);
        applications.MapDelete("/{id}", DeleteApplication);
        applications.MapPost("/bulk/update-status", BulkUpdateStatus);
        applications.MapPost("/bulk/delete", BulkDelete);
        return endpoints;
    }

    private static async Task<IResult> GetApplications(
        HttpContext context,
        IMediator mediator,
        int pageNumber = 1,
        int pageSize = 20,
        string? searchTerm = null,
        string? status = null,
        string? company = null,
        DateTime? fromDate = null,
        DateTime? toDate = null)
    {
        var query = new GetJobApplicationsQuery(
            context.GetUserId(),
            pageNumber,
            pageSize,
            searchTerm,
            status,
            company,
            fromDate,
            toDate);

        var result = await mediator.Send(query);

        var response = new PagedResponse<JobApplication>(
            result.Items,
            result.TotalCount,
            result.PageNumber,
            result.PageSize,
            result.TotalPages,
            result.HasNextPage,
            result.HasPreviousPage);

        return Results.Ok(response);
    }

    private static async Task<IResult> GetStatistics(HttpContext context, IJobApplicationRepository repository)
    {
        var stats = await repository.GetStatisticsAsync(context.GetUserId(), context.RequestAborted);

        var response = new JobApplicationStatisticsResponse(
            stats.TotalApplications,
            stats.SavedCount,
            stats.AppliedCount,
            stats.InterviewCount,
            stats.OfferCount,
            stats.RejectedCount,
            stats.ApplicationsByMonth,
            stats.ApplicationsBySource,
            stats.ApplicationsByCompany);

        return Results.Ok(response);
    }

    private static async Task<IResult> CreateApplication(
        CreateJobApplicationRequest request,
        HttpContext context,
        IMediator mediator,
        IHubContext<JobApplicationsHub> hub)
    {
        var userId = context.GetUserId();
        var application = await mediator.Send(new CreateJobApplicationCommand(
            userId, request.Company, request.Role, request.Source, request.Status,
            request.AppliedOn, request.Url, request.Notes, request.ReminderAt));
        await hub.Clients.User(userId).SendAsync("ApplicationCreated", application);
        return Results.Created($"/api/job-applications/{application.Id}", application);
    }

    private static async Task<IResult> UpdateApplication(
        string id,
        UpdateJobApplicationRequest request,
        HttpContext context,
        IMediator mediator,
        IHubContext<JobApplicationsHub> hub)
    {
        var userId = context.GetUserId();
        var application = await mediator.Send(new UpdateJobApplicationCommand(
            userId, id, request.Company, request.Role, request.Source, request.Status,
            request.AppliedOn, request.Url, request.Notes, request.ReminderAt));
        await hub.Clients.User(userId).SendAsync("ApplicationUpdated", application);
        return Results.Ok(application);
    }

    private static async Task<IResult> DeleteApplication(
        string id,
        HttpContext context,
        IMediator mediator,
        IHubContext<JobApplicationsHub> hub)
    {
        var userId = context.GetUserId();
        var deleted = await mediator.Send(new DeleteJobApplicationCommand(userId, id));
        if (deleted)
            await hub.Clients.User(userId).SendAsync("ApplicationDeleted", id);
        return deleted ? Results.NoContent() : Results.NotFound();
    }

    private static async Task<IResult> BulkUpdateStatus(
        BulkUpdateStatusRequest request,
        HttpContext context,
        IJobApplicationRepository repository,
        IHubContext<JobApplicationsHub> hub)
    {
        var userId = context.GetUserId();
        var affectedCount = await repository.BulkUpdateStatusAsync(userId, request.Ids, request.Status, context.RequestAborted);

        // Notify about each updated application
        foreach (var id in request.Ids)
        {
            var app = await repository.GetByIdAsync(userId, id);
            if (app != null)
                await hub.Clients.User(userId).SendAsync("ApplicationUpdated", app);
        }

        return Results.Ok(new BulkOperationResponse(affectedCount));
    }

    private static async Task<IResult> BulkDelete(
        BulkUpdateStatusRequest request,
        HttpContext context,
        IJobApplicationRepository repository,
        IHubContext<JobApplicationsHub> hub)
    {
        var userId = context.GetUserId();
        var affectedCount = await repository.BulkDeleteAsync(userId, request.Ids, context.RequestAborted);

        // Notify about each deleted application
        foreach (var id in request.Ids)
        {
            await hub.Clients.User(userId).SendAsync("ApplicationDeleted", id);
        }

        return Results.Ok(new BulkOperationResponse(affectedCount));
    }

    private static async Task<IResult> ExportApplications(
        ExportJobApplicationsRequest request,
        HttpContext context,
        IMediator mediator)
    {
        var command = new ExportJobApplicationsCommand(
            context.GetUserId(),
            request.SearchTerm,
            request.Status,
            request.Company,
            request.FromDate,
            request.ToDate,
            request.Format);

        var response = await mediator.Send(command);

        return Results.File(response.Content, response.ContentType, response.FileName);
    }
}