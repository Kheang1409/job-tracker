using JobTracker.JobApplicationService.Application.Repositories;
using JobTracker.JobApplicationService.Domain.Entities;
using MongoDB.Driver;

namespace JobTracker.JobApplicationService.Infrastructure.Repositories;

public sealed class JobApplicationRepository : IJobApplicationRepository
{
    private readonly IMongoCollection<JobApplication> _applications;

    public JobApplicationRepository(IMongoDatabase database)
    {
        _applications = database.GetCollection<JobApplication>("JobApplications");
    }

    public async Task<PagedResult<JobApplication>> GetByUserIdAsync(
        string userId,
        int pageNumber,
        int pageSize,
        string? searchTerm,
        string? status,
        string? company,
        DateTime? fromDate,
        DateTime? toDate,
        CancellationToken cancellationToken)
    {
        var filter = BuildFilter(userId, searchTerm, status, company, fromDate, toDate);

        var totalCount = await _applications.CountDocumentsAsync(filter, cancellationToken: cancellationToken);

        var items = await _applications.Find(filter)
            .SortByDescending(a => a.ModifiedAt)
            .Skip((pageNumber - 1) * pageSize)
            .Limit(pageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<JobApplication>(items, (int)totalCount, pageNumber, pageSize);
    }

    public async Task<JobApplication?> GetByIdAsync(string userId, string id) =>
        await _applications.Find(application => application.UserId == userId && application.Id == id)
            .SingleOrDefaultAsync();

    public Task AddAsync(JobApplication application) =>
        _applications.InsertOneAsync(application);

    public async Task UpdateAsync(JobApplication application)
    {
        var result = await _applications.ReplaceOneAsync(
            existing => existing.UserId == application.UserId && existing.Id == application.Id,
            application);
        if (result.MatchedCount == 0)
            throw new InvalidOperationException("The job application was not found.");
    }

    public async Task<bool> DeleteAsync(string userId, string id)
    {
        var result = await _applications.DeleteOneAsync(
            application => application.UserId == userId && application.Id == id);
        return result.DeletedCount > 0;
    }

    public async Task<JobApplicationStatistics> GetStatisticsAsync(string userId, CancellationToken cancellationToken)
    {
        var filter = Builders<JobApplication>.Filter.Eq(a => a.UserId, userId);

        var totalCount = await _applications.CountDocumentsAsync(filter, cancellationToken: cancellationToken);

        var statusCounts = await _applications.Aggregate()
            .Match(filter)
            .Group(a => a.Status, g => new { Status = g.Key, Count = g.Count() })
            .ToListAsync(cancellationToken);

        var statusDict = statusCounts.ToDictionary(x => x.Status, x => x.Count);

        var monthlyPipeline = _applications.Aggregate()
            .Match(filter)
            .Group(
                a => new { Year = a.AppliedOn.Year, Month = a.AppliedOn.Month },
                g => new { Period = g.Key, Count = g.Count() }
            )
            .SortBy(x => x.Period.Year)
            .SortBy(x => x.Period.Month);

        var monthlyResults = await monthlyPipeline.ToListAsync(cancellationToken);
        var monthlyDict = monthlyResults
            .ToDictionary(x => $"{x.Period.Year}-{x.Period.Month:D2}", x => x.Count);

        var sourceResults = await _applications.Aggregate()
            .Match(filter)
            .Group(a => a.Source, g => new { Source = g.Key, Count = g.Count() })
            .ToListAsync(cancellationToken);
        var sourceDict = sourceResults.ToDictionary(x => x.Source ?? "Unknown", x => x.Count);

        var companyResults = await _applications.Aggregate()
            .Match(filter)
            .Group(a => a.Company, g => new { Company = g.Key, Count = g.Count() })
            .SortByDescending(x => x.Count)
            .Limit(10)
            .ToListAsync(cancellationToken);
        var companyDict = companyResults.ToDictionary(x => x.Company, x => x.Count);

        return new JobApplicationStatistics(
            TotalApplications: (int)totalCount,
            SavedCount: statusDict.GetValueOrDefault("Saved", 0),
            AppliedCount: statusDict.GetValueOrDefault("Applied", 0),
            InterviewCount: statusDict.GetValueOrDefault("Interview", 0),
            OfferCount: statusDict.GetValueOrDefault("Offer", 0),
            RejectedCount: statusDict.GetValueOrDefault("Rejected", 0),
            ApplicationsByMonth: monthlyDict,
            ApplicationsBySource: sourceDict,
            ApplicationsByCompany: companyDict
        );
    }

    public async Task<int> BulkUpdateStatusAsync(
        string userId,
        IEnumerable<string> ids,
        string status,
        CancellationToken cancellationToken)
    {
        var idList = ids.ToList();
        if (idList.Count == 0) return 0;

        var filter = Builders<JobApplication>.Filter.And(
            Builders<JobApplication>.Filter.Eq(a => a.UserId, userId),
            Builders<JobApplication>.Filter.In(a => a.Id, idList)
        );

        var update = Builders<JobApplication>.Update
            .Set(a => a.Status, status)
            .Set(a => a.ModifiedAt, DateTime.UtcNow);

        var result = await _applications.UpdateManyAsync(filter, update, cancellationToken: cancellationToken);
        return (int)result.ModifiedCount;
    }

    public async Task<int> BulkDeleteAsync(
        string userId,
        IEnumerable<string> ids,
        CancellationToken cancellationToken)
    {
        var idList = ids.ToList();
        if (idList.Count == 0) return 0;

        var filter = Builders<JobApplication>.Filter.And(
            Builders<JobApplication>.Filter.Eq(a => a.UserId, userId),
            Builders<JobApplication>.Filter.In(a => a.Id, idList)
        );

        var result = await _applications.DeleteManyAsync(filter, cancellationToken);
        return (int)result.DeletedCount;
    }

    public async Task<IReadOnlyList<JobApplication>> GetAllForExportAsync(FilterDefinition<JobApplication> filter, CancellationToken cancellationToken) =>
        await _applications.Find(filter)
            .SortByDescending(a => a.ModifiedAt)
            .ToListAsync(cancellationToken);

    private static FilterDefinition<JobApplication> BuildFilter(
        string userId,
        string? searchTerm,
        string? status,
        string? company,
        DateTime? fromDate,
        DateTime? toDate)
    {
        var builder = Builders<JobApplication>.Filter;
        var filters = new List<FilterDefinition<JobApplication>>
        {
            builder.Eq(a => a.UserId, userId)
        };

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var searchFilter = builder.Or(
                builder.Regex(a => a.Company, new MongoDB.Bson.BsonRegularExpression(searchTerm, "i")),
                builder.Regex(a => a.Role, new MongoDB.Bson.BsonRegularExpression(searchTerm, "i")),
                builder.Regex(a => a.Notes, new MongoDB.Bson.BsonRegularExpression(searchTerm, "i"))
            );
            filters.Add(searchFilter);
        }

        if (!string.IsNullOrWhiteSpace(status))
        {
            filters.Add(builder.Eq(a => a.Status, status));
        }

        if (!string.IsNullOrWhiteSpace(company))
        {
            filters.Add(builder.Regex(a => a.Company, new MongoDB.Bson.BsonRegularExpression(company, "i")));
        }

        if (fromDate.HasValue)
        {
            filters.Add(builder.Gte(a => a.AppliedOn, fromDate.Value));
        }

        if (toDate.HasValue)
        {
            filters.Add(builder.Lte(a => a.AppliedOn, toDate.Value));
        }

        return builder.And(filters);
    }
}