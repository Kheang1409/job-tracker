using JobTracker.JobDiscoveryService.Application.Repositories;
using JobTracker.JobDiscoveryService.Application.Services;
using JobTracker.JobDiscoveryService.Domain.Entities;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace JobTracker.JobDiscoveryService.Infrastructure.Services;

public sealed class JobSyncBackgroundService : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<JobSyncBackgroundService> _logger;
    private readonly JobSyncOptions _options;
    private readonly TimeSpan _syncInterval;
    private readonly TimeSpan _expirationInterval;

    public JobSyncBackgroundService(
        IServiceProvider serviceProvider,
        ILogger<JobSyncBackgroundService> logger,
        IOptions<JobSyncOptions> options)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
        _options = options.Value;
        _syncInterval = TimeSpan.FromMinutes(_options.SyncIntervalMinutes);
        _expirationInterval = TimeSpan.FromHours(_options.ExpirationCheckIntervalHours);
    }

    private ISyncStatusService SyncStatusService => _serviceProvider.GetRequiredService<ISyncStatusService>();

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Job sync background service started. Sync interval: {Interval} minutes", _options.SyncIntervalMinutes);

        // Initial sync on startup
        if (_options.SyncOnStartup)
        {
            await SyncJobsAsync(stoppingToken);
            await ExpireOldJobsAsync(stoppingToken);
        }

        var syncTimer = new PeriodicTimer(_syncInterval);
        var expirationTimer = new PeriodicTimer(_expirationInterval);

        var syncTask = WaitForTimer(syncTimer, async () => await SyncJobsAsync(stoppingToken), stoppingToken);
        var expirationTask = WaitForTimer(expirationTimer, async () => await ExpireOldJobsAsync(stoppingToken), stoppingToken);

        await Task.WhenAny(syncTask, expirationTask);
    }

    private async Task WaitForTimer(PeriodicTimer timer, Func<Task> action, CancellationToken ct)
    {
        try
        {
            while (await timer.WaitForNextTickAsync(ct))
            {
                try
                {
                    await action();
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error in background job");
                }
            }
        }
        catch (OperationCanceledException)
        {
            // Expected when stopping
        }
    }

    private async Task SyncJobsAsync(CancellationToken ct)
    {
        _logger.LogInformation("Starting job sync from external sources");

        using var scope = _serviceProvider.CreateScope();
        var fetcher = scope.ServiceProvider.GetRequiredService<IJobFetcherService>();
        var repository = scope.ServiceProvider.GetRequiredService<IJobPostingRepository>();

        var sources = _options.GetEnabledSources().Count > 0
            ? _options.GetEnabledSources()
            : fetcher.GetSupportedSources();

        var totalFetched = 0;
        var totalNew = 0;
        var totalUpdated = 0;

        foreach (var source in sources)
        {
            if (ct.IsCancellationRequested)
                break;

            try
            {
                var (fetched, newJobs, updated) = await SyncSourceAsync(fetcher, repository, source, ct);
                totalFetched += fetched;
                totalNew += newJobs;
                totalUpdated += updated;

                _logger.LogInformation("Synced {Source}: fetched={Fetched}, new={New}, updated={Updated}", source, fetched, newJobs, updated);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error syncing source {Source}", source);
            }

            // Small delay between sources to avoid rate limiting
            await Task.Delay(1000, ct);
        }

        _logger.LogInformation("Job sync completed. Total: fetched={TotalFetched}, new={TotalNew}, updated={TotalUpdated}", totalFetched, totalNew, totalUpdated);

        SyncStatusService.UpdateSyncStatus(totalNew + totalUpdated);
    }

    private async Task<(int fetched, int newJobs, int updated)> SyncSourceAsync(
        IJobFetcherService fetcher,
        IJobPostingRepository repository,
        string source,
        CancellationToken ct)
    {
        var filters = new JobSearchFilters
        {
            PageSize = 100,
            DatePosted = "week"
        };

        var fetchedJobs = (await fetcher.FetchJobsAsync(source, filters, ct)).ToList();
        var fetched = fetchedJobs.Count;
        var newJobs = 0;
        var updated = 0;

        foreach (var job in fetchedJobs)
        {
            if (ct.IsCancellationRequested)
                break;

            var existing = await repository.GetByExternalIdAsync(source, job.ExternalId, ct);

            if (existing == null)
            {
                job.CreatedAt = DateTime.UtcNow;
                job.UpdatedAt = DateTime.UtcNow;
                await repository.CreateAsync(job, ct);
                newJobs++;
            }
            else
            {
                // Update existing job with latest data
                existing.Title = job.Title;
                existing.Company = job.Company;
                existing.Location = job.Location;
                existing.IsRemote = job.IsRemote;
                existing.JobTypes = job.JobTypes;
                existing.ExperienceLevel = job.ExperienceLevel;
                existing.SalaryMin = job.SalaryMin;
                existing.SalaryMax = job.SalaryMax;
                existing.Description = job.Description;
                existing.Requirements = job.Requirements;
                existing.Benefits = job.Benefits;
                existing.PostedDate = job.PostedDate;
                existing.SourceUrl = job.SourceUrl;
                existing.Status = JobStatus.Active;
                existing.ExpiredAt = null;
                existing.UpdatedAt = DateTime.UtcNow;

                await repository.UpdateAsync(existing, ct);
                updated++;
            }
        }

        return (fetched, newJobs, updated);
    }

    private async Task ExpireOldJobsAsync(CancellationToken ct)
    {
        _logger.LogInformation("Checking for expired jobs (older than {Weeks} weeks)", _options.JobExpirationWeeks);

        using var scope = _serviceProvider.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<IJobPostingRepository>();

        var cutoffDate = DateTime.UtcNow.AddDays(-_options.JobExpirationWeeks * 7);
        var expiredCount = await repository.MarkExpiredAsync(cutoffDate, ct);

        _logger.LogInformation("Marked {Count} jobs as expired", expiredCount);
    }
}

public sealed class JobSyncOptions
{
    public int SyncIntervalMinutes { get; set; } = 15;
    public int ExpirationCheckIntervalHours { get; set; } = 6;
    public int JobExpirationWeeks { get; set; } = 4;
    public bool SyncOnStartup { get; set; } = true;

    // Supports both comma-separated string (from env vars) and List<string> (from config files)
    private string? _enabledSourcesString;
    public string EnabledSourcesString
    {
        get => _enabledSourcesString ?? string.Join(",", EnabledSources);
        set => _enabledSourcesString = value;
    }

    public List<string> EnabledSources { get; set; } = ["adzuna", "jooble", "rss", "html-scraper"];

    public List<string> GetEnabledSources()
    {
        if (!string.IsNullOrWhiteSpace(_enabledSourcesString))
        {
            return _enabledSourcesString.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();
        }
        return EnabledSources;
    }
}