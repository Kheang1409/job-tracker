using System.Text.Json;
using System.Xml;
using HtmlAgilityPack;
using JobTracker.JobDiscoveryService.Application.Services;
using JobTracker.JobDiscoveryService.Domain.Entities;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace JobTracker.JobDiscoveryService.Infrastructure.Services;

public sealed class JobFetcherOptions
{
    public string BaseUrl { get; set; } = string.Empty;
    public int TimeoutSeconds { get; set; } = 30;
    public int MaxRetries { get; set; } = 3;
    public Dictionary<string, JobSourceConfig> Sources { get; set; } = [];
}

public sealed class JobSourceConfig
{
    public string BaseUrl { get; set; } = string.Empty;
    public string ApiKey { get; set; } = string.Empty;
    public string AppId { get; set; } = string.Empty;
    public int RateLimitPerMinute { get; set; } = 60;
    public bool Enabled { get; set; } = true;
}

public interface IJobSourceFetcher
{
    string SourceName { get; }
    Task<IEnumerable<JobPosting>> FetchJobsAsync(JobSearchFilters filters, CancellationToken ct);
    Task<JobPosting?> FetchJobDetailAsync(string externalId, CancellationToken ct);
}

public abstract class BaseJobSourceFetcher : IJobSourceFetcher
{
    protected readonly HttpClient HttpClient;
    protected readonly ILogger Logger;

    public abstract string SourceName { get; }

    protected BaseJobSourceFetcher(HttpClient httpClient, ILogger logger)
    {
        HttpClient = httpClient;
        Logger = logger;
    }

    public abstract Task<IEnumerable<JobPosting>> FetchJobsAsync(JobSearchFilters filters, CancellationToken ct);
    public abstract Task<JobPosting?> FetchJobDetailAsync(string externalId, CancellationToken ct);

    protected static string CleanHtml(string html)
    {
        if (string.IsNullOrWhiteSpace(html))
            return string.Empty;

        var doc = new HtmlDocument();
        doc.LoadHtml(html);
        return doc.DocumentNode.InnerText.Trim();
    }

    protected static ExperienceLevel ParseExperienceLevel(string? level)
    {
        if (string.IsNullOrWhiteSpace(level))
            return ExperienceLevel.Mid;

        return level.ToLowerInvariant() switch
        {
            var l when l.Contains("entry") || l.Contains("junior") || l.Contains("graduate") => ExperienceLevel.Entry,
            var l when l.Contains("senior") || l.Contains("sr.") || l.Contains("sr ") => ExperienceLevel.Senior,
            var l when l.Contains("lead") || l.Contains("principal") || l.Contains("staff") => ExperienceLevel.Lead,
            var l when l.Contains("executive") || l.Contains("director") || l.Contains("vp") || l.Contains("vice president") => ExperienceLevel.Executive,
            _ => ExperienceLevel.Mid
        };
    }

    protected static JobType[] ParseJobTypes(string? types)
    {
        if (string.IsNullOrWhiteSpace(types))
            return [JobType.FullTime];

        var typeStrings = types.Split(',', ';', '|').Select(t => t.Trim().ToLowerInvariant()).ToList();
        var jobTypes = new List<JobType>();

        foreach (var type in typeStrings)
        {
            if (type.Contains("full"))
                jobTypes.Add(JobType.FullTime);
            else if (type.Contains("part"))
                jobTypes.Add(JobType.PartTime);
            else if (type.Contains("contract") || type.Contains("freelance"))
                jobTypes.Add(JobType.Contract);
            else if (type.Contains("intern"))
                jobTypes.Add(JobType.Internship);
            else if (type.Contains("temp") || type.Contains("seasonal"))
                jobTypes.Add(JobType.Temporary);
        }

        return jobTypes.Distinct().Count() > 0 ? jobTypes.ToArray() : [JobType.FullTime];
    }

    protected static DateTime? GetDateCutoff(string datePosted)
    {
        return datePosted switch
        {
            "24h" => DateTime.UtcNow.AddHours(-24),
            "week" => DateTime.UtcNow.AddDays(-7),
            "month" => DateTime.UtcNow.AddDays(-30),
            _ => null
        };
    }
}

public sealed class AdzunaJobFetcher : BaseJobSourceFetcher
{
    public override string SourceName => "adzuna";

    private readonly string _apiKey;
    private readonly string _appId;
    private readonly string _baseUrl;

    public AdzunaJobFetcher(HttpClient httpClient, ILogger<AdzunaJobFetcher> logger, IOptions<JobFetcherOptions> options)
        : base(httpClient, logger)
    {
        var config = options.Value.Sources.GetValueOrDefault("adzuna");
        _apiKey = config?.ApiKey ?? string.Empty;
        _appId = config?.AppId ?? string.Empty;
        _baseUrl = config?.BaseUrl ?? "https://api.adzuna.com/v1/api/jobs";
    }

    public override async Task<IEnumerable<JobPosting>> FetchJobsAsync(JobSearchFilters filters, CancellationToken ct)
    {
        if (string.IsNullOrEmpty(_apiKey) || string.IsNullOrEmpty(_appId))
        {
            Logger.LogWarning("Adzuna API credentials not configured");
            return [];
        }

        var jobs = new List<JobPosting>();
        var page = 1;
        var maxPages = 5;

        while (page <= maxPages)
        {
            var url = BuildSearchUrl(filters, page);
            var response = await HttpClient.GetAsync(url, ct);

            if (!response.IsSuccessStatusCode)
            {
                Logger.LogWarning("Adzuna API returned {StatusCode}: {Reason}", response.StatusCode, response.ReasonPhrase);
                break;
            }

            var content = await response.Content.ReadAsStringAsync(ct);
            var result = JsonSerializer.Deserialize<AdzunaResponse>(content, JsonOptions);

            if (result?.Results == null || result.Results.Length == 0)
                break;

            foreach (var job in result.Results)
            {
                jobs.Add(MapToJobPosting(job));
            }

            if (result.Results.Length < 50)
                break;

            page++;
            await Task.Delay(100, ct); // Rate limiting
        }

        return jobs;
    }

