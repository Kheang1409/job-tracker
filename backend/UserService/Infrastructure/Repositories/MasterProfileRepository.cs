using JobTracker.SharedKernel.Exceptions;
using JobTracker.UserService.Application.Repositories;
using JobTracker.UserService.Domain.Entities;
using MongoDB.Driver;

namespace JobTracker.UserService.Infrastructure.Repositories;

public class MasterProfileRepository : IMasterProfileRepository
{
    private readonly IMongoCollection<MasterProfile> _masterProfiles;

    public MasterProfileRepository(IMongoDatabase database)
    {
        _masterProfiles = database.GetCollection<MasterProfile>("MasterProfiles");
    }

    public async Task<MasterProfile?> GetByUserIdAsync(string userId, CancellationToken cancellationToken = default) =>
        await _masterProfiles.Find(mp => mp.UserId == userId).SingleOrDefaultAsync(cancellationToken);

    public async Task<MasterProfile?> GetByIdAsync(string id, CancellationToken cancellationToken = default) =>
        await _masterProfiles.Find(mp => mp.Id == id).SingleOrDefaultAsync(cancellationToken);

    public async Task<string> AddAsync(MasterProfile masterProfile, CancellationToken cancellationToken = default)
    {
        await _masterProfiles.InsertOneAsync(masterProfile, cancellationToken: cancellationToken);
        return masterProfile.Id;
    }

    public async Task<bool> UpdateAsync(MasterProfile masterProfile, CancellationToken cancellationToken = default)
    {
        var result = await _masterProfiles.ReplaceOneAsync(
            mp => mp.Id == masterProfile.Id, masterProfile, cancellationToken: cancellationToken);
        return result.MatchedCount > 0;
    }

    public async Task<bool> DeleteAsync(string id, CancellationToken cancellationToken = default)
    {
        var result = await _masterProfiles.DeleteOneAsync(mp => mp.Id == id, cancellationToken);
        return result.DeletedCount > 0;
    }
}