using JobTracker.UserService.Application.Repositories;
using JobTracker.UserService.Application.Services;
using JobTracker.UserService.Domain.Entities;
using MediatR;

namespace JobTracker.UserService.Application.Resumes.Queries;

public record GetMasterProfileQuery(string UserId) : IRequest<MasterProfile?>;

public record GetExtractionStatusQuery(string MasterProfileId) : IRequest<ProfileExtractionStatus>;

public class GetMasterProfileQueryHandler : IRequestHandler<GetMasterProfileQuery, MasterProfile?>
{
    private readonly IMasterProfileRepository _masterProfileRepository;

    public GetMasterProfileQueryHandler(IMasterProfileRepository masterProfileRepository)
    {
        _masterProfileRepository = masterProfileRepository;
    }

    public async Task<MasterProfile?> Handle(GetMasterProfileQuery request, CancellationToken cancellationToken)
    {
        return await _masterProfileRepository.GetByUserIdAsync(request.UserId, cancellationToken);
    }
}

public class GetExtractionStatusQueryHandler : IRequestHandler<GetExtractionStatusQuery, ProfileExtractionStatus>
{
    private readonly IAIResumeExtractionService _extractionService;

    public GetExtractionStatusQueryHandler(IAIResumeExtractionService extractionService)
    {
        _extractionService = extractionService;
    }

    public async Task<ProfileExtractionStatus> Handle(GetExtractionStatusQuery request, CancellationToken cancellationToken)
    {
        return await _extractionService.GetExtractionStatusAsync(request.MasterProfileId);
    }
}