using JobTracker.UserService.Application.Repositories;
using JobTracker.UserService.Domain.Entities;
using MediatR;

namespace JobTracker.UserService.Application.Donations.Commands;

public record CreateDonationCommand(
    string? UserId,
    string Email,
    string Name,
    decimal Amount,
    string Currency,
    DonationType Type,
    string Provider,
    string ProviderSessionId,
    bool IsAnonymous = false,
    string? Message = null) : IRequest<Donation>;

public record CompleteDonationCommand(
    string ProviderSessionId,
    string ProviderTransactionId,
    string? Metadata = null) : IRequest<Donation?>;

public record FailDonationCommand(
    string ProviderSessionId,
    string Reason) : IRequest<Donation?>;

public record ProcessDonationWebhookCommand(
    string Provider,
    string EventType,
    string Payload,
    string Signature) : IRequest<WebhookProcessingResult>;

public record WebhookProcessingResult(bool Success, string? DonationId, string? Error);

internal sealed class CreateDonationCommandHandler(IDonationRepository repository)
    : IRequestHandler<CreateDonationCommand, Donation>
{
    public async Task<Donation> Handle(CreateDonationCommand request, CancellationToken cancellationToken)
    {
        var donation = new Donation(
            request.UserId,
            request.Email,
            request.Name,
            request.Amount,
            request.Currency,
            request.Type,
            request.Provider,
            request.ProviderSessionId,
            request.IsAnonymous,
            request.Message);

        await repository.AddAsync(donation, cancellationToken);
        return donation;
    }
}

internal sealed class CompleteDonationCommandHandler(IDonationRepository repository)
    : IRequestHandler<CompleteDonationCommand, Donation?>
{
    public async Task<Donation?> Handle(CompleteDonationCommand request, CancellationToken cancellationToken)
    {
        var donation = await repository.GetByProviderSessionIdAsync(request.ProviderSessionId, cancellationToken);

        if (donation == null)
            return null;

        // Idempotency check - if already completed, return existing
        if (donation.Status == DonationStatus.Completed)
            return donation;

        donation.MarkCompleted(request.ProviderTransactionId, request.Metadata);
        await repository.UpdateAsync(donation, cancellationToken);
        return donation;
    }
}

internal sealed class FailDonationCommandHandler(IDonationRepository repository)
    : IRequestHandler<FailDonationCommand, Donation?>
{
    public async Task<Donation?> Handle(FailDonationCommand request, CancellationToken cancellationToken)
    {
        var donation = await repository.GetByProviderSessionIdAsync(request.ProviderSessionId, cancellationToken);

        if (donation == null)
            return null;

        donation.MarkFailed(request.Reason);
        await repository.UpdateAsync(donation, cancellationToken);
        return donation;
    }
}

// Webhook processing would be provider-specific - this is a base handler
internal sealed class ProcessDonationWebhookCommandHandler
    : IRequestHandler<ProcessDonationWebhookCommand, WebhookProcessingResult>
{
    public async Task<WebhookProcessingResult> Handle(ProcessDonationWebhookCommand request, CancellationToken cancellationToken)
    {
        // Base implementation - provider-specific handlers should be implemented separately
        // This provides a framework for extension
        await Task.CompletedTask; // Satisfy async pattern
        return new WebhookProcessingResult(false, null, "Provider-specific webhook handler not implemented");
    }
}