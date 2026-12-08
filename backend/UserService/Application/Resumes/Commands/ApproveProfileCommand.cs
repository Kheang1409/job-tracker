using JobTracker.UserService.Application.Repositories;
using JobTracker.UserService.Domain.Entities;
using MediatR;

namespace JobTracker.UserService.Application.Resumes.Commands;

public record ApproveProfileCommand(
    string UserId,
    ApprovedProfileData ApprovedData) : IRequest<MasterProfile>;

public class ApproveProfileCommandHandler : IRequestHandler<ApproveProfileCommand, MasterProfile>
{
    private readonly IMasterProfileRepository _masterProfileRepository;

    public ApproveProfileCommandHandler(IMasterProfileRepository masterProfileRepository)
    {
        _masterProfileRepository = masterProfileRepository;
    }

    public async Task<MasterProfile> Handle(ApproveProfileCommand request, CancellationToken cancellationToken)
    {
        var masterProfile = await _masterProfileRepository.GetByUserIdAsync(request.UserId, cancellationToken);

        if (masterProfile == null)
            throw new InvalidOperationException("Master profile not found.");

        if (masterProfile.Status != MasterProfileStatus.PendingReview || masterProfile.ExtractedData == null)
            throw new InvalidOperationException("Profile must be in PendingReview status with extracted data to approve.");

        masterProfile.Approve(request.ApprovedData);
        await _masterProfileRepository.UpdateAsync(masterProfile, cancellationToken);

        return masterProfile;
    }
}