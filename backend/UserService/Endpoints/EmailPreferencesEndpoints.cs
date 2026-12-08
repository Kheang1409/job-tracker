using JobTracker.UserService.Application.Email.Commands;
using JobTracker.UserService.Application.Email.Queries;
using JobTracker.UserService.Domain.Entities;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace JobTracker.UserService.API.Endpoints;

public static class EmailPreferencesEndpoints
{
    public static IEndpointRouteBuilder MapEmailPreferencesEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var emailPrefs = endpoints.MapGroup("/api/email-preferences").RequireAuthorization();

        emailPrefs.MapGet("", GetEmailDeliveryPreferences)
            .Produces<EmailDeliveryPreferencesResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status401Unauthorized);

        emailPrefs.MapPut("", UpdateEmailDeliveryPreferences)
            .Produces<EmailDeliveryPreferencesResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status401Unauthorized);

        emailPrefs.MapPost("/unsubscribe-token", RegenerateUnsubscribeToken)
            .Produces<EmailDeliveryPreferencesResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status401Unauthorized);

        // Public unsubscribe endpoint (no auth required)
        var publicEndpoints = endpoints.MapGroup("/api/email-preferences/public");
        publicEndpoints.MapPost("/unsubscribe", UnsubscribeFromAll)
            .Produces<UnsubscribeResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status404NotFound);

        return endpoints;
    }

    private static async Task<Results<Ok<EmailDeliveryPreferencesResponse>, UnauthorizedHttpResult>> GetEmailDeliveryPreferences(
        HttpContext context,
        IMediator mediator)
    {
        var userId = context.GetUserId();
        var preferences = await mediator.Send(new GetEmailDeliveryPreferencesQuery(userId));

        var response = preferences != null ? MapToResponse(preferences) : GetDefaultResponse(userId);
        return TypedResults.Ok(response);
    }

    private static async Task<Results<Ok<EmailDeliveryPreferencesResponse>, BadRequest<string>, UnauthorizedHttpResult>> UpdateEmailDeliveryPreferences(
        HttpContext context,
        IMediator mediator,
        [FromBody] UpdateEmailDeliveryPreferencesRequest request)
    {
        var userId = context.GetUserId();

        if (request.DailyDigestMaxJobs.HasValue && (request.DailyDigestMaxJobs < 1 || request.DailyDigestMaxJobs > 50))
            return TypedResults.BadRequest("DailyDigestMaxJobs must be between 1 and 50.");

        if (!string.IsNullOrWhiteSpace(request.DailyDigestTime))
        {
            if (!TimeSpan.TryParse(request.DailyDigestTime, out _))
                return TypedResults.BadRequest("Invalid DailyDigestTime format. Use hh:mm:ss.");
        }

        DigestFrequency? dailyDigestFrequency = null;
        if (!string.IsNullOrWhiteSpace(request.DailyDigestFrequency))
        {
            if (!Enum.TryParse<DigestFrequency>(request.DailyDigestFrequency, true, out var parsed))
                return TypedResults.BadRequest("Invalid DailyDigestFrequency value.");
            dailyDigestFrequency = parsed;
        }

        DocumentDeliveryMode? documentDeliveryMode = null;
        if (!string.IsNullOrWhiteSpace(request.DocumentDeliveryMode))
        {
            if (!Enum.TryParse<DocumentDeliveryMode>(request.DocumentDeliveryMode, true, out var parsed))
                return TypedResults.BadRequest("Invalid DocumentDeliveryMode value.");
            documentDeliveryMode = parsed;
        }

        TimeSpan? dailyDigestTime = null;
        if (!string.IsNullOrWhiteSpace(request.DailyDigestTime))
        {
            if (!TimeSpan.TryParse(request.DailyDigestTime, out var parsed))
                return TypedResults.BadRequest("Invalid DailyDigestTime format. Use hh:mm:ss.");
            dailyDigestTime = parsed;
        }

        var command = new UpdateEmailDeliveryPreferencesCommand(
            userId,
            request.EmailNotificationsEnabled,
            request.DailyDigestEnabled,
            dailyDigestTime,
            dailyDigestFrequency,
            request.DailyDigestMaxJobs,
            request.DailyDigestIncludeMatchesOnly,
            request.DocumentDeliveryEnabled,
            documentDeliveryMode,
            request.IncludeResumeInDelivery,
            request.IncludeCoverLetterInDelivery,
            request.ApplicationStatusNotificationsEnabled,
            request.ApplicationStatusesToNotify,
            request.NotifyOnNewMatches,
            request.NotifyOnDocumentReady,
            request.NotifyOnApplicationStatusChange,
            request.IncludeJobsInDigest);

        var preferences = await mediator.Send(command);
        var response = MapToResponse(preferences);
        return TypedResults.Ok(response);
    }

    private static async Task<Results<Ok<EmailDeliveryPreferencesResponse>, UnauthorizedHttpResult>> RegenerateUnsubscribeToken(
        HttpContext context,
        IMediator mediator)
    {
        var userId = context.GetUserId();
        var preferences = await mediator.Send(new RegenerateUnsubscribeTokenCommand(userId));
        var response = MapToResponse(preferences);
        return TypedResults.Ok(response);
    }

    private static async Task<Results<Ok<UnsubscribeResponse>, BadRequest<string>, NotFound>> UnsubscribeFromAll(
        IMediator mediator,
        [FromBody] UnsubscribeRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Token))
            return TypedResults.BadRequest("Unsubscribe token is required.");

        var result = await mediator.Send(new UnsubscribeFromAllCommand(request.Token));

        if (!result)
            return TypedResults.NotFound();

        return TypedResults.Ok(new UnsubscribeResponse(true, "Successfully unsubscribed from all emails."));
    }

    private static EmailDeliveryPreferencesResponse MapToResponse(EmailDeliveryPreferences preferences) => new(
        preferences.Id,
        preferences.UserId,
        preferences.EmailNotificationsEnabled,
        preferences.DailyDigestEnabled,
        preferences.DailyDigestTime.ToString(@"hh\:mm"),
        preferences.DailyDigestFrequency.ToString(),
        preferences.DailyDigestMaxJobs,
        preferences.DailyDigestIncludeMatchesOnly,
        preferences.DocumentDeliveryEnabled,
        preferences.DocumentDeliveryMode.ToString(),
        preferences.IncludeResumeInDelivery,
        preferences.IncludeCoverLetterInDelivery,
        preferences.ApplicationStatusNotificationsEnabled,
        preferences.ApplicationStatusesToNotify,
        preferences.NotifyOnNewMatches,
        preferences.NotifyOnDocumentReady,
        preferences.NotifyOnApplicationStatusChange,
        preferences.IncludeJobsInDigest,
        preferences.UnsubscribeToken,
        preferences.CreatedAt,
        preferences.UpdatedAt);

    private static EmailDeliveryPreferencesResponse GetDefaultResponse(string userId) => new(
        Id: string.Empty,
        UserId: userId,
        EmailNotificationsEnabled: true,
        DailyDigestEnabled: false,
        DailyDigestTime: "08:00",
        DailyDigestFrequency: "Daily",
        DailyDigestMaxJobs: 10,
        DailyDigestIncludeMatchesOnly: true,
        DocumentDeliveryEnabled: true,
        DocumentDeliveryMode: "Immediate",
        IncludeResumeInDelivery: true,
        IncludeCoverLetterInDelivery: true,
        ApplicationStatusNotificationsEnabled: true,
        ApplicationStatusesToNotify: ["Applied", "Interview", "Offer", "Rejected"],
        NotifyOnNewMatches: true,
        NotifyOnDocumentReady: true,
        NotifyOnApplicationStatusChange: true,
        IncludeJobsInDigest: true,
        UnsubscribeToken: string.Empty,
        CreatedAt: DateTime.UtcNow,
        UpdatedAt: null);
}

