using JobTracker.SharedKernel.Exceptions;
using JobTracker.UserService.Application.Repositories;
using JobTracker.UserService.Domain.Entities;
using MongoDB.Driver;

namespace JobTracker.UserService.Infrastructure.Repositories;

public class SavedSearchRepository : ISavedSearchRepository
{
    private readonly IMongoCollection<SavedSearch> _savedSearches;

    public SavedSearchRepository(IMongoDatabase database)
    {
        _savedSearches = database.GetCollection<SavedSearch>("SavedSearches");
    }

    public async Task<SavedSearch?> GetByIdAsync(string id, CancellationToken cancellationToken = default) =>
        await _savedSearches.Find(s => s.Id == id).SingleOrDefaultAsync(cancellationToken);

    public async Task<IEnumerable<SavedSearch>> GetByUserIdAsync(string userId, CancellationToken cancellationToken = default) =>
        await _savedSearches.Find(s => s.UserId == userId).ToListAsync(cancellationToken);

    public async Task<string> AddAsync(SavedSearch savedSearch, CancellationToken cancellationToken = default)
    {
        await _savedSearches.InsertOneAsync(savedSearch, cancellationToken: cancellationToken);
        return savedSearch.Id;
    }

    public async Task<bool> UpdateAsync(SavedSearch savedSearch, CancellationToken cancellationToken = default)
    {
        var result = await _savedSearches.ReplaceOneAsync(s => s.Id == savedSearch.Id, savedSearch, cancellationToken: cancellationToken);
        return result.MatchedCount > 0;
    }

    public async Task<bool> DeleteAsync(string id, CancellationToken cancellationToken = default)
    {
        var result = await _savedSearches.DeleteOneAsync(s => s.Id == id, cancellationToken);
        return result.DeletedCount > 0;
    }
}