using JobTracker.JobDiscoveryService.Application.Repositories;
using JobTracker.JobDiscoveryService.Domain.Entities;
using MongoDB.Bson;
using MongoDB.Driver;

namespace JobTracker.JobDiscoveryService.Infrastructure.Repositories;

public sealed class JobPostingRepository : IJobPostingRepository
{
    private readonly IMongoCollection<JobPosting> _jobs;
    private readonly IMongoCollection<SavedSearch> _savedSearches;
    private readonly IMongoCollection<JobAlert> _alerts;

    public JobPostingRepository(IMongoDatabase database)
    {
        _jobs = database.GetCollection<JobPosting>("job_postings");
        _savedSearches = database.GetCollection<SavedSearch>("saved_searches");
        _alerts = database.GetCollection<JobAlert>("job_alerts");
    }

    public async Task<JobPosting?> GetByIdAsync(string id, CancellationToken ct = default)
    {
        if (!ObjectId.TryParse(id, out var objectId))
            return null;

        return await _jobs.Find(j => j.Id == id).FirstOrDefaultAsync(ct);
    }

    public async Task<JobPosting?> GetByExternalIdAsync(string source, string externalId, CancellationToken ct = default)
    {
        return await _jobs.Find(j => j.Source == source && j.ExternalId == externalId).FirstOrDefaultAsync(ct);
    }

    public async Task<PagedJobSearchResponse> SearchAsync(JobSearchFilters filters, CancellationToken ct = default)
    {
        var filterBuilder = Builders<JobPosting>.Filter;
        var filter = filterBuilder.Eq(j => j.Status, JobStatus.Active);

        if (!string.IsNullOrWhiteSpace(filters.Query))
        {
            var textFilter = filterBuilder.Text(filters.Query);
            filter &= textFilter;
        }

        if (!string.IsNullOrWhiteSpace(filters.Location))
        {
            var locationFilter = filterBuilder.Regex(j => j.Location, new BsonRegularExpression(filters.Location, "i"));
            filter &= locationFilter;
        }

        if (filters.Remote.HasValue)
        {
            filter &= filterBuilder.Eq(j => j.IsRemote, filters.Remote.Value);
        }

        if (filters.ExperienceLevels?.Length > 0)
        {
            filter &= filterBuilder.In(j => j.ExperienceLevel, filters.ExperienceLevels);
        }

        if (filters.JobTypes?.Length > 0)
        {
            filter &= filterBuilder.AnyIn(j => j.JobTypes, filters.JobTypes);
        }

        if (filters.SalaryMin.HasValue)
        {
            filter &= filterBuilder.Gte(j => j.SalaryMax, filters.SalaryMin.Value);
        }

        if (filters.SalaryMax.HasValue)
        {
            filter &= filterBuilder.Lte(j => j.SalaryMin, filters.SalaryMax.Value);
        }

        // Source filter
        if (!string.IsNullOrWhiteSpace(filters.Source))
        {
            filter &= filterBuilder.Eq(j => j.Source, filters.Source);
        }

        // Date posted filter
        var cutoffDate = GetDateCutoff(filters.DatePosted);
        if (cutoffDate.HasValue)
        {
            filter &= filterBuilder.Gte(j => j.PostedDate, cutoffDate.Value);
        }

        // Sort
        var sort = BuildSort(filters.SortBy);

        var totalCount = await _jobs.CountDocumentsAsync(filter, cancellationToken: ct);
        var totalPages = (int)Math.Ceiling((double)totalCount / filters.PageSize);

        var items = await _jobs.Find(filter)
            .Sort(sort)
            .Skip((filters.PageNumber - 1) * filters.PageSize)
            .Limit(filters.PageSize)
            .ToListAsync(ct);

        return new PagedJobSearchResponse
        {
            Items = items.ToArray(),
            TotalCount = totalCount,
            PageNumber = filters.PageNumber,
            PageSize = filters.PageSize,
            TotalPages = totalPages,
            HasNextPage = filters.PageNumber < totalPages,
            HasPreviousPage = filters.PageNumber > 1
        };
    }

    public async Task<long> CountAsync(JobSearchFilters filters, CancellationToken ct = default)
    {
        var filterBuilder = Builders<JobPosting>.Filter;
        var filter = filterBuilder.Eq(j => j.Status, JobStatus.Active);

        if (!string.IsNullOrWhiteSpace(filters.Query))
        {
            filter &= filterBuilder.Text(filters.Query);
        }

        if (!string.IsNullOrWhiteSpace(filters.Location))
        {
            filter &= filterBuilder.Regex(j => j.Location, new BsonRegularExpression(filters.Location, "i"));
        }

        if (filters.Remote.HasValue)
        {
            filter &= filterBuilder.Eq(j => j.IsRemote, filters.Remote.Value);
        }

        if (filters.ExperienceLevels?.Length > 0)
        {
            filter &= filterBuilder.In(j => j.ExperienceLevel, filters.ExperienceLevels);
        }

        if (filters.JobTypes?.Length > 0)
        {
            filter &= filterBuilder.AnyIn(j => j.JobTypes, filters.JobTypes);
        }

        // Source filter
        if (!string.IsNullOrWhiteSpace(filters.Source))
        {
            filter &= filterBuilder.Eq(j => j.Source, filters.Source);
        }

        var cutoffDate = GetDateCutoff(filters.DatePosted);
        if (cutoffDate.HasValue)
        {
            filter &= filterBuilder.Gte(j => j.PostedDate, cutoffDate.Value);
        }

        return await _jobs.CountDocumentsAsync(filter, cancellationToken: ct);
    }

