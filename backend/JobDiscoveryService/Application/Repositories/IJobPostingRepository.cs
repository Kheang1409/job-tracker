using JobTracker.JobDiscoveryService.Domain.Entities;
using MongoDB.Driver;

namespace JobTracker.JobDiscoveryService.Application.Repositories;

public interface IJobPostingRepository
{
    Task<JobPosting?> GetByIdAsync(string id, CancellationToken ct = default);
    Task<JobPosting?> GetByExternalIdAsync(string source, string externalId, CancellationToken ct = default);
    Task<PagedJobSearchResponse> SearchAsync(JobSearchFilters filters, CancellationToken ct = default);
    Task<long> CountAsync(JobSearchFilters filters, CancellationToken ct = default);
    Task<IEnumerable<JobPosting>> GetExpiredJobsAsync(DateTime cutoffDate, CancellationToken ct = default);
    Task<IEnumerable<JobPosting>> GetActiveJobsAsync(CancellationToken ct = default);
    Task CreateAsync(JobPosting job, CancellationToken ct = default);
    Task CreateManyAsync(IEnumerable<JobPosting> jobs, CancellationToken ct = default);
    Task UpdateAsync(JobPosting job, CancellationToken ct = default);
    Task UpdateManyAsync(IEnumerable<JobPosting> jobs, CancellationToken ct = default);
    Task DeleteAsync(string id, CancellationToken ct = default);
    Task<long> MarkExpiredAsync(DateTime cutoffDate, CancellationToken ct = default);
    Task<long> GetJobCountBySourceAsync(string source, CancellationToken ct = default);
    Task<CreateIndexModel<JobPosting>[]> GetIndexModelsAsync();
}