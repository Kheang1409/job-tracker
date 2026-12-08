using JobTracker.UserService.Application.Repositories;
using JobTracker.UserService.Domain.Entities;
using MongoDB.Driver;

namespace JobTracker.UserService.Infrastructure.Repositories;

public class EmailDeliveryPreferencesRepository : IEmailDeliveryPreferencesRepository
{
    private readonly IMongoCollection<EmailDeliveryPreferences> _preferences;

    public EmailDeliveryPreferencesRepository(IMongoDatabase database)
    {
        _preferences = database.GetCollection<EmailDeliveryPreferences>("EmailDeliveryPreferences");
    }

    public async Task<EmailDeliveryPreferences?> GetByUserIdAsync(string userId, CancellationToken cancellationToken = default)
    {
        return await _preferences.Find(p => p.UserId == userId).SingleOrDefaultAsync(cancellationToken);
    }

    public async Task<EmailDeliveryPreferences?> GetByIdAsync(string id, CancellationToken cancellationToken = default)
    {
        return await _preferences.Find(p => p.Id == id).SingleOrDefaultAsync(cancellationToken);
    }

    public async Task<EmailDeliveryPreferences?> GetByUnsubscribeTokenAsync(string token, CancellationToken cancellationToken = default)
    {
        return await _preferences.Find(p => p.UnsubscribeToken == token).SingleOrDefaultAsync(cancellationToken);
    }

    public async Task<string> AddAsync(EmailDeliveryPreferences preferences, CancellationToken cancellationToken = default)
    {
        await _preferences.InsertOneAsync(preferences, cancellationToken: cancellationToken);
        return preferences.Id;
    }

    public async Task<bool> UpdateAsync(EmailDeliveryPreferences preferences, CancellationToken cancellationToken = default)
    {
        var result = await _preferences.ReplaceOneAsync(p => p.Id == preferences.Id, preferences, cancellationToken: cancellationToken);
        return result.MatchedCount > 0;
    }
}