    public async Task<IEnumerable<JobPosting>> GetExpiredJobsAsync(DateTime cutoffDate, CancellationToken ct = default)
    {
        var filter = Builders<JobPosting>.Filter.And(
            Builders<JobPosting>.Filter.Eq(j => j.Status, JobStatus.Active),
            Builders<JobPosting>.Filter.Lt(j => j.PostedDate, cutoffDate)
        );

        return await _jobs.Find(filter).ToListAsync(ct);
    }

    public async Task<IEnumerable<JobPosting>> GetActiveJobsAsync(CancellationToken ct = default)
    {
        var filter = Builders<JobPosting>.Filter.Eq(j => j.Status, JobStatus.Active);
        return await _jobs.Find(filter).ToListAsync(ct);
    }

    public async Task CreateAsync(JobPosting job, CancellationToken ct = default)
    {
        await _jobs.InsertOneAsync(job, cancellationToken: ct);
    }

    public async Task CreateManyAsync(IEnumerable<JobPosting> jobs, CancellationToken ct = default)
    {
        var jobsList = jobs.ToList();
        if (jobsList.Count > 0)
        {
            await _jobs.InsertManyAsync(jobsList, cancellationToken: ct);
        }
    }

    public async Task UpdateAsync(JobPosting job, CancellationToken ct = default)
    {
        job.UpdatedAt = DateTime.UtcNow;
        await _jobs.ReplaceOneAsync(j => j.Id == job.Id, job, cancellationToken: ct);
    }

    public async Task UpdateManyAsync(IEnumerable<JobPosting> jobs, CancellationToken ct = default)
    {
        var writes = jobs.Select(job =>
        {
            job.UpdatedAt = DateTime.UtcNow;
            return new ReplaceOneModel<JobPosting>(Builders<JobPosting>.Filter.Eq(j => j.Id, job.Id), job)
            {
                IsUpsert = true
            };
        }).ToList();

        if (writes.Count > 0)
        {
            await _jobs.BulkWriteAsync(writes, cancellationToken: ct);
        }
    }

    public async Task DeleteAsync(string id, CancellationToken ct = default)
    {
        await _jobs.DeleteOneAsync(j => j.Id == id, ct);
    }

    public async Task<long> MarkExpiredAsync(DateTime cutoffDate, CancellationToken ct = default)
    {
        var filter = Builders<JobPosting>.Filter.And(
            Builders<JobPosting>.Filter.Eq(j => j.Status, JobStatus.Active),
            Builders<JobPosting>.Filter.Lt(j => j.PostedDate, cutoffDate)
        );

        var update = Builders<JobPosting>.Update
            .Set(j => j.Status, JobStatus.Expired)
            .Set(j => j.ExpiredAt, DateTime.UtcNow)
            .Set(j => j.UpdatedAt, DateTime.UtcNow);

        var result = await _jobs.UpdateManyAsync(filter, update, cancellationToken: ct);
        return result.ModifiedCount;
    }

    public async Task<long> GetJobCountBySourceAsync(string source, CancellationToken ct = default)
    {
        var filter = Builders<JobPosting>.Filter.And(
            Builders<JobPosting>.Filter.Eq(j => j.Source, source),
            Builders<JobPosting>.Filter.Eq(j => j.Status, JobStatus.Active)
        );

        return await _jobs.CountDocumentsAsync(filter, cancellationToken: ct);
    }

    public Task<CreateIndexModel<JobPosting>[]> GetIndexModelsAsync()
    {
        var models = new List<CreateIndexModel<JobPosting>>
        {
            new(Builders<JobPosting>.IndexKeys.Text(j => j.Title).Text(j => j.Company).Text(j => j.Description).Text(j => j.Location)),
            new(Builders<JobPosting>.IndexKeys.Ascending(j => j.Status)),
            new(Builders<JobPosting>.IndexKeys.Ascending(j => j.Source).Ascending(j => j.ExternalId)),
            new(Builders<JobPosting>.IndexKeys.Descending(j => j.PostedDate)),
            new(Builders<JobPosting>.IndexKeys.Ascending(j => j.IsRemote)),
            new(Builders<JobPosting>.IndexKeys.Ascending(j => j.ExperienceLevel)),
            new(Builders<JobPosting>.IndexKeys.Ascending(j => j.JobTypes)),
            new(Builders<JobPosting>.IndexKeys.Descending(j => j.MatchingScore)),
            new(Builders<JobPosting>.IndexKeys.Ascending(j => j.CreatedAt))
        };

        return Task.FromResult(models.ToArray());
    }

    private static DateTime? GetDateCutoff(string datePosted)
    {
        return datePosted switch
        {
            "24h" => DateTime.UtcNow.AddHours(-24),
            "week" => DateTime.UtcNow.AddDays(-7),
            "month" => DateTime.UtcNow.AddDays(-30),
            _ => null
        };
    }

    private static SortDefinition<JobPosting> BuildSort(string sortBy)
    {
        return sortBy switch
        {
            "date" => Builders<JobPosting>.Sort.Descending(j => j.PostedDate),
            "salary" => Builders<JobPosting>.Sort.Descending(j => j.SalaryMax),
            _ => Builders<JobPosting>.Sort.Descending(j => j.MatchingScore).Descending(j => j.PostedDate)
        };
    }
}