    public override async Task<JobPosting?> FetchJobDetailAsync(string externalId, CancellationToken ct)
    {
        if (string.IsNullOrEmpty(_apiKey) || string.IsNullOrEmpty(_appId))
            return null;

        var url = $"{_baseUrl}/gb/search/1?app_id={_appId}&app_key={_apiKey}&results_per_page=1&what={externalId}";
        var response = await HttpClient.GetAsync(url, ct);

        if (!response.IsSuccessStatusCode)
            return null;

        var content = await response.Content.ReadAsStringAsync(ct);
        var result = JsonSerializer.Deserialize<AdzunaResponse>(content, JsonOptions);

        return result?.Results?.FirstOrDefault() != null ? MapToJobPosting(result.Results.First()) : null;
    }

    private string BuildSearchUrl(JobSearchFilters filters, int page)
    {
        var queryParts = new List<string>
        {
            $"app_id={_appId}",
            $"app_key={_apiKey}",
            $"results_per_page=50",
            $"page={page}"
        };

        if (!string.IsNullOrWhiteSpace(filters.Query))
            queryParts.Add($"what={Uri.EscapeDataString(filters.Query)}");

        if (!string.IsNullOrWhiteSpace(filters.Location))
            queryParts.Add($"where={Uri.EscapeDataString(filters.Location)}");

        if (filters.Remote == true)
            queryParts.Add("remote=1");

        if (filters.SalaryMin.HasValue)
            queryParts.Add($"salary_min={filters.SalaryMin.Value}");

        return $"{_baseUrl}/gb/search/1?{string.Join("&", queryParts)}";
    }

    private JobPosting MapToJobPosting(AdzunaJob job)
    {
        return new JobPosting
        {
            Title = job.Title ?? string.Empty,
            Company = job.Company?.DisplayName ?? string.Empty,
            Location = job.Location?.DisplayName ?? string.Empty,
            IsRemote = job.Location?.Area?.Any(a => a.ToLowerInvariant().Contains("remote")) == true,
            JobTypes = ParseJobTypes(job.ContractType),
            ExperienceLevel = ExperienceLevel.Mid, // Adzuna doesn't provide this directly
            SalaryMin = job.SalaryMin,
            SalaryMax = job.SalaryMax,
            SalaryCurrency = job.SalaryCurrency ?? "GBP",
            Description = CleanHtml(job.Description ?? string.Empty),
            PostedDate = DateTime.TryParse(job.Created, out var date) ? date : DateTime.UtcNow,
            Source = SourceName,
            SourceUrl = job.RedirectUrl ?? string.Empty,
            ExternalId = job.Id?.ToString() ?? Guid.NewGuid().ToString(),
            Status = JobStatus.Active,
            MatchingScore = 0
        };
    }

    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    private sealed class AdzunaResponse
    {
        public AdzunaJob[]? Results { get; set; }
        public int Count { get; set; }
    }

    private sealed class AdzunaJob
    {
        public string? Id { get; set; }
        public string? Title { get; set; }
        public AdzunaCompany? Company { get; set; }
        public AdzunaLocation? Location { get; set; }
        public string? ContractType { get; set; }
        public decimal? SalaryMin { get; set; }
        public decimal? SalaryMax { get; set; }
        public string? SalaryCurrency { get; set; }
        public string? Description { get; set; }
        public string? Created { get; set; }
        public string? RedirectUrl { get; set; }
    }

    private sealed class AdzunaCompany
    {
        public string? DisplayName { get; set; }
    }

    private sealed class AdzunaLocation
    {
        public string? DisplayName { get; set; }
        public string[]? Area { get; set; }
    }
}

public sealed class JoobleJobFetcher : BaseJobSourceFetcher
{
    public override string SourceName => "jooble";

    private readonly string _apiKey;
    private readonly string _baseUrl;

    public JoobleJobFetcher(HttpClient httpClient, ILogger<JoobleJobFetcher> logger, IOptions<JobFetcherOptions> options)
        : base(httpClient, logger)
    {
        var config = options.Value.Sources.GetValueOrDefault("jooble");
        _apiKey = config?.ApiKey ?? string.Empty;
        _baseUrl = config?.BaseUrl ?? "https://jooble.org/api";
    }

    public override async Task<IEnumerable<JobPosting>> FetchJobsAsync(JobSearchFilters filters, CancellationToken ct)
    {
        if (string.IsNullOrEmpty(_apiKey))
        {
            Logger.LogWarning("Jooble API key not configured");
            return [];
        }

        var request = new JoobleRequest
        {
            Keywords = filters.Query ?? string.Empty,
            Location = filters.Location ?? string.Empty,
            Remote = filters.Remote == true ? "true" : "false",
            Page = filters.PageNumber,
            PageSize = filters.PageSize
        };

        var url = $"{_baseUrl}/{_apiKey}";
        var content = new StringContent(JsonSerializer.Serialize(request), System.Text.Encoding.UTF8, "application/json");

        var response = await HttpClient.PostAsync(url, content, ct);

        if (!response.IsSuccessStatusCode)
        {
            Logger.LogWarning("Jooble API returned {StatusCode}", response.StatusCode);
            return [];
        }

        var responseContent = await response.Content.ReadAsStringAsync(ct);
        var result = JsonSerializer.Deserialize<JoobleResponse>(responseContent, JsonOptions);

        return result?.Jobs?.Select(MapToJobPosting) ?? [];
    }

    public override async Task<JobPosting?> FetchJobDetailAsync(string externalId, CancellationToken ct)
    {
        // Jooble doesn't support single job fetch via API
        return null;
    }

