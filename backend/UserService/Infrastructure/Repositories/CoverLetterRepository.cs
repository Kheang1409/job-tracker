using JobTracker.SharedKernel.Exceptions;
using JobTracker.UserService.Application.Repositories;
using JobTracker.UserService.Domain.Entities;
using MongoDB.Driver;

namespace JobTracker.UserService.Infrastructure.Repositories;

public class CoverLetterRepository : ICoverLetterRepository
{
    private readonly IMongoCollection<CoverLetter> _coverLetters;

    public CoverLetterRepository(IMongoDatabase database)
    {
        _coverLetters = database.GetCollection<CoverLetter>("CoverLetters");
    }

    public async Task<CoverLetter?> GetByIdAsync(string id, CancellationToken cancellationToken = default) =>
        await _coverLetters.Find(c => c.Id == id).SingleOrDefaultAsync(cancellationToken);

    public async Task<CoverLetter?> GetByJobApplicationIdAsync(string jobApplicationId, CancellationToken cancellationToken = default) =>
        await _coverLetters.Find(c => c.JobApplicationId == jobApplicationId).SingleOrDefaultAsync(cancellationToken);

    public async Task<IEnumerable<CoverLetter>> GetByJobApplicationIdAsync(string jobApplicationId, bool includeAll, CancellationToken cancellationToken = default) =>
        await _coverLetters.Find(c => c.JobApplicationId == jobApplicationId).ToListAsync(cancellationToken);

    public async Task<string> AddAsync(CoverLetter coverLetter, CancellationToken cancellationToken = default)
    {
        await _coverLetters.InsertOneAsync(coverLetter, cancellationToken: cancellationToken);
        return coverLetter.Id;
    }

    public async Task<bool> UpdateAsync(CoverLetter coverLetter, CancellationToken cancellationToken = default)
    {
        var result = await _coverLetters.ReplaceOneAsync(c => c.Id == coverLetter.Id, coverLetter, cancellationToken: cancellationToken);
        return result.MatchedCount > 0;
    }
}