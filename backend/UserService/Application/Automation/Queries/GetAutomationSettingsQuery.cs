using JobTracker.UserService.Application.Repositories;
using JobTracker.UserService.Domain.Entities;
using MediatR;

namespace JobTracker.UserService.Application.Automation.Queries;

public record GetAutomationSettingsQuery(string UserId) : IRequest<UserAutomationSettings?>;

internal sealed class GetAutomationSettingsQueryHandler(IUserAutomationSettingsRepository repository)
    : IRequestHandler<GetAutomationSettingsQuery, UserAutomationSettings?>
{
    public async Task<UserAutomationSettings?> Handle(GetAutomationSettingsQuery request, CancellationToken cancellationToken)
    {
        return await repository.GetByUserIdAsync(request.UserId, cancellationToken);
    }
}