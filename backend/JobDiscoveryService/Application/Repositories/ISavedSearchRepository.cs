using JobTracker.JobDiscoveryService.Domain.Entities;

namespace JobTracker.JobDiscoveryService.Application.Repositories;

public interface ISavedSearchRepository
{
    Task<SavedSearch?> GetByIdAsync(string id, CancellationToken ct = default);
    Task<IEnumerable<SavedSearch>> GetByUserIdAsync(string userId, CancellationToken ct = default);
    Task CreateAsync(SavedSearch search, CancellationToken ct = default);
    Task UpdateAsync(SavedSearch search, CancellationToken ct = default);
    Task DeleteAsync(string id, CancellationToken ct = default);
}

public interface IJobAlertRepository
{
    Task<IEnumerable<JobAlert>> GetByUserIdAsync(string userId, bool unreadOnly = false, CancellationToken ct = default);
    Task<JobAlert?> GetByIdAsync(string id, CancellationToken ct = default);
    Task CreateAsync(JobAlert alert, CancellationToken ct = default);
    Task MarkAsReadAsync(string id, string userId, CancellationToken ct = default);
    Task DeleteAsync(string id, string userId, CancellationToken ct = default);
}

public interface IJobApplicationRepository
{
    Task<bool> ExistsAsync(string userId, string company, string title, CancellationToken ct = default);
}