// Contracts
public record EmailDeliveryPreferencesResponse(
    string Id,
    string UserId,
    bool EmailNotificationsEnabled,
    bool DailyDigestEnabled,
    string DailyDigestTime,
    string DailyDigestFrequency,
    int DailyDigestMaxJobs,
    bool DailyDigestIncludeMatchesOnly,
    bool DocumentDeliveryEnabled,
    string DocumentDeliveryMode,
    bool IncludeResumeInDelivery,
    bool IncludeCoverLetterInDelivery,
    bool ApplicationStatusNotificationsEnabled,
    List<string> ApplicationStatusesToNotify,
    bool NotifyOnNewMatches,
    bool NotifyOnDocumentReady,
    bool NotifyOnApplicationStatusChange,
    bool IncludeJobsInDigest,
    string UnsubscribeToken,
    DateTime CreatedAt,
    DateTime? UpdatedAt);

public record UpdateEmailDeliveryPreferencesRequest(
    bool? EmailNotificationsEnabled,
    bool? DailyDigestEnabled,
    string? DailyDigestTime,
    string? DailyDigestFrequency,
    int? DailyDigestMaxJobs,
    bool? DailyDigestIncludeMatchesOnly,
    bool? DocumentDeliveryEnabled,
    string? DocumentDeliveryMode,
    bool? IncludeResumeInDelivery,
    bool? IncludeCoverLetterInDelivery,
    bool? ApplicationStatusNotificationsEnabled,
    List<string>? ApplicationStatusesToNotify,
    bool? NotifyOnNewMatches,
    bool? NotifyOnDocumentReady,
    bool? NotifyOnApplicationStatusChange,
    bool? IncludeJobsInDigest);

public record UnsubscribeRequest(string Token);

public record UnsubscribeResponse(bool Success, string Message);