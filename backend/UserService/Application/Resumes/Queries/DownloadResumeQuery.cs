using JobTracker.UserService.Application.Repositories;
using MediatR;

namespace JobTracker.UserService.Application.Resumes.Queries;

public record DownloadResumeQuery(
    string UserId,
    string MasterProfileId) : IRequest<(byte[] Content, string FileName, string ContentType)?>;

public class DownloadResumeQueryHandler : IRequestHandler<DownloadResumeQuery, (byte[] Content, string FileName, string ContentType)?>
{
    private readonly IMasterProfileRepository _masterProfileRepository;

    public DownloadResumeQueryHandler(IMasterProfileRepository masterProfileRepository)
    {
        _masterProfileRepository = masterProfileRepository;
    }

    public async Task<(byte[] Content, string FileName, string ContentType)?> Handle(DownloadResumeQuery request, CancellationToken cancellationToken)
    {
        var masterProfile = await _masterProfileRepository.GetByIdAsync(request.MasterProfileId, cancellationToken);

        if (masterProfile == null)
            throw new InvalidOperationException("Master profile not found.");

        if (masterProfile.UserId != request.UserId)
            throw new UnauthorizedAccessException("Not authorized to download this resume.");

        if (masterProfile.OriginalResumeContent == null)
            throw new InvalidOperationException("Original resume content not available.");

        return (masterProfile.OriginalResumeContent, masterProfile.OriginalResumeFileName, masterProfile.OriginalResumeContentType);
    }
}