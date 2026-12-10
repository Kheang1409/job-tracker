namespace JobTracker.JobDiscoveryService.Application.Services;

public interface IJobSyncService
{
    Task SyncAllSourcesAsync(CancellationToken ct = default);
    Task<long> ExpireOldJobsAsync(CancellationToken ct = default);
    Task<SyncResult> SyncSourceAsync(string source, CancellationToken ct = default);
}

public sealed class SyncResult
{
    public string Source { get; set; } = string.Empty;
    public int Fetched { get; set; }
    public int NewJobs { get; set; }
    public int Updated { get; set; }
    public int Errors { get; set; }
    public TimeSpan Duration { get; set; }
    public string? ErrorMessage { get; set; }
}