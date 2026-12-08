using JobTracker.UserService.Application.Repositories;
using JobTracker.UserService.Domain.Entities;
using MongoDB.Driver;

namespace JobTracker.UserService.Infrastructure.Repositories;

public class DonationRepository : IDonationRepository
{
    private readonly IMongoCollection<Donation> _donations;

    public DonationRepository(IMongoDatabase database)
    {
        _donations = database.GetCollection<Donation>("Donations");
    }

    public async Task<Donation?> GetByIdAsync(string id, CancellationToken cancellationToken = default)
    {
        return await _donations.Find(d => d.Id == id).SingleOrDefaultAsync(cancellationToken);
    }

    public async Task<Donation?> GetByProviderTransactionIdAsync(string providerTransactionId, CancellationToken cancellationToken = default)
    {
        return await _donations.Find(d => d.ProviderTransactionId == providerTransactionId).SingleOrDefaultAsync(cancellationToken);
    }

    public async Task<Donation?> GetByProviderSessionIdAsync(string providerSessionId, CancellationToken cancellationToken = default)
    {
        return await _donations.Find(d => d.ProviderSessionId == providerSessionId).SingleOrDefaultAsync(cancellationToken);
    }

    public async Task<IEnumerable<Donation>> GetByUserIdAsync(string userId, int page = 1, int pageSize = 20, CancellationToken cancellationToken = default)
    {
        var skip = (page - 1) * pageSize;
        return await _donations.Find(d => d.UserId == userId)
            .SortByDescending(d => d.CreatedAt)
            .Skip(skip)
            .Limit(pageSize)
            .ToListAsync(cancellationToken);
    }

    public async Task<int> CountByUserIdAsync(string userId, CancellationToken cancellationToken = default)
    {
        var count = await _donations.CountDocumentsAsync(d => d.UserId == userId, cancellationToken: cancellationToken);
        return (int)count;
    }

    public async Task<string> AddAsync(Donation donation, CancellationToken cancellationToken = default)
    {
        await _donations.InsertOneAsync(donation, cancellationToken: cancellationToken);
        return donation.Id;
    }

    public async Task<bool> UpdateAsync(Donation donation, CancellationToken cancellationToken = default)
    {
        var result = await _donations.ReplaceOneAsync(d => d.Id == donation.Id, donation, cancellationToken: cancellationToken);
        return result.MatchedCount > 0;
    }
}