using JobTracker.JobApplicationService.Application.Repositories;
using JobTracker.JobApplicationService.Domain.Entities;
using MediatR;

namespace JobTracker.JobApplicationService.Application.JobApplications;

public sealed record GetJobApplicationsQuery(
    string UserId,
    int PageNumber = 1,
    int PageSize = 20,
    string? SearchTerm = null,
    string? Status = null,
    string? Company = null,
    DateTime? FromDate = null,
    DateTime? ToDate = null)
    : IRequest<PagedResult<JobApplication>>;