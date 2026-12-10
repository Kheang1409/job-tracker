using JobTracker.JobDiscoveryService.Domain.Entities;

namespace JobTracker.JobDiscoveryService.Application.Services;

public interface IJobFetcherService
{
    Task<IEnumerable<JobPosting>> FetchJobsAsync(string source, JobSearchFilters? filters = null, CancellationToken ct = default);
    Task<JobPosting?> FetchJobDetailAsync(string source, string externalId, CancellationToken ct = default);
    IReadOnlyList<string> GetSupportedSources();
}