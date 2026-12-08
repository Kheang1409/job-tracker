using JobTracker.JobApplicationService.Domain.Entities;
using MongoDB.Driver;

namespace JobTracker.JobApplicationService.Application.Repositories;

public interface IJobApplicationRepository
{
    Task<PagedResult<JobApplication>> GetByUserIdAsync(
        string userId,
        int pageNumber,
        int pageSize,
        string? searchTerm,
        string? status,
        string? company,
        DateTime? fromDate,
        DateTime? toDate,
        CancellationToken cancellationToken);

    Task<JobApplication?> GetByIdAsync(string userId, string id);
    Task AddAsync(JobApplication application);
    Task UpdateAsync(JobApplication application);
    Task<bool> DeleteAsync(string userId, string id);

    // Statistics
    Task<JobApplicationStatistics> GetStatisticsAsync(string userId, CancellationToken cancellationToken);

    // Bulk operations
    Task<int> BulkUpdateStatusAsync(string userId, IEnumerable<string> ids, string status, CancellationToken cancellationToken);
    Task<int> BulkDeleteAsync(string userId, IEnumerable<string> ids, CancellationToken cancellationToken);

    // Export
    Task<IReadOnlyList<JobApplication>> GetAllForExportAsync(FilterDefinition<JobApplication> filter, CancellationToken cancellationToken);
}

public sealed record PagedResult<T>(
    IReadOnlyList<T> Items,
    int TotalCount,
    int PageNumber,
    int PageSize)
{
    public int TotalPages => PageSize > 0 ? (int)Math.Ceiling(TotalCount / (double)PageSize) : 0;
    public bool HasNextPage => PageNumber < TotalPages;
    public bool HasPreviousPage => PageNumber > 1;
}

public sealed record JobApplicationStatistics(
    int TotalApplications,
    int SavedCount,
    int AppliedCount,
    int InterviewCount,
    int OfferCount,
    int RejectedCount,
    Dictionary<string, int> ApplicationsByMonth,
    Dictionary<string, int> ApplicationsBySource,
    Dictionary<string, int> ApplicationsByCompany);