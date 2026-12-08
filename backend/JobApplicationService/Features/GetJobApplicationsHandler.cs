using JobTracker.JobApplicationService.Application.Repositories;
using JobTracker.JobApplicationService.Domain.Entities;
using MediatR;

namespace JobTracker.JobApplicationService.Application.JobApplications;

public sealed class GetJobApplicationsHandler(IJobApplicationRepository repository)
    : IRequestHandler<GetJobApplicationsQuery, PagedResult<JobApplication>>
{
    public Task<PagedResult<JobApplication>> Handle(GetJobApplicationsQuery request, CancellationToken cancellationToken) =>
        repository.GetByUserIdAsync(
            request.UserId,
            request.PageNumber,
            request.PageSize,
            request.SearchTerm,
            request.Status,
            request.Company,
            request.FromDate,
            request.ToDate,
            cancellationToken);
}