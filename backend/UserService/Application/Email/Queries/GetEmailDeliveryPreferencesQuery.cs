using JobTracker.UserService.Application.Repositories;
using JobTracker.UserService.Domain.Entities;
using MediatR;

namespace JobTracker.UserService.Application.Email.Queries;

public record GetEmailDeliveryPreferencesQuery(string UserId) : IRequest<EmailDeliveryPreferences?>;

internal sealed class GetEmailDeliveryPreferencesQueryHandler(IEmailDeliveryPreferencesRepository repository)
    : IRequestHandler<GetEmailDeliveryPreferencesQuery, EmailDeliveryPreferences?>
{
    public async Task<EmailDeliveryPreferences?> Handle(GetEmailDeliveryPreferencesQuery request, CancellationToken cancellationToken)
    {
        return await repository.GetByUserIdAsync(request.UserId, cancellationToken);
    }
}

public record GetEmailDeliveryPreferencesByTokenQuery(string Token) : IRequest<EmailDeliveryPreferences?>;

internal sealed class GetEmailDeliveryPreferencesByTokenQueryHandler(IEmailDeliveryPreferencesRepository repository)
    : IRequestHandler<GetEmailDeliveryPreferencesByTokenQuery, EmailDeliveryPreferences?>
{
    public async Task<EmailDeliveryPreferences?> Handle(GetEmailDeliveryPreferencesByTokenQuery request, CancellationToken cancellationToken)
    {
        return await repository.GetByUnsubscribeTokenAsync(request.Token, cancellationToken);
    }
}