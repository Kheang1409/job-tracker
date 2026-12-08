using JobTracker.SharedKernel.Exceptions;
using JobTracker.UserService.Application.Repositories;
using JobTracker.UserService.Domain.Entities;
using MongoDB.Driver;

namespace JobTracker.UserService.Infrastructure.Repositories;

public class JobAlertRepository : IJobAlertRepository
{
    private readonly IMongoCollection<JobAlert> _alerts;

    public JobAlertRepository(IMongoDatabase database)
    {
        _alerts = database.GetCollection<JobAlert>("JobAlerts");
    }

    public async Task<IEnumerable<JobAlert>> GetByUserIdAsync(string userId, bool unreadOnly = false, CancellationToken cancellationToken = default)
    {
        var filter = Builders<JobAlert>.Filter.Eq(a => a.UserId, userId);
        if (unreadOnly)
        {
            filter &= Builders<JobAlert>.Filter.Eq(a => a.Read, false);
        }
        return await _alerts.Find(filter).SortByDescending(a => a.SentAt).ToListAsync(cancellationToken);
    }

    public async Task<JobAlert?> GetByIdAsync(string id, CancellationToken cancellationToken = default) =>
        await _alerts.Find(a => a.Id == id).SingleOrDefaultAsync(cancellationToken);

    public async Task<string> AddAsync(JobAlert alert, CancellationToken cancellationToken = default)
    {
        await _alerts.InsertOneAsync(alert, cancellationToken: cancellationToken);
        return alert.Id;
    }

    public async Task<bool> UpdateAsync(JobAlert alert, CancellationToken cancellationToken = default)
    {
        var result = await _alerts.ReplaceOneAsync(a => a.Id == alert.Id, alert, cancellationToken: cancellationToken);
        return result.MatchedCount > 0;
    }

    public async Task<bool> DeleteAsync(string id, CancellationToken cancellationToken = default)
    {
        var result = await _alerts.DeleteOneAsync(a => a.Id == id, cancellationToken);
        return result.DeletedCount > 0;
    }
}