    private JobPosting MapToJobPosting(JoobleJob job)
    {
        return new JobPosting
        {
            Title = job.Title ?? string.Empty,
            Company = job.Company ?? string.Empty,
            Location = job.Location ?? string.Empty,
            IsRemote = job.Type?.ToLowerInvariant().Contains("remote") == true,
            JobTypes = ParseJobTypes(job.Type),
            ExperienceLevel = ExperienceLevel.Mid,
            SalaryMin = job.Salary?.Min,
            SalaryMax = job.Salary?.Max,
            SalaryCurrency = job.Salary?.Currency ?? "USD",
            Description = CleanHtml(job.Description ?? string.Empty),
            PostedDate = DateTime.TryParse(job.Date, out var date) ? date : DateTime.UtcNow,
            Source = SourceName,
            SourceUrl = job.Link ?? string.Empty,
            ExternalId = job.Id ?? Guid.NewGuid().ToString(),
            Status = JobStatus.Active,
            MatchingScore = 0
        };
    }

    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    private sealed class JoobleRequest
    {
        public string Keywords { get; set; } = string.Empty;
        public string Location { get; set; } = string.Empty;
        public string Remote { get; set; } = "false";
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 20;
    }

    private sealed class JoobleResponse
    {
        public JoobleJob[]? Jobs { get; set; }
    }

    private sealed class JoobleJob
    {
        public string? Id { get; set; }
        public string? Title { get; set; }
        public string? Company { get; set; }
        public string? Location { get; set; }
        public string? Type { get; set; }
        public JoobleSalary? Salary { get; set; }
        public string? Description { get; set; }
        public string? Date { get; set; }
        public string? Link { get; set; }
    }

    private sealed class JoobleSalary
    {
        public decimal? Min { get; set; }
        public decimal? Max { get; set; }
        public string? Currency { get; set; }
    }
}

public sealed class MockJobFetcher : BaseJobSourceFetcher
{
    public override string SourceName => "mock";

    public MockJobFetcher(HttpClient httpClient, ILogger<MockJobFetcher> logger)
        : base(httpClient, logger)
    {
    }

    public override Task<IEnumerable<JobPosting>> FetchJobsAsync(JobSearchFilters filters, CancellationToken ct)
    {
        Logger.LogInformation("Generating mock jobs for testing");

        var mockJobs = new[]
        {
            new JobPosting
            {
                Title = "Senior Software Engineer",
                Company = "TechCorp Inc",
                CompanyLogoUrl = "https://logo.clearbit.com/techcorp.com",
                Location = "San Francisco, CA",
                IsRemote = true,
                JobTypes = [JobType.FullTime],
                ExperienceLevel = ExperienceLevel.Senior,
                SalaryMin = 140000,
                SalaryMax = 180000,
                SalaryCurrency = "USD",
                Description = "We are looking for a Senior Software Engineer to join our team...",
                Requirements = "5+ years experience with C#, .NET, Azure",
                Benefits = "Health insurance, 401k, remote work",
                PostedDate = DateTime.UtcNow.AddDays(-2),
                Source = SourceName,
                SourceUrl = "https://example.com/jobs/1",
                ExternalId = "mock-1",
                Status = JobStatus.Active,
                MatchingScore = 85
            },
            new JobPosting
            {
                Title = "Frontend Developer",
                Company = "StartupXYZ",
                CompanyLogoUrl = "https://logo.clearbit.com/startupxyz.com",
                Location = "New York, NY",
                IsRemote = false,
                JobTypes = [JobType.FullTime, JobType.Contract],
                ExperienceLevel = ExperienceLevel.Mid,
                SalaryMin = 100000,
                SalaryMax = 130000,
                SalaryCurrency = "USD",
                Description = "Join our frontend team building amazing user experiences...",
                Requirements = "3+ years React, TypeScript, CSS",
                Benefits = "Equity, flexible hours, learning budget",
                PostedDate = DateTime.UtcNow.AddDays(-5),
                Source = SourceName,
                SourceUrl = "https://example.com/jobs/2",
                ExternalId = "mock-2",
                Status = JobStatus.Active,
                MatchingScore = 72
            },
            new JobPosting
            {
                Title = "DevOps Engineer",
                Company = "CloudScale",
                CompanyLogoUrl = "https://logo.clearbit.com/cloudscale.io",
                Location = "Austin, TX",
                IsRemote = true,
                JobTypes = [JobType.FullTime],
                ExperienceLevel = ExperienceLevel.Senior,
                SalaryMin = 130000,
                SalaryMax = 160000,
                SalaryCurrency = "USD",
                Description = "Build and maintain our cloud infrastructure...",
                Requirements = "AWS, Kubernetes, Terraform, CI/CD",
                Benefits = "Remote, conferences, certifications",
                PostedDate = DateTime.UtcNow.AddDays(-1),
                Source = SourceName,
                SourceUrl = "https://example.com/jobs/3",
                ExternalId = "mock-3",
                Status = JobStatus.Active,
                MatchingScore = 90
            },
            new JobPosting
            {
                Title = "Junior Data Analyst",
                Company = "DataDriven Co",
                Location = "Chicago, IL",
                IsRemote = false,
                JobTypes = [JobType.FullTime, JobType.Internship],
                ExperienceLevel = ExperienceLevel.Entry,
                SalaryMin = 55000,
                SalaryMax = 75000,
                SalaryCurrency = "USD",
                Description = "Entry level position for data analysis...",
                Requirements = "SQL, Python, Tableau, Statistics",
                Benefits = "Mentorship, training, health benefits",
                PostedDate = DateTime.UtcNow.AddDays(-10),
                Source = SourceName,
                SourceUrl = "https://example.com/jobs/4",
                ExternalId = "mock-4",
                Status = JobStatus.Active,
                MatchingScore = 60
            },
            new JobPosting
            {
                Title = "Full Stack Developer",
                Company = "WebAgency",
                Location = "Remote",
                IsRemote = true,
                JobTypes = [JobType.FullTime, JobType.Contract],
                ExperienceLevel = ExperienceLevel.Mid,
                SalaryMin = 90000,
                SalaryMax = 120000,
                SalaryCurrency = "USD",
                Description = "Work on diverse client projects...",
                Requirements = "Node.js, React, PostgreSQL, Docker",
                Benefits = "Fully remote, project variety",
                PostedDate = DateTime.UtcNow.AddDays(-3),
                Source = SourceName,
                SourceUrl = "https://example.com/jobs/5",
                ExternalId = "mock-5",
                Status = JobStatus.Active,
                MatchingScore = 78
            }
        };

        // Filter based on search criteria
        var filtered = mockJobs.Where(j =>
        {
            if (!string.IsNullOrWhiteSpace(filters.Query))
            {
                var query = filters.Query.ToLowerInvariant();
                if (!j.Title.ToLowerInvariant().Contains(query) &&
                    !j.Company.ToLowerInvariant().Contains(query) &&
                    !j.Description.ToLowerInvariant().Contains(query))
                    return false;
            }

            if (!string.IsNullOrWhiteSpace(filters.Location) && !j.IsRemote)
            {
                if (!j.Location.Contains(filters.Location, StringComparison.OrdinalIgnoreCase))
                    return false;
            }

            if (filters.Remote.HasValue && j.IsRemote != filters.Remote.Value)
                return false;

            if (filters.ExperienceLevels?.Length > 0 && !filters.ExperienceLevels.Contains(j.ExperienceLevel))
                return false;

            if (filters.JobTypes?.Length > 0 && !filters.JobTypes.Any(jt => j.JobTypes.Contains(jt)))
                return false;

            if (filters.SalaryMin.HasValue && j.SalaryMax.HasValue && j.SalaryMax.Value < filters.SalaryMin.Value)
                return false;

            if (filters.SalaryMax.HasValue && j.SalaryMin.HasValue && j.SalaryMin.Value > filters.SalaryMax.Value)
                return false;

            var cutoffDate = GetDateCutoff(filters.DatePosted);
            if (cutoffDate.HasValue && j.PostedDate < cutoffDate.Value)
                return false;

            return true;
        }).ToList();

        return Task.FromResult<IEnumerable<JobPosting>>(filtered);
    }

