using JobTracker.UserService.Application.Repositories;
using MediatR;

namespace JobTracker.UserService.Application.Resumes.Commands;

public record RejectProfileCommand(
    string UserId,
    string MasterProfileId,
    string Reason) : IRequest;

public class RejectProfileCommandHandler : IRequestHandler<RejectProfileCommand>
{
    private readonly IMasterProfileRepository _masterProfileRepository;

    public RejectProfileCommandHandler(IMasterProfileRepository masterProfileRepository)
    {
        _masterProfileRepository = masterProfileRepository;
    }

    public async Task Handle(RejectProfileCommand request, CancellationToken cancellationToken)
    {
        var masterProfile = await _masterProfileRepository.GetByIdAsync(request.MasterProfileId, cancellationToken);

        if (masterProfile == null)
            throw new InvalidOperationException("Master profile not found.");

        if (masterProfile.UserId != request.UserId)
            throw new UnauthorizedAccessException("Not authorized to reject this profile.");

        masterProfile.Reject(request.Reason);
        await _masterProfileRepository.UpdateAsync(masterProfile, cancellationToken);
    }
}