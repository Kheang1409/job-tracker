using JobTracker.UserService.Application.Repositories;
using MediatR;

namespace JobTracker.UserService.Application.Resumes.Commands;

public record DeleteMasterProfileCommand(string UserId) : IRequest;

public class DeleteMasterProfileCommandHandler : IRequestHandler<DeleteMasterProfileCommand>
{
    private readonly IMasterProfileRepository _masterProfileRepository;

    public DeleteMasterProfileCommandHandler(IMasterProfileRepository masterProfileRepository)
    {
        _masterProfileRepository = masterProfileRepository;
    }

    public async Task Handle(DeleteMasterProfileCommand request, CancellationToken cancellationToken)
    {
        var masterProfile = await _masterProfileRepository.GetByUserIdAsync(request.UserId, cancellationToken);

        if (masterProfile == null)
            throw new InvalidOperationException("Master profile not found.");

        await _masterProfileRepository.DeleteAsync(masterProfile.Id, cancellationToken);
    }
}