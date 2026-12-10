using JobTracker.JobDiscoveryService.Application.Repositories;
using JobTracker.JobDiscoveryService.Application.Services;
using JobTracker.JobDiscoveryService.Domain.Entities;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace JobTracker.JobDiscoveryService.Infrastructure.Services;

public sealed class JobSyncService : IJobSyncService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<JobSyncService> _logger;
    private readonly JobSyncOptions _options;

    public JobSyncService(
        IServiceProvider serviceProvider,
        ILogger<JobSyncService> logger,
        IOptions<JobSyncOptions> options)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
        _options = options.Value;
    }

    public async Task SyncAllSourcesAsync(CancellationToken ct = default)
    {
        using var scope = _serviceProvider.CreateScope();
        var fetcher = scope.ServiceProvider.GetRequiredService<IJobFetcherService>();
        var repository = scope.ServiceProvider.GetRequiredService<IJobPostingRepository>();

        var sources = _options.EnabledSources.Count > 0
            ? _options.EnabledSources
            : fetcher.GetSupportedSources();

        _logger.LogInformation("Starting manual sync for sources: {Sources}", string.Join(", ", sources));

        foreach (var source in sources)
        {
            if (ct.IsCancellationRequested)
                break;

            await SyncSourceAsync(fetcher, repository, source, ct);
            await Task.Delay(1000, ct);
        }
    }

    public async Task<SyncResult> SyncSourceAsync(string source, CancellationToken ct = default)
    {
        using var scope = _serviceProvider.CreateScope();
        var fetcher = scope.ServiceProvider.GetRequiredService<IJobFetcherService>();
        var repository = scope.ServiceProvider.GetRequiredService<IJobPostingRepository>();

        return await SyncSourceAsync(fetcher, repository, source, ct);
    }

    public async Task<long> ExpireOldJobsAsync(CancellationToken ct = default)
    {
        using var scope = _serviceProvider.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<IJobPostingRepository>();

        var cutoffDate = DateTime.UtcNow.AddDays(-_options.JobExpirationWeeks * 7);
        var expiredCount = await repository.MarkExpiredAsync(cutoffDate, ct);

        _logger.LogInformation("Manual expiration check: marked {Count} jobs as expired", expiredCount);
        return expiredCount;
    }

    private async Task<SyncResult> SyncSourceAsync(
        IJobFetcherService fetcher,
        IJobPostingRepository repository,
        string source,
        CancellationToken ct)
    {
        var stopwatch = System.Diagnostics.Stopwatch.StartNew();
        var result = new SyncResult { Source = source };

        try
        {
            var filters = new JobSearchFilters
            {
                PageSize = 100,
                DatePosted = "week"
            };

            var fetchedJobs = (await fetcher.FetchJobsAsync(source, filters, ct)).ToList();
            result.Fetched = fetchedJobs.Count;

            foreach (var job in fetchedJobs)
            {
                if (ct.IsCancellationRequested)
                    break;

                try
                {
                    var existing = await repository.GetByExternalIdAsync(source, job.ExternalId, ct);

                    if (existing == null)
                    {
                        job.CreatedAt = DateTime.UtcNow;
                        job.UpdatedAt = DateTime.UtcNow;
                        await repository.CreateAsync(job, ct);
                        result.NewJobs++;
                    }
                    else
                    {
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
                        result.Updated++;
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error processing job {ExternalId} from {Source}", job.ExternalId, source);
                    result.Errors++;
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error syncing source {Source}", source);
            result.ErrorMessage = ex.Message;
            result.Errors++;
        }
        finally
        {
            stopwatch.Stop();
            result.Duration = stopwatch.Elapsed;
        }

        _logger.LogInformation("Sync completed for {Source}: {Result}", source, System.Text.Json.JsonSerializer.Serialize(result));
        return result;
    }
}