    public override Task<JobPosting?> FetchJobDetailAsync(string externalId, CancellationToken ct)
    {
        var job = FetchJobsAsync(new JobSearchFilters(), ct).Result.FirstOrDefault(j => j.ExternalId == externalId);
        return Task.FromResult(job);
    }

}

/// <summary>
/// Generic RSS feed job fetcher for job boards that provide RSS feeds (e.g., Stack Overflow Jobs, GitHub Jobs, etc.)
/// </summary>
public sealed class RssJobFetcher : BaseJobSourceFetcher
{
    public override string SourceName => "rss";

    private readonly RssJobFetcherOptions _options;

    public RssJobFetcher(HttpClient httpClient, ILogger<RssJobFetcher> logger, IOptions<RssJobFetcherOptions> options)
        : base(httpClient, logger)
    {
        _options = options.Value;
    }

    public override async Task<IEnumerable<JobPosting>> FetchJobsAsync(JobSearchFilters filters, CancellationToken ct)
    {
        if (_options.FeedUrls == null || _options.FeedUrls.Count == 0)
        {
            Logger.LogWarning("No RSS feed URLs configured for RSS job fetcher");
            return [];
        }

        var allJobs = new List<JobPosting>();

        foreach (var feedConfig in _options.FeedUrls)
        {
            if (ct.IsCancellationRequested)
                break;

            try
            {
                var jobs = await FetchFromFeedAsync(feedConfig, filters, ct);
                allJobs.AddRange(jobs);

                // Small delay between feeds
                await Task.Delay(500, ct);
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "Error fetching from RSS feed: {FeedUrl}", feedConfig.Url);
            }
        }

