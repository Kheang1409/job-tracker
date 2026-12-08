using MediatR;
using JobTracker.JobApplicationService.Contracts.JobApplications;

namespace JobTracker.JobApplicationService.Application.JobApplications;

public sealed record ExportJobApplicationsCommand(
    string UserId,
    string? SearchTerm,
    string? Status,
    string? Company,
    DateTime? FromDate,
    DateTime? ToDate,
    ExportFormat Format)
    : IRequest<ExportJobApplicationsResponse>;