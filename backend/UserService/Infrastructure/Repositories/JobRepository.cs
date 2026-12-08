using JobTracker.SharedKernel.Exceptions;
using JobTracker.UserService.Application.Repositories;
using JobTracker.UserService.Domain.Entities;
using MongoDB.Bson;
using MongoDB.Driver;
using System.Text.RegularExpressions;

namespace JobTracker.UserService.Infrastructure.Repositories;

public class JobRepository : IJobRepository
{
    private readonly IMongoCollection<Job> _jobs;

    public JobRepository(IMongoDatabase database)
    {
        _jobs = database.GetCollection<Job>("Jobs");
    }

    public async Task<Job?> GetByIdAsync(string id, CancellationToken cancellationToken = default) =>
        await _jobs.Find(j => j.Id == id).SingleOrDefaultAsync(cancellationToken);

    public async Task<Job?> GetBySourceUrlAsync(string userId, string sourceUrl, CancellationToken cancellationToken = default) =>
        await _jobs.Find(j => j.UserId == userId && j.SourceUrl == sourceUrl).SingleOrDefaultAsync(cancellationToken);

    public async Task<IEnumerable<Job>> GetByUserIdAsync(string userId, string? status = null, int page = 1, int pageSize = 20, CancellationToken cancellationToken = default)
    {
        var filter = Builders<Job>.Filter.Eq(j => j.UserId, userId);

        if (!string.IsNullOrWhiteSpace(status))
        {
            filter &= Builders<Job>.Filter.Eq(j => j.ApplicationStatus, status);
        }

        return await _jobs.Find(filter)
            .SortByDescending(j => j.DiscoveredAt)
            .Skip((page - 1) * pageSize)
            .Limit(pageSize)
            .ToListAsync(cancellationToken);
    }

    public async Task<int> CountByUserIdAsync(string userId, string? status = null, CancellationToken cancellationToken = default)
    {
        var filter = Builders<Job>.Filter.Eq(j => j.UserId, userId);

        if (!string.IsNullOrWhiteSpace(status))
        {
            filter &= Builders<Job>.Filter.Eq(j => j.ApplicationStatus, status);
        }

        return (int)await _jobs.CountDocumentsAsync(filter, cancellationToken: cancellationToken);
    }

    public async Task<string> AddAsync(Job job, CancellationToken cancellationToken = default)
    {
        await _jobs.InsertOneAsync(job, cancellationToken: cancellationToken);
        return job.Id;
    }

    public async Task<bool> UpdateAsync(Job job, CancellationToken cancellationToken = default)
    {
        var result = await _jobs.ReplaceOneAsync(j => j.Id == job.Id, job, cancellationToken: cancellationToken);
        return result.MatchedCount > 0;
    }

    public async Task<bool> DeleteAsync(string id, CancellationToken cancellationToken = default)
    {
        var result = await _jobs.DeleteOneAsync(j => j.Id == id, cancellationToken);
        return result.DeletedCount > 0;
    }

    public async Task<IEnumerable<Job>> GetPendingMatchingAsync(int batchSize = 50, CancellationToken cancellationToken = default)
    {
        var filter = Builders<Job>.Filter.And(
            Builders<Job>.Filter.Eq(j => j.MatchingScore, null),
            Builders<Job>.Filter.Ne(j => j.ApplicationStatus, "Applied"),
            Builders<Job>.Filter.Ne(j => j.ApplicationStatus, "Duplicate")
        );

        return await _jobs.Find(filter)
            .SortBy(j => j.DiscoveredAt)
            .Limit(batchSize)
            .ToListAsync(cancellationToken);
    }

    public async Task<IEnumerable<Job>> GetReadyForDocumentsAsync(int batchSize = 50, CancellationToken cancellationToken = default)
    {
        var filter = Builders<Job>.Filter.And(
            Builders<Job>.Filter.Ne(j => j.MatchingScore, null),
            Builders<Job>.Filter.Gte(j => j.MatchingScore, 60),
            Builders<Job>.Filter.Eq(j => j.TailoredResumeId, null),
            Builders<Job>.Filter.Eq(j => j.CoverLetterId, null)
        );

        return await _jobs.Find(filter)
            .SortByDescending(j => j.MatchingScore)
            .Limit(batchSize)
            .ToListAsync(cancellationToken);
    }

    public async Task<Job?> CheckDuplicateAsync(string userId, string company, string title, string? location, CancellationToken cancellationToken = default)
    {
        var filter = Builders<Job>.Filter.And(
            Builders<Job>.Filter.Eq(j => j.UserId, userId),
            Builders<Job>.Filter.Regex(j => j.Company, new BsonRegularExpression($"^{Regex.Escape(company)}$", "i")),
            Builders<Job>.Filter.Regex(j => j.Title, new BsonRegularExpression($"^{Regex.Escape(title)}$", "i"))
        );

        if (!string.IsNullOrWhiteSpace(location))
        {
            filter &= Builders<Job>.Filter.Regex(j => j.Location, new BsonRegularExpression($"^{Regex.Escape(location)}$", "i"));
        }

        return await _jobs.Find(filter)
            .SortByDescending(j => j.DiscoveredAt)
            .FirstOrDefaultAsync(cancellationToken);
    }
}