        // Apply filters
        return ApplyFilters(allJobs, filters);
    }

    public override async Task<JobPosting?> FetchJobDetailAsync(string externalId, CancellationToken ct)
    {
        // For RSS, we'd need to fetch all and find by external ID
        var allJobs = await FetchJobsAsync(new JobSearchFilters { PageSize = 1000 }, ct);
        return allJobs.FirstOrDefault(j => j.ExternalId == externalId);
    }

    private async Task<List<JobPosting>> FetchFromFeedAsync(RssFeedConfig feedConfig, JobSearchFilters filters, CancellationToken ct)
    {
        var jobs = new List<JobPosting>();

        try
        {
            var response = await HttpClient.GetAsync(feedConfig.Url, ct);
            if (!response.IsSuccessStatusCode)
            {
                Logger.LogWarning("RSS feed {FeedUrl} returned {StatusCode}", feedConfig.Url, response.StatusCode);
                return jobs;
            }

            var content = await response.Content.ReadAsStringAsync(ct);

            // Try parsing with XmlDocument first (strict)
            var doc = new XmlDocument();
            bool parsed = false;

            try
            {
                doc.LoadXml(content);
                parsed = true;
            }
            catch (XmlException)
            {
                // If strict parsing fails, try with HtmlAgilityPack (lenient)
                try
                {
                    var htmlDoc = new HtmlDocument();
                    htmlDoc.LoadHtml(content);
                    // Convert to XmlDocument
                    doc.LoadXml(htmlDoc.DocumentNode.OuterHtml);
                    parsed = true;
                }
                catch (Exception ex2)
                {
                    Logger.LogWarning(ex2, "Failed to parse RSS feed {FeedUrl} with lenient parser", feedConfig.Url);
                }
            }

            if (!parsed)
                return jobs;

            var items = doc.SelectNodes("//item");
            if (items == null)
            {
                // Try Atom feed format
                items = doc.SelectNodes("//entry");
            }
            if (items == null)
                return jobs;

            foreach (XmlNode item in items)
            {
                if (ct.IsCancellationRequested)
                    break;

                try
                {
                    var job = ParseRssItem(item, feedConfig);
                    if (job != null)
                        jobs.Add(job);
                }
                catch (Exception ex)
                {
                    Logger.LogDebug(ex, "Failed to parse RSS item");
                }
            }
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Error parsing RSS feed: {FeedUrl}", feedConfig.Url);
        }

        return jobs;
    }

    private JobPosting? ParseRssItem(XmlNode item, RssFeedConfig feedConfig)
    {
        // Handle both RSS 2.0 (item) and Atom (entry) formats
        var title = item.SelectSingleNode("title")?.InnerText ?? string.Empty;

        // Link handling: RSS has <link>text</link>, Atom has <link href="url" />
        var linkNode = item.SelectSingleNode("link");
        var link = linkNode?.Attributes?["href"]?.Value ?? linkNode?.InnerText ?? string.Empty;

        // Description: RSS has <description>, Atom has <summary> or <content>
        var description = item.SelectSingleNode("description")?.InnerText
                       ?? item.SelectSingleNode("summary")?.InnerText
                       ?? item.SelectSingleNode("content")?.InnerText
                       ?? string.Empty;

        // Date: RSS has <pubDate>, Atom has <published> or <updated>
        var pubDate = item.SelectSingleNode("pubDate")?.InnerText
                     ?? item.SelectSingleNode("published")?.InnerText
                     ?? item.SelectSingleNode("updated")?.InnerText
                     ?? string.Empty;

        // GUID: RSS has <guid>, Atom has <id>
        var guid = item.SelectSingleNode("guid")?.InnerText
                  ?? item.SelectSingleNode("id")?.InnerText
                  ?? link;

        if (string.IsNullOrWhiteSpace(title) || string.IsNullOrWhiteSpace(link))
            return null;

        // Try to extract company from title or description
        var company = ExtractCompany(title, description, feedConfig);
        var location = ExtractLocation(description, feedConfig);
        var isRemote = IsRemote(title, description);

        return new JobPosting
        {
            Title = CleanHtml(title),
            Company = company,
            Location = location,
            IsRemote = isRemote,
            JobTypes = ParseJobTypes(GetJobTypeFromDescription(description)),
            ExperienceLevel = ParseExperienceLevel(GetExperienceFromDescription(description)),
            Description = CleanHtml(description),
            PostedDate = ParseDate(pubDate),
            Source = $"{SourceName}:{feedConfig.Name}",
            SourceUrl = link,
            ExternalId = ComputeExternalId(guid, feedConfig.Name),
            Status = JobStatus.Active,
            MatchingScore = 0
        };
    }

    private string ExtractCompany(string title, string description, RssFeedConfig feedConfig)
    {
        // Try custom company extraction pattern first
        if (!string.IsNullOrWhiteSpace(feedConfig.CompanyPattern))
        {
            var match = System.Text.RegularExpressions.Regex.Match(title + " " + description, feedConfig.CompanyPattern);
            if (match.Success && match.Groups.Count > 1)
                return CleanHtml(match.Groups[1].Value);
        }

        // Common patterns: "Company Name - Job Title" or "Job Title at Company Name"
        var atMatch = System.Text.RegularExpressions.Regex.Match(title, @"\s+(?:at|@)\s+(.+?)(?:\s*[-|]\s*|$)");
        if (atMatch.Success)
            return CleanHtml(atMatch.Groups[1].Value);

        var dashMatch = System.Text.RegularExpressions.Regex.Match(title, @"^(.+?)\s*[-|]\s*");
        if (dashMatch.Success)
            return CleanHtml(dashMatch.Groups[1].Value);

        return feedConfig.DefaultCompany ?? "Unknown";
    }

    private string ExtractLocation(string description, RssFeedConfig feedConfig)
    {
        if (!string.IsNullOrWhiteSpace(feedConfig.LocationPattern))
        {
            var match = System.Text.RegularExpressions.Regex.Match(description, feedConfig.LocationPattern);
            if (match.Success && match.Groups.Count > 1)
                return CleanHtml(match.Groups[1].Value);
        }

        // Common location patterns
        var locationPatterns = new[]
        {
            @"(?:Location|Based in|Office in)\s*[:\-]\s*([^<\n]+)",
            @"\b([A-Z][a-z]+,\s*[A-Z]{2})\b",  // City, ST
            @"\b(Remote|Worldwide|Anywhere)\b"
        };

        foreach (var pattern in locationPatterns)
        {
            var match = System.Text.RegularExpressions.Regex.Match(description, pattern, System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            if (match.Success)
                return CleanHtml(match.Groups.Count > 1 ? match.Groups[1].Value : match.Value);
        }

        return feedConfig.DefaultLocation ?? "Remote";
    }

    private bool IsRemote(string title, string description)
    {
        var text = (title + " " + description).ToLowerInvariant();
        return text.Contains("remote") || text.Contains("work from home") || text.Contains("wfh") ||
               text.Contains("distributed") || text.Contains("anywhere");
    }

    private string GetJobTypeFromDescription(string description)
    {
        var text = description.ToLowerInvariant();
        if (text.Contains("contract") || text.Contains("freelance")) return "contract";
        if (text.Contains("part.time") || text.Contains("part-time")) return "part-time";
        if (text.Contains("intern")) return "internship";
        if (text.Contains("temporary") || text.Contains("temp")) return "temporary";
        return "full-time";
    }

    private string GetExperienceFromDescription(string description)
    {
        var text = description.ToLowerInvariant();
        if (text.Contains("senior") || text.Contains("sr.") || text.Contains("lead") || text.Contains("principal")) return "senior";
        if (text.Contains("junior") || text.Contains("entry") || text.Contains("graduate")) return "entry";
        return "mid";
    }

    private DateTime ParseDate(string dateString)
    {
        if (DateTime.TryParse(dateString, out var date))
            return date;

        // Try RFC 822 format
        if (DateTime.TryParseExact(dateString, "ddd, dd MMM yyyy HH:mm:ss 'GMT'",
            System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.AssumeUniversal, out date))
            return date;

        return DateTime.UtcNow;
    }

    private string ComputeExternalId(string guid, string feedName)
    {
        var combined = $"{feedName}:{guid}";
        using var sha = System.Security.Cryptography.SHA256.Create();
        var hash = sha.ComputeHash(System.Text.Encoding.UTF8.GetBytes(combined));
        return Convert.ToHexString(hash)[..16];
    }

    private static string SanitizeXml(string xml)
    {
        if (string.IsNullOrWhiteSpace(xml))
            return xml;

        // Fix common XML issues
        // 1. Fix unquoted attributes (e.g., src=value -> src="value")
        xml = System.Text.RegularExpressions.Regex.Replace(xml, @"(\w+)=([^\s""'/>]+)", "$1=\"$2\"");

        // 2. Remove invalid control characters (but keep newline, tab, carriage return)
        xml = System.Text.RegularExpressions.Regex.Replace(xml, @"[\x00-\x08\x0B\x0C\x0E-\x1F\x7F]", "");

        // 3. Fix common HTML entities that aren't valid in XML
        xml = xml.Replace("&nbsp;", " ")
                 .Replace("&ldquo;", "\"")
                 .Replace("&rdquo;", "\"")
                 .Replace("&lsquo;", "'")
                 .Replace("&rsquo;", "'")
                 .Replace("&mdash;", "—")
                 .Replace("&ndash;", "–")
                 .Replace("&hellip;", "…")
                 .Replace("&copy;", "©")
                 .Replace("&reg;", "®")
                 .Replace("&trade;", "™");

        // 4. Fix malformed XML declaration
        xml = System.Text.RegularExpressions.Regex.Replace(xml, @"<\?xml[^>]*\?>", "");

        // 5. Remove DOCTYPE declarations
        xml = System.Text.RegularExpressions.Regex.Replace(xml, @"<!DOCTYPE[^>]*>", "", System.Text.RegularExpressions.RegexOptions.IgnoreCase);

        // 6. Fix unquoted attribute values with special characters
        xml = System.Text.RegularExpressions.Regex.Replace(xml, @"(\w+)=([^""'\s>]+)", m => {
            var value = m.Groups[2].Value;
            if (value.Contains("\"") || value.Contains("'") || value.Contains(" ") || value.Contains("="))
                return m.Groups[1].Value + "=\"" + value.Replace("\"", "&quot;") + "\"";
            return m.Value;
        });

        // 7. Try to extract valid RSS/Atom feed from malformed XML
        xml = xml.Trim();
        var rssMatch = System.Text.RegularExpressions.Regex.Match(xml, @"<rss[^>]*>.*</rss>", System.Text.RegularExpressions.RegexOptions.Singleline);
        if (rssMatch.Success)
            return rssMatch.Value;

        var feedMatch = System.Text.RegularExpressions.Regex.Match(xml, @"<feed[^>]*>.*</feed>", System.Text.RegularExpressions.RegexOptions.Singleline);
        if (feedMatch.Success)
            return feedMatch.Value;

        return xml;
    }

    private IEnumerable<JobPosting> ApplyFilters(List<JobPosting> jobs, JobSearchFilters filters)
    {
        var query = jobs.AsQueryable();

        if (!string.IsNullOrWhiteSpace(filters.Query))
        {
            var q = filters.Query.ToLowerInvariant();
            query = query.Where(j => j.Title.ToLowerInvariant().Contains(q) ||
                                     j.Company.ToLowerInvariant().Contains(q) ||
                                     j.Description.ToLowerInvariant().Contains(q));
        }

        if (!string.IsNullOrWhiteSpace(filters.Location))
        {
            query = query.Where(j => j.IsRemote || j.Location.Contains(filters.Location, StringComparison.OrdinalIgnoreCase));
        }

        if (filters.Remote.HasValue)
        {
            query = query.Where(j => j.IsRemote == filters.Remote.Value);
        }

        if (filters.ExperienceLevels?.Length > 0)
        {
            query = query.Where(j => filters.ExperienceLevels.Contains(j.ExperienceLevel));
        }

        if (filters.JobTypes?.Length > 0)
        {
            query = query.Where(j => filters.JobTypes.Any(jt => j.JobTypes.Contains(jt)));
        }

        var cutoffDate = GetDateCutoff(filters.DatePosted);
        if (cutoffDate.HasValue)
        {
            query = query.Where(j => j.PostedDate >= cutoffDate.Value);
        }

        return query
            .OrderByDescending(j => j.PostedDate)
            .Skip((filters.PageNumber - 1) * filters.PageSize)
            .Take(filters.PageSize)
            .ToList();
    }
}

