using JobTracker.UserService.Application.Repositories;
using JobTracker.UserService.Domain.Entities;
using MongoDB.Driver;

namespace JobTracker.UserService.Infrastructure.Repositories;

public class UserAutomationSettingsRepository : IUserAutomationSettingsRepository
{
    private readonly IMongoCollection<UserAutomationSettings> _settings;

    public UserAutomationSettingsRepository(IMongoDatabase database)
    {
        _settings = database.GetCollection<UserAutomationSettings>("UserAutomationSettings");
    }

    public async Task<UserAutomationSettings?> GetByUserIdAsync(string userId, CancellationToken cancellationToken = default)
    {
        return await _settings.Find(s => s.UserId == userId).SingleOrDefaultAsync(cancellationToken);
    }

    public async Task<UserAutomationSettings?> GetByIdAsync(string id, CancellationToken cancellationToken = default)
    {
        return await _settings.Find(s => s.Id == id).SingleOrDefaultAsync(cancellationToken);
    }

    public async Task<string> AddAsync(UserAutomationSettings settings, CancellationToken cancellationToken = default)
    {
        await _settings.InsertOneAsync(settings, cancellationToken: cancellationToken);
        return settings.Id;
    }

    public async Task<bool> UpdateAsync(UserAutomationSettings settings, CancellationToken cancellationToken = default)
    {
        var result = await _settings.ReplaceOneAsync(s => s.Id == settings.Id, settings, cancellationToken: cancellationToken);
        return result.MatchedCount > 0;
    }
}