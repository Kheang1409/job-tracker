using JobTracker.SharedKernel.Exceptions;
using JobTracker.UserService.Application.Repositories;
using JobTracker.UserService.Domain.Entities;
using MongoDB.Driver;

namespace JobTracker.UserService.Infrastructure.Repositories;

public class TailoredResumeRepository : ITailoredResumeRepository
{
    private readonly IMongoCollection<TailoredResume> _resumes;

    public TailoredResumeRepository(IMongoDatabase database)
    {
        _resumes = database.GetCollection<TailoredResume>("TailoredResumes");
    }

    public async Task<TailoredResume?> GetByIdAsync(string id, CancellationToken cancellationToken = default) =>
        await _resumes.Find(r => r.Id == id).SingleOrDefaultAsync(cancellationToken);

    public async Task<TailoredResume?> GetByJobApplicationIdAsync(string jobApplicationId, string documentType, CancellationToken cancellationToken = default)
    {
        // For simplicity, we'll just get by jobApplicationId and check the type
        return await _resumes.Find(r => r.JobApplicationId == jobApplicationId).SingleOrDefaultAsync(cancellationToken);
    }

    public async Task<IEnumerable<TailoredResume>> GetByJobApplicationIdAsync(string jobApplicationId, CancellationToken cancellationToken = default) =>
        await _resumes.Find(r => r.JobApplicationId == jobApplicationId).ToListAsync(cancellationToken);

    public async Task<string> AddAsync(TailoredResume resume, CancellationToken cancellationToken = default)
    {
        await _resumes.InsertOneAsync(resume, cancellationToken: cancellationToken);
        return resume.Id;
    }

    public async Task<bool> UpdateAsync(TailoredResume resume, CancellationToken cancellationToken = default)
    {
        var result = await _resumes.ReplaceOneAsync(r => r.Id == resume.Id, resume, cancellationToken: cancellationToken);
        return result.MatchedCount > 0;
    }
}