/// <summary>
/// Generic HTML scraping job fetcher for job boards without APIs
/// </summary>
public sealed class HtmlScraperJobFetcher : BaseJobSourceFetcher
{
    public override string SourceName => "html-scraper";

    private readonly HtmlScraperOptions _options;

    public HtmlScraperJobFetcher(HttpClient httpClient, ILogger<HtmlScraperJobFetcher> logger, IOptions<HtmlScraperOptions> options)
        : base(httpClient, logger)
    {
        _options = options.Value;
    }

    public override async Task<IEnumerable<JobPosting>> FetchJobsAsync(JobSearchFilters filters, CancellationToken ct)
    {
        if (_options.Sources == null || _options.Sources.Count == 0)
        {
            Logger.LogWarning("No HTML scraper sources configured");
            return [];
        }

        var allJobs = new List<JobPosting>();

        foreach (var sourceConfig in _options.Sources.Where(s => s.Enabled))
        {
            if (ct.IsCancellationRequested)
                break;

            try
            {
                var jobs = await ScrapeSourceAsync(sourceConfig, filters, ct);
                allJobs.AddRange(jobs);

                // Respect rate limits
                await Task.Delay(sourceConfig.DelayMs, ct);
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "Error scraping source: {SourceName}", sourceConfig.Name);
            }
        }

        return ApplyFilters(allJobs, filters);
    }

    public override async Task<JobPosting?> FetchJobDetailAsync(string externalId, CancellationToken ct)
    {
        var allJobs = await FetchJobsAsync(new JobSearchFilters { PageSize = 1000 }, ct);
        return allJobs.FirstOrDefault(j => j.ExternalId == externalId);
    }

    private async Task<List<JobPosting>> ScrapeSourceAsync(HtmlScraperSourceConfig source, JobSearchFilters filters, CancellationToken ct)
    {
        var jobs = new List<JobPosting>();
        var searchUrl = BuildSearchUrl(source, filters);

        var response = await HttpClient.GetAsync(searchUrl, ct);
        if (!response.IsSuccessStatusCode)
        {
            Logger.LogWarning("Scraper {SourceName} returned {StatusCode}", source.Name, response.StatusCode);
            return jobs;
        }

        var html = await response.Content.ReadAsStringAsync(ct);
        var doc = new HtmlDocument();
        doc.LoadHtml(html);

        var jobNodes = doc.DocumentNode.SelectNodes(source.JobListingXPath);
        if (jobNodes == null)
        {
            Logger.LogWarning("No job nodes found for {SourceName} using XPath: {XPath}", source.Name, source.JobListingXPath);
            return jobs;
        }

        foreach (var node in jobNodes.Take(source.MaxJobsPerPage))
        {
            if (ct.IsCancellationRequested)
                break;

            try
            {
                var job = ParseJobNode(node, source);
                if (job != null)
                    jobs.Add(job);
            }
            catch (Exception ex)
            {
                Logger.LogDebug(ex, "Failed to parse job node from {SourceName}", source.Name);
            }
        }

        return jobs;
    }

    private string BuildSearchUrl(HtmlScraperSourceConfig source, JobSearchFilters filters)
    {
        var url = source.SearchUrlTemplate;

        url = url.Replace("{query}", Uri.EscapeDataString(filters.Query ?? string.Empty));
        url = url.Replace("{location}", Uri.EscapeDataString(filters.Location ?? string.Empty));
        url = url.Replace("{page}", filters.PageNumber.ToString());
        url = url.Replace("{pageSize}", filters.PageSize.ToString());

        if (filters.Remote == true)
        {
            url = url.Replace("{remote}", "true");
        }
        else
        {
            url = url.Replace("{remote}", "false");
        }

        return url;
    }

    private JobPosting? ParseJobNode(HtmlNode node, HtmlScraperSourceConfig source)
    {
        var titleNode = node.SelectSingleNode(source.TitleXPath);
        var companyNode = node.SelectSingleNode(source.CompanyXPath);
        var locationNode = node.SelectSingleNode(source.LocationXPath);
        var linkNode = node.SelectSingleNode(source.LinkXPath);
        var descriptionNode = node.SelectSingleNode(source.DescriptionXPath);
        var dateNode = node.SelectSingleNode(source.DateXPath);
        var salaryNode = node.SelectSingleNode(source.SalaryXPath);
        var jobTypeNode = node.SelectSingleNode(source.JobTypeXPath);

        var title = CleanHtml(titleNode?.InnerText ?? string.Empty);
        var company = CleanHtml(companyNode?.InnerText ?? source.DefaultCompany ?? "Unknown");
        var location = CleanHtml(locationNode?.InnerText ?? source.DefaultLocation ?? "Remote");
        var link = linkNode?.GetAttributeValue("href", string.Empty) ?? string.Empty;
        var description = CleanHtml(descriptionNode?.InnerText ?? string.Empty);
        var dateText = dateNode?.InnerText ?? string.Empty;
        var salaryText = salaryNode?.InnerText ?? string.Empty;
        var jobTypeText = jobTypeNode?.InnerText ?? string.Empty;

        if (string.IsNullOrWhiteSpace(title) || string.IsNullOrWhiteSpace(link))
            return null;

        // Make link absolute
        if (!link.StartsWith("http", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(source.BaseUrl))
        {
            link = new Uri(new Uri(source.BaseUrl), link).ToString();
        }

        var isRemote = IsRemote(title, description, location);
        var postedDate = ParseDate(dateText);
        var (salaryMin, salaryMax, salaryCurrency) = ParseSalary(salaryText);

        return new JobPosting
        {
            Title = title,
            Company = company,
            Location = location,
            IsRemote = isRemote,
            JobTypes = ParseJobTypes(jobTypeText),
            ExperienceLevel = ParseExperienceLevel(title + " " + description),
            SalaryMin = salaryMin,
            SalaryMax = salaryMax,
            SalaryCurrency = salaryCurrency,
            Description = description,
            PostedDate = postedDate,
            Source = $"{SourceName}:{source.Name}",
            SourceUrl = link,
            ExternalId = ComputeExternalId(link, source.Name),
            Status = JobStatus.Active,
            MatchingScore = 0
        };
    }

    private bool IsRemote(string title, string description, string location)
    {
        var text = (title + " " + description + " " + location).ToLowerInvariant();
        return text.Contains("remote") || text.Contains("work from home") || text.Contains("wfh") ||
               text.Contains("distributed") || text.Contains("anywhere") || location.ToLowerInvariant() == "remote";
    }

    private (decimal?, decimal?, string) ParseSalary(string salaryText)
    {
        if (string.IsNullOrWhiteSpace(salaryText))
            return (null, null, "USD");

        // Try to extract salary range
        var matches = System.Text.RegularExpressions.Regex.Matches(salaryText, @"[\$€£]?\s*(\d+(?:,\d{3})*(?:\.\d+)?)\s*[kK]?");
        var numbers = matches.Select(m => decimal.Parse(m.Groups[1].Value.Replace(",", ""))).ToList();

        if (numbers.Count >= 2)
        {
            var min = numbers[0];
            var max = numbers[1];
            // Handle K notation
            if (salaryText.ToLowerInvariant().Contains("k"))
            {
                min *= 1000;
                max *= 1000;
            }
            return (min, max, DetectCurrency(salaryText));
        }
        else if (numbers.Count == 1)
        {
            var val = numbers[0];
            if (salaryText.ToLowerInvariant().Contains("k"))
                val *= 1000;
            return (val, val * 1.2m, DetectCurrency(salaryText));
        }

        return (null, null, "USD");
    }

    private string DetectCurrency(string text)
    {
        if (text.Contains("€")) return "EUR";
        if (text.Contains("£")) return "GBP";
        if (text.Contains("₹")) return "INR";
        if (text.Contains("¥")) return "JPY";
        if (text.Contains("C$") || text.Contains("CA$")) return "CAD";
        if (text.Contains("A$") || text.Contains("AU$")) return "AUD";
        return "USD";
    }

    private DateTime ParseDate(string dateText)
    {
        if (string.IsNullOrWhiteSpace(dateText))
            return DateTime.UtcNow;

        // Try various date formats
        var formats = new[]
        {
            "yyyy-MM-dd",
            "MM/dd/yyyy",
            "dd/MM/yyyy",
            "MMM dd, yyyy",
            "dd MMM yyyy",
            "yyyy-MM-ddTHH:mm:ss",
            "ddd, dd MMM yyyy HH:mm:ss 'GMT'"
        };

        DateTime parsedDate;
        foreach (var format in formats)
        {
            if (DateTime.TryParseExact(dateText.Trim(), format,
                System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.None, out parsedDate))
                return parsedDate;
        }

        if (DateTime.TryParse(dateText, out parsedDate))
            return parsedDate;

        // Try relative dates like "2 days ago", "1 week ago"
        var relativeMatch = System.Text.RegularExpressions.Regex.Match(dateText, @"(\d+)\s*(day|week|month|hour)s?\s*ago", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        if (relativeMatch.Success)
        {
            var value = int.Parse(relativeMatch.Groups[1].Value);
            var unit = relativeMatch.Groups[2].Value.ToLowerInvariant();
            return unit switch
            {
                "hour" => DateTime.UtcNow.AddHours(-value),
                "day" => DateTime.UtcNow.AddDays(-value),
                "week" => DateTime.UtcNow.AddDays(-value * 7),
                "month" => DateTime.UtcNow.AddMonths(-value),
                _ => DateTime.UtcNow
            };
        }

        return DateTime.UtcNow;
    }

    private string ComputeExternalId(string url, string sourceName)
    {
        var combined = $"{sourceName}:{url}";
        using var sha = System.Security.Cryptography.SHA256.Create();
        var hash = sha.ComputeHash(System.Text.Encoding.UTF8.GetBytes(combined));
        return Convert.ToHexString(hash)[..16];
    }

    private IEnumerable<JobPosting> ApplyFilters(List<JobPosting> jobs, JobSearchFilters filters)
    {
        var query = jobs.AsQueryable();

        if (!string.IsNullOrWhiteSpace(filters.Query))
        {
            var q = filters.Query.ToLowerInvariant();
            query = query.Where(j => j.Title.ToLowerInvariant().Contains(q) ||
                                     j.Company.ToLowerInvariant().Contains(q) ||
                                     j.Description.ToLowerInvariant().Contains(q));
        }

        if (!string.IsNullOrWhiteSpace(filters.Location))
        {
            query = query.Where(j => j.IsRemote || j.Location.Contains(filters.Location, StringComparison.OrdinalIgnoreCase));
        }

        if (filters.Remote.HasValue)
        {
            query = query.Where(j => j.IsRemote == filters.Remote.Value);
        }

        if (filters.ExperienceLevels?.Length > 0)
        {
            query = query.Where(j => filters.ExperienceLevels.Contains(j.ExperienceLevel));
        }

        if (filters.JobTypes?.Length > 0)
        {
            query = query.Where(j => filters.JobTypes.Any(jt => j.JobTypes.Contains(jt)));
        }

        var cutoffDate = GetDateCutoff(filters.DatePosted);
        if (cutoffDate.HasValue)
        {
            query = query.Where(j => j.PostedDate >= cutoffDate.Value);
        }

        return query
            .OrderByDescending(j => j.PostedDate)
            .Skip((filters.PageNumber - 1) * filters.PageSize)
            .Take(filters.PageSize)
            .ToList();
    }
}

// Configuration classes for new fetchers
public sealed class RssJobFetcherOptions
{
    public List<RssFeedConfig> FeedUrls { get; set; } = [];
}

public sealed class RssFeedConfig
{
    public string Name { get; set; } = string.Empty;
    public string Url { get; set; } = string.Empty;
    public string? CompanyPattern { get; set; }
    public string? LocationPattern { get; set; }
    public string? DefaultCompany { get; set; }
    public string? DefaultLocation { get; set; }
}

public sealed class HtmlScraperOptions
{
    public List<HtmlScraperSourceConfig> Sources { get; set; } = [];
}

public sealed class HtmlScraperSourceConfig
{
    public string Name { get; set; } = string.Empty;
    public string BaseUrl { get; set; } = string.Empty;
    public string SearchUrlTemplate { get; set; } = string.Empty;
    public string JobListingXPath { get; set; } = string.Empty;
    public string TitleXPath { get; set; } = string.Empty;
    public string CompanyXPath { get; set; } = string.Empty;
    public string LocationXPath { get; set; } = string.Empty;
    public string LinkXPath { get; set; } = string.Empty;
    public string DescriptionXPath { get; set; } = string.Empty;
    public string DateXPath { get; set; } = string.Empty;
    public string SalaryXPath { get; set; } = string.Empty;
    public string JobTypeXPath { get; set; } = string.Empty;
    public string? DefaultCompany { get; set; }
    public string? DefaultLocation { get; set; }
    public int MaxJobsPerPage { get; set; } = 50;
    public int DelayMs { get; set; } = 2000;
    public bool Enabled { get; set; } = true;
}