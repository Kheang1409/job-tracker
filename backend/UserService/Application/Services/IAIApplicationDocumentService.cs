using JobTracker.UserService.Domain.Entities;

namespace JobTracker.UserService.Application.Services;

public interface IAIApplicationDocumentService
{
    Task<(string Content, string OriginalContent, string ModelUsed, int TokensUsed)> GenerateDocumentAsync(
        string documentType,
        ApprovedProfileData profileData,
        string jobDescription,
        string companyName,
        string roleTitle,
        string? customInstructions = null);
}