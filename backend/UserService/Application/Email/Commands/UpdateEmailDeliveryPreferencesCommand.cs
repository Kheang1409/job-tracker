using JobTracker.UserService.Application.Repositories;
using JobTracker.UserService.Domain.Entities;
using MediatR;

namespace JobTracker.UserService.Application.Email.Commands;

public record UpdateEmailDeliveryPreferencesCommand(
    string UserId,
    bool? EmailNotificationsEnabled = null,
    bool? DailyDigestEnabled = null,
    TimeSpan? DailyDigestTime = null,
    DigestFrequency? DailyDigestFrequency = null,
    int? DailyDigestMaxJobs = null,
    bool? DailyDigestIncludeMatchesOnly = null,
    bool? DocumentDeliveryEnabled = null,
    DocumentDeliveryMode? DocumentDeliveryMode = null,
    bool? IncludeResumeInDelivery = null,
    bool? IncludeCoverLetterInDelivery = null,
    bool? ApplicationStatusNotificationsEnabled = null,
    List<string>? ApplicationStatusesToNotify = null,
    bool? NotifyOnNewMatches = null,
    bool? NotifyOnDocumentReady = null,
    bool? NotifyOnApplicationStatusChange = null,
    bool? IncludeJobsInDigest = null) : IRequest<EmailDeliveryPreferences>;

public record RegenerateUnsubscribeTokenCommand(string UserId) : IRequest<EmailDeliveryPreferences>;

public record UnsubscribeFromAllCommand(string Token) : IRequest<bool>;

internal sealed class UpdateEmailDeliveryPreferencesCommandHandler(IEmailDeliveryPreferencesRepository repository)
    : IRequestHandler<UpdateEmailDeliveryPreferencesCommand, EmailDeliveryPreferences>
{
    public async Task<EmailDeliveryPreferences> Handle(UpdateEmailDeliveryPreferencesCommand request, CancellationToken cancellationToken)
    {
        var preferences = await repository.GetByUserIdAsync(request.UserId, cancellationToken);

        if (preferences == null)
        {
            preferences = new EmailDeliveryPreferences(request.UserId);
            await repository.AddAsync(preferences, cancellationToken);
        }

        preferences.UpdateSettings(
            request.EmailNotificationsEnabled,
            request.DailyDigestEnabled,
            request.DailyDigestTime,
            request.DailyDigestFrequency,
            request.DailyDigestMaxJobs,
            request.DailyDigestIncludeMatchesOnly,
            request.DocumentDeliveryEnabled,
            request.DocumentDeliveryMode,
            request.IncludeResumeInDelivery,
            request.IncludeCoverLetterInDelivery,
            request.ApplicationStatusNotificationsEnabled,
            request.ApplicationStatusesToNotify,
            request.NotifyOnNewMatches,
            request.NotifyOnDocumentReady,
            request.NotifyOnApplicationStatusChange,
            request.IncludeJobsInDigest);

        await repository.UpdateAsync(preferences, cancellationToken);
        return preferences;
    }
}

internal sealed class RegenerateUnsubscribeTokenCommandHandler(IEmailDeliveryPreferencesRepository repository)
    : IRequestHandler<RegenerateUnsubscribeTokenCommand, EmailDeliveryPreferences>
{
    public async Task<EmailDeliveryPreferences> Handle(RegenerateUnsubscribeTokenCommand request, CancellationToken cancellationToken)
    {
        var preferences = await repository.GetByUserIdAsync(request.UserId, cancellationToken);

        if (preferences == null)
        {
            preferences = new EmailDeliveryPreferences(request.UserId);
            await repository.AddAsync(preferences, cancellationToken);
        }

        preferences.RegenerateUnsubscribeToken();
        await repository.UpdateAsync(preferences, cancellationToken);
        return preferences;
    }
}

internal sealed class UnsubscribeFromAllCommandHandler(IEmailDeliveryPreferencesRepository repository)
    : IRequestHandler<UnsubscribeFromAllCommand, bool>
{
    public async Task<bool> Handle(UnsubscribeFromAllCommand request, CancellationToken cancellationToken)
    {
        var preferences = await repository.GetByUnsubscribeTokenAsync(request.Token, cancellationToken);

        if (preferences == null)
            return false;

        preferences.UpdateSettings(emailNotificationsEnabled: false);
        await repository.UpdateAsync(preferences, cancellationToken);
        return true;
    }
}