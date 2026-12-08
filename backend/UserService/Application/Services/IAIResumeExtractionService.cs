using JobTracker.UserService.Domain.Entities;

namespace JobTracker.UserService.Application.Services;

public interface IAIResumeExtractionService
{
    Task<ExtractedProfileData> ExtractAsync(byte[] fileContent, string contentType);
    Task<ProfileExtractionStatus> GetExtractionStatusAsync(string masterProfileId);
}