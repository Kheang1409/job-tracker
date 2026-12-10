using System;

namespace JobTracker.JobDiscoveryService.Application.Services;

public interface ISyncStatusService
{
    DateTime? LastSyncTime { get; }
    int LastSyncJobCount { get; }
    void UpdateSyncStatus(int jobCount);
}