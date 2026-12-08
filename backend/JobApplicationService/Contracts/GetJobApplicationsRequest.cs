namespace JobTracker.JobApplicationService.Contracts.JobApplications;

public sealed record GetJobApplicationsRequest(
    int PageNumber = 1,
    int PageSize = 20,
    string? SearchTerm = null,
    string? Status = null,
    string? Company = null,
    DateTime? FromDate = null,
    DateTime? ToDate = null);

public sealed record PagedResponse<T>(
    IReadOnlyList<T> Items,
    int TotalCount,
    int PageNumber,
    int PageSize,
    int TotalPages,
    bool HasNextPage,
    bool HasPreviousPage);

public sealed record JobApplicationStatisticsResponse(
    int TotalApplications,
    int SavedCount,
    int AppliedCount,
    int InterviewCount,
    int OfferCount,
    int RejectedCount,
    Dictionary<string, int> ApplicationsByMonth,
    Dictionary<string, int> ApplicationsBySource,
    Dictionary<string, int> TopCompanies);

public sealed record BulkUpdateStatusRequest(
    IEnumerable<string> Ids,
    string Status);

public sealed record BulkOperationResponse(
    int AffectedCount);