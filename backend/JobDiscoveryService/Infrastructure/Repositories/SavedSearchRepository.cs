using JobTracker.JobDiscoveryService.Application.Repositories;
using JobTracker.JobDiscoveryService.Domain.Entities;
using MongoDB.Bson;
using MongoDB.Driver;

namespace JobTracker.JobDiscoveryService.Infrastructure.Repositories;

public sealed class SavedSearchRepository : ISavedSearchRepository
{
    private readonly IMongoCollection<SavedSearch> _savedSearches;

    public SavedSearchRepository(IMongoDatabase database)
    {
        _savedSearches = database.GetCollection<SavedSearch>("saved_searches");
    }

    public async Task<SavedSearch?> GetByIdAsync(string id, CancellationToken ct = default)
    {
        if (!ObjectId.TryParse(id, out var objectId))
            return null;

        return await _savedSearches.Find(s => s.Id == id).FirstOrDefaultAsync(ct);
    }

    public async Task<IEnumerable<SavedSearch>> GetByUserIdAsync(string userId, CancellationToken ct = default)
    {
        return await _savedSearches.Find(s => s.UserId == userId)
            .SortByDescending(s => s.CreatedAt)
            .ToListAsync(ct);
    }

    public async Task CreateAsync(SavedSearch search, CancellationToken ct = default)
    {
        await _savedSearches.InsertOneAsync(search, cancellationToken: ct);
    }

    public async Task UpdateAsync(SavedSearch search, CancellationToken ct = default)
    {
        await _savedSearches.ReplaceOneAsync(s => s.Id == search.Id, search, cancellationToken: ct);
    }

    public async Task DeleteAsync(string id, CancellationToken ct = default)
    {
        await _savedSearches.DeleteOneAsync(s => s.Id == id, ct);
    }
}

public sealed class JobAlertRepository : IJobAlertRepository
{
    private readonly IMongoCollection<JobAlert> _alerts;
    private readonly IMongoCollection<SavedSearch> _savedSearches;

    public JobAlertRepository(IMongoDatabase database)
    {
        _alerts = database.GetCollection<JobAlert>("job_alerts");
        _savedSearches = database.GetCollection<SavedSearch>("saved_searches");
    }

    public async Task<IEnumerable<JobAlert>> GetByUserIdAsync(string userId, bool unreadOnly = false, CancellationToken ct = default)
    {
        // Get user's search IDs
        var searchIds = await _savedSearches.Find(s => s.UserId == userId)
            .Project(s => s.Id)
            .ToListAsync(ct);

        var filter = Builders<JobAlert>.Filter.In(a => a.SearchId, searchIds);

        if (unreadOnly)
        {
            filter &= Builders<JobAlert>.Filter.Eq(a => a.Read, false);
        }

        return await _alerts.Find(filter)
            .SortByDescending(a => a.SentAt)
            .ToListAsync(ct);
    }

    public async Task<JobAlert?> GetByIdAsync(string id, CancellationToken ct = default)
    {
        if (!ObjectId.TryParse(id, out var objectId))
            return null;

        return await _alerts.Find(a => a.Id == id).FirstOrDefaultAsync(ct);
    }

    public async Task CreateAsync(JobAlert alert, CancellationToken ct = default)
    {
        await _alerts.InsertOneAsync(alert, cancellationToken: ct);
    }

    public async Task MarkAsReadAsync(string id, string userId, CancellationToken ct = default)
    {
        var alert = await GetByIdAsync(id, ct);
        if (alert is null)
            return;

        // Verify ownership
        var search = await _savedSearches.Find(s => s.Id == alert.SearchId).FirstOrDefaultAsync(ct);
        if (search?.UserId != userId)
            return;

        await _alerts.UpdateOneAsync(
            a => a.Id == id,
            Builders<JobAlert>.Update.Set(a => a.Read, true),
            cancellationToken: ct);
    }

    public async Task DeleteAsync(string id, string userId, CancellationToken ct = default)
    {
        var alert = await GetByIdAsync(id, ct);
        if (alert is null)
            return;

        // Verify ownership
        var search = await _savedSearches.Find(s => s.Id == alert.SearchId).FirstOrDefaultAsync(ct);
        if (search?.UserId != userId)
            return;

        await _alerts.DeleteOneAsync(a => a.Id == id, ct);
    }
}

public sealed class JobApplicationRepository : IJobApplicationRepository
{
    private readonly IMongoCollection<JobApplication> _applications;

    public JobApplicationRepository(IMongoDatabase database)
    {
        _applications = database.GetCollection<JobApplication>("job_applications");
    }

    public async Task<bool> ExistsAsync(string userId, string company, string title, CancellationToken ct = default)
    {
        var filter = Builders<JobApplication>.Filter.And(
            Builders<JobApplication>.Filter.Eq(a => a.UserId, userId),
            Builders<JobApplication>.Filter.Regex(a => a.Company, new BsonRegularExpression($"^{company}$", "i")),
            Builders<JobApplication>.Filter.Regex(a => a.Role, new BsonRegularExpression($"^{title}$", "i"))
        );

        var count = await _applications.CountDocumentsAsync(filter, cancellationToken: ct);
        return count > 0;
    }
}

// Need to define JobApplication for this repository
public sealed class JobApplication
{
    public string Id { get; set; } = string.Empty;
    public string UserId { get; set; } = string.Empty;
    public string Company { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
}