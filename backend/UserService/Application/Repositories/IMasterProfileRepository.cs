using JobTracker.UserService.Domain.Entities;

namespace JobTracker.UserService.Application.Repositories;

public interface IMasterProfileRepository
{
    Task<MasterProfile?> GetByUserIdAsync(string userId, CancellationToken cancellationToken = default);
    Task<MasterProfile?> GetByIdAsync(string id, CancellationToken cancellationToken = default);
    Task<string> AddAsync(MasterProfile masterProfile, CancellationToken cancellationToken = default);
    Task<bool> UpdateAsync(MasterProfile masterProfile, CancellationToken cancellationToken = default);
    Task<bool> DeleteAsync(string id, CancellationToken cancellationToken = default);
}

public interface IUserAutomationSettingsRepository
{
    Task<UserAutomationSettings?> GetByUserIdAsync(string userId, CancellationToken cancellationToken = default);
    Task<UserAutomationSettings?> GetByIdAsync(string id, CancellationToken cancellationToken = default);
    Task<string> AddAsync(UserAutomationSettings settings, CancellationToken cancellationToken = default);
    Task<bool> UpdateAsync(UserAutomationSettings settings, CancellationToken cancellationToken = default);
}

public interface IEmailDeliveryPreferencesRepository
{
    Task<EmailDeliveryPreferences?> GetByUserIdAsync(string userId, CancellationToken cancellationToken = default);
    Task<EmailDeliveryPreferences?> GetByIdAsync(string id, CancellationToken cancellationToken = default);
    Task<EmailDeliveryPreferences?> GetByUnsubscribeTokenAsync(string token, CancellationToken cancellationToken = default);
    Task<string> AddAsync(EmailDeliveryPreferences preferences, CancellationToken cancellationToken = default);
    Task<bool> UpdateAsync(EmailDeliveryPreferences preferences, CancellationToken cancellationToken = default);
}

public interface IDonationRepository
{
    Task<Donation?> GetByIdAsync(string id, CancellationToken cancellationToken = default);
    Task<Donation?> GetByProviderTransactionIdAsync(string providerTransactionId, CancellationToken cancellationToken = default);
    Task<Donation?> GetByProviderSessionIdAsync(string providerSessionId, CancellationToken cancellationToken = default);
    Task<IEnumerable<Donation>> GetByUserIdAsync(string userId, int page = 1, int pageSize = 20, CancellationToken cancellationToken = default);
    Task<int> CountByUserIdAsync(string userId, CancellationToken cancellationToken = default);
    Task<string> AddAsync(Donation donation, CancellationToken cancellationToken = default);
    Task<bool> UpdateAsync(Donation donation, CancellationToken cancellationToken = default);
}

public interface IJobRepository
{
    Task<Job?> GetByIdAsync(string id, CancellationToken cancellationToken = default);
    Task<Job?> GetBySourceUrlAsync(string userId, string sourceUrl, CancellationToken cancellationToken = default);
    Task<IEnumerable<Job>> GetByUserIdAsync(string userId, string? status = null, int page = 1, int pageSize = 20, CancellationToken cancellationToken = default);
    Task<int> CountByUserIdAsync(string userId, string? status = null, CancellationToken cancellationToken = default);
    Task<string> AddAsync(Job job, CancellationToken cancellationToken = default);
    Task<bool> UpdateAsync(Job job, CancellationToken cancellationToken = default);
    Task<bool> DeleteAsync(string id, CancellationToken cancellationToken = default);
    Task<IEnumerable<Job>> GetPendingMatchingAsync(int batchSize = 50, CancellationToken cancellationToken = default);
    Task<IEnumerable<Job>> GetReadyForDocumentsAsync(int batchSize = 50, CancellationToken cancellationToken = default);
    Task<Job?> CheckDuplicateAsync(string userId, string company, string title, string? location, CancellationToken cancellationToken = default);
}

public interface ITailoredResumeRepository
{
    Task<TailoredResume?> GetByIdAsync(string id, CancellationToken cancellationToken = default);
    Task<TailoredResume?> GetByJobApplicationIdAsync(string jobApplicationId, string documentType, CancellationToken cancellationToken = default);
    Task<IEnumerable<TailoredResume>> GetByJobApplicationIdAsync(string jobApplicationId, CancellationToken cancellationToken = default);
    Task<string> AddAsync(TailoredResume resume, CancellationToken cancellationToken = default);
    Task<bool> UpdateAsync(TailoredResume resume, CancellationToken cancellationToken = default);
}

public interface ICoverLetterRepository
{
    Task<CoverLetter?> GetByIdAsync(string id, CancellationToken cancellationToken = default);
    Task<CoverLetter?> GetByJobApplicationIdAsync(string jobApplicationId, CancellationToken cancellationToken = default);
    Task<IEnumerable<CoverLetter>> GetByJobApplicationIdAsync(string jobApplicationId, bool includeAll, CancellationToken cancellationToken = default);
    Task<string> AddAsync(CoverLetter coverLetter, CancellationToken cancellationToken = default);
    Task<bool> UpdateAsync(CoverLetter coverLetter, CancellationToken cancellationToken = default);
}

public interface ISavedSearchRepository
{
    Task<SavedSearch?> GetByIdAsync(string id, CancellationToken cancellationToken = default);
    Task<IEnumerable<SavedSearch>> GetByUserIdAsync(string userId, CancellationToken cancellationToken = default);
    Task<string> AddAsync(SavedSearch savedSearch, CancellationToken cancellationToken = default);
    Task<bool> UpdateAsync(SavedSearch savedSearch, CancellationToken cancellationToken = default);
    Task<bool> DeleteAsync(string id, CancellationToken cancellationToken = default);
}

public interface IJobAlertRepository
{
    Task<IEnumerable<JobAlert>> GetByUserIdAsync(string userId, bool unreadOnly = false, CancellationToken cancellationToken = default);
    Task<JobAlert?> GetByIdAsync(string id, CancellationToken cancellationToken = default);
    Task<string> AddAsync(JobAlert alert, CancellationToken cancellationToken = default);
    Task<bool> UpdateAsync(JobAlert alert, CancellationToken cancellationToken = default);
    Task<bool> DeleteAsync(string id, CancellationToken cancellationToken = default);
}