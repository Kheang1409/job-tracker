using System.Text.Json;
using HtmlAgilityPack;
using JobTracker.JobDiscoveryService.Application.Services;
using JobTracker.JobDiscoveryService.Domain.Entities;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace JobTracker.JobDiscoveryService.Infrastructure.Services;

public sealed class JobFetcherService : IJobFetcherService
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<JobFetcherService> _logger;
    private readonly JobFetcherOptions _options;
    private readonly IReadOnlyDictionary<string, IJobSourceFetcher> _fetchers;

    public JobFetcherService(
        HttpClient httpClient,
        ILogger<JobFetcherService> logger,
        IOptions<JobFetcherOptions> options,
        IEnumerable<IJobSourceFetcher> fetchers)
    {
        _httpClient = httpClient;
        _logger = logger;
        _options = options.Value;
        _fetchers = fetchers.ToDictionary(f => f.SourceName, f => f);
    }

    public IReadOnlyList<string> GetSupportedSources() => _fetchers.Keys.ToList();

    public async Task<IEnumerable<JobPosting>> FetchJobsAsync(string source, JobSearchFilters? filters = null, CancellationToken ct = default)
    {
        if (!_fetchers.TryGetValue(source, out var fetcher))
        {
            _logger.LogWarning("No fetcher found for source: {Source}", source);
            return [];
        }

        try
        {
            _logger.LogInformation("Fetching jobs from {Source}", source);
            var jobs = await fetcher.FetchJobsAsync(filters ?? new JobSearchFilters(), ct);
            _logger.LogInformation("Fetched {Count} jobs from {Source}", jobs.Count(), source);
            return jobs;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching jobs from {Source}", source);
            return [];
        }
    }

    public async Task<JobPosting?> FetchJobDetailAsync(string source, string externalId, CancellationToken ct = default)
    {
        if (!_fetchers.TryGetValue(source, out var fetcher))
        {
            _logger.LogWarning("No fetcher found for source: {Source}", source);
            return null;
        }

        try
        {
            return await fetcher.FetchJobDetailAsync(externalId, ct);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching job detail from {Source} for {ExternalId}", source, externalId);
            return null;
        }
    }
}