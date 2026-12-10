using JobTracker.JobDiscoveryService.Application.Services;

namespace JobTracker.JobDiscoveryService.Infrastructure.Services;

public sealed class SyncStatusService : ISyncStatusService
{
    public DateTime? LastSyncTime { get; private set; }
    public int LastSyncJobCount { get; private set; }

    public void UpdateSyncStatus(int jobCount)
    {
        LastSyncTime = DateTime.UtcNow;
        LastSyncJobCount = jobCount;
    }
}