using JobTracker.UserService.Application.Donations.Commands;
using JobTracker.UserService.Application.Donations.Queries;
using JobTracker.UserService.Domain.Entities;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace JobTracker.UserService.API.Endpoints;

public static class DonationEndpoints
{
    public static IEndpointRouteBuilder MapDonationEndpoints(this IEndpointRouteBuilder endpoints)
    {
        // Authenticated endpoints
        var donations = endpoints.MapGroup("/api/donations").RequireAuthorization();

        donations.MapPost("", CreateDonation)
            .Produces<DonationResponse>(StatusCodes.Status201Created)
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status401Unauthorized);

        donations.MapGet("", GetUserDonations)
            .Produces<PagedDonationResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status401Unauthorized);

        donations.MapGet("/{id}", GetDonation)
            .Produces<DonationResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status401Unauthorized);

        // Public webhook endpoints (no auth required)
        var webhooks = endpoints.MapGroup("/api/donations/webhooks");

        webhooks.MapPost("/stripe", HandleStripeWebhook)
            .Produces<WebhookResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status400BadRequest);

        webhooks.MapPost("/buymeacoffee", HandleBuyMeACoffeeWebhook)
            .Produces<WebhookResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status400BadRequest);

        webhooks.MapPost("/kofi", HandleKoFiWebhook)
            .Produces<WebhookResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status400BadRequest);

        return endpoints;
    }

    private static async Task<Results<Created<DonationResponse>, BadRequest<string>, UnauthorizedHttpResult>> CreateDonation(
        HttpContext context,
        IMediator mediator,
        [FromBody] CreateDonationRequest request)
    {
        var userId = context.GetUserId();

        if (request.Amount <= 0)
            return TypedResults.BadRequest("Amount must be greater than zero.");

        if (string.IsNullOrWhiteSpace(request.Email))
            return TypedResults.BadRequest("Email is required.");

        if (string.IsNullOrWhiteSpace(request.Provider))
            return TypedResults.BadRequest("Provider is required.");

        if (string.IsNullOrWhiteSpace(request.ProviderSessionId))
            return TypedResults.BadRequest("ProviderSessionId is required.");

        var validProviders = new[] { "stripe", "buymeacoffee", "kofi" };
        if (!validProviders.Contains(request.Provider.ToLowerInvariant()))
            return TypedResults.BadRequest("Invalid provider. Supported: stripe, buymeacoffee, kofi");

        var command = new CreateDonationCommand(
            userId,
            request.Email,
            request.Name,
            request.Amount,
            request.Currency,
            Enum.TryParse<DonationType>(request.Type, true, out var type) ? type : DonationType.OneTime,
            request.Provider.ToLowerInvariant(),
            request.ProviderSessionId,
            request.IsAnonymous,
            request.Message);

        var donation = await mediator.Send(command);

        var response = MapToResponse(donation);
        return TypedResults.Created($"/api/donations/{donation.Id}", response);
    }

    private static async Task<Results<Ok<PagedDonationResponse>, UnauthorizedHttpResult>> GetUserDonations(
        HttpContext context,
        IMediator mediator,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        var userId = context.GetUserId();

        if (page < 1) page = 1;
        if (pageSize < 1 || pageSize > 50) pageSize = 20;

        var result = await mediator.Send(new GetUserDonationsQuery(userId, page, pageSize));

        var response = new PagedDonationResponse(
            result.Items.Select(MapToResponse).ToList(),
            result.TotalCount,
            result.PageNumber,
            result.PageSize,
            result.TotalPages,
            result.HasNextPage,
            result.HasPreviousPage);

        return TypedResults.Ok(response);
    }

    private static async Task<Results<Ok<DonationResponse>, NotFound, UnauthorizedHttpResult>> GetDonation(
        string id,
        HttpContext context,
        IMediator mediator)
    {
        var userId = context.GetUserId();
        var donation = await mediator.Send(new GetDonationQuery(id));

        if (donation == null || (donation.UserId != null && donation.UserId != userId))
            return TypedResults.NotFound();

        var response = MapToResponse(donation);
        return TypedResults.Ok(response);
    }

    private static async Task<Results<Ok<WebhookResponse>, BadRequest<string>>> HandleStripeWebhook(
        HttpContext context,
        IMediator mediator,
        [FromHeader(Name = "Stripe-Signature")] string? signature,
        [FromBody] string payload)
    {
        if (string.IsNullOrWhiteSpace(signature))
            return TypedResults.BadRequest("Missing Stripe signature");

        // TODO: Verify Stripe signature using Stripe.net library
        // For now, process the webhook
        var command = new ProcessDonationWebhookCommand("stripe", "checkout.session.completed", payload, signature);
        var result = await mediator.Send(command);

        return TypedResults.Ok(new WebhookResponse(result.Success, result.DonationId, result.Error));
    }

    private static async Task<Results<Ok<WebhookResponse>, BadRequest<string>>> HandleBuyMeACoffeeWebhook(
        HttpContext context,
        IMediator mediator,
        [FromHeader(Name = "X-Buy-Me-A-Coffee-Signature")] string? signature,
        [FromBody] string payload)
    {
        if (string.IsNullOrWhiteSpace(signature))
            return TypedResults.BadRequest("Missing Buy Me A Coffee signature");

        // TODO: Verify Buy Me A Coffee signature
        var command = new ProcessDonationWebhookCommand("buymeacoffee", "donation.created", payload, signature);
        var result = await mediator.Send(command);

        return TypedResults.Ok(new WebhookResponse(result.Success, result.DonationId, result.Error));
    }

    private static async Task<Results<Ok<WebhookResponse>, BadRequest<string>>> HandleKoFiWebhook(
        HttpContext context,
        IMediator mediator,
        [FromHeader(Name = "X-KoFi-Signature")] string? signature,
        [FromBody] string payload)
    {
        if (string.IsNullOrWhiteSpace(signature))
            return TypedResults.BadRequest("Missing Ko-fi signature");

        // TODO: Verify Ko-fi signature
        var command = new ProcessDonationWebhookCommand("kofi", "donation.created", payload, signature);
        var result = await mediator.Send(command);

        return TypedResults.Ok(new WebhookResponse(result.Success, result.DonationId, result.Error));
    }

    private static DonationResponse MapToResponse(Donation donation) => new(
        donation.Id,
        donation.UserId,
        donation.Email,
        donation.Name,
        donation.Amount,
        donation.Currency,
        donation.Type.ToString(),
        donation.Status.ToString(),
        donation.Provider,
        donation.ProviderTransactionId,
        donation.ProviderSessionId,
        donation.IsAnonymous,
        donation.Message,
        donation.CreatedAt,
        donation.CompletedAt,
        donation.FailedAt,
        donation.FailureReason);

    private static PagedDonationResponse MapToResponse(PagedDonationResult result) => new(
        result.Items.Select(MapToResponse).ToList(),
        result.TotalCount,
        result.PageNumber,
        result.PageSize,
        result.TotalPages,
        result.HasNextPage,
        result.HasPreviousPage);
}

// Contracts
public record DonationResponse(
    string Id,
    string? UserId,
    string Email,
    string Name,
    decimal Amount,
    string Currency,
    string Type,
    string Status,
    string Provider,
    string ProviderTransactionId,
    string ProviderSessionId,
    bool IsAnonymous,
    string? Message,
    DateTime CreatedAt,
    DateTime? CompletedAt,
    DateTime? FailedAt,
    string? FailureReason);

public record CreateDonationRequest(
    string Email,
    string Name,
    decimal Amount,
    string Currency = "USD",
    string Type = "OneTime",
    string Provider = "stripe",
    string ProviderSessionId = "",
    bool IsAnonymous = false,
    string? Message = null);

public record PagedDonationResponse(
    List<DonationResponse> Items,
    int TotalCount,
    int PageNumber,
    int PageSize,
    int TotalPages,
    bool HasNextPage,
    bool HasPreviousPage);

public record WebhookResponse(bool Success, string? DonationId, string? Error);