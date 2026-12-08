using JobTracker.UserService.Application.Services;
using JobTracker.UserService.Domain.Entities;

namespace JobTracker.UserService.Infrastructure.Services;

public class AIResumeExtractionService : IAIResumeExtractionService
{
    // In-memory storage for extraction status (in production, use Redis or database)
    private static readonly Dictionary<string, ProfileExtractionStatus> _extractionStatuses = new();

    public async Task<ExtractedProfileData> ExtractAsync(byte[] fileContent, string contentType)
    {
        // Simulate async extraction process
        await Task.Delay(2000); // Simulate processing time

        // In a real implementation, this would call an AI service (e.g., OpenAI, Azure AI Document Intelligence)
        // For now, return mock data that matches the frontend's expected structure
        return new ExtractedProfileData
        {
            FirstName = "John",
            LastName = "Doe",
            Email = "john.doe@example.com",
            Phone = "+1-555-0123",
            Location = "San Francisco, CA",
            Summary = "Experienced software engineer with 8+ years of experience in full-stack development.",
            Skills = ["C#", "TypeScript", "Angular", ".NET", "MongoDB", "AWS", "Docker", "Kubernetes"],
            Experiences =
            [
                new ExtractedExperience
                {
                    Company = "Tech Corp",
                    Position = "Senior Software Engineer",
                    StartDate = "2020-01",
                    EndDate = null,
                    IsCurrent = true,
                    Description = "Lead full-stack development team building scalable web applications.",
                    Location = "San Francisco, CA"
                },
                new ExtractedExperience
                {
                    Company = "Startup Inc",
                    Position = "Software Engineer",
                    StartDate = "2017-06",
                    EndDate = "2019-12",
                    IsCurrent = false,
                    Description = "Developed and maintained microservices architecture.",
                    Location = "New York, NY"
                }
            ],
            Education =
            [
                new ExtractedEducation
                {
                    Institution = "Stanford University",
                    Degree = "Master of Science",
                    FieldOfStudy = "Computer Science",
                    StartDate = "2015-09",
                    EndDate = "2017-06",
                    Gpa = "3.9",
                    Location = "Stanford, CA"
                }
            ],
            Projects =
            [
                new ExtractedProject
                {
                    Name = "Job Tracker",
                    Description = "Full-stack job application tracking system",
                    StartDate = "2024-01",
                    EndDate = null,
                    Url = "https://github.com/johndoe/job-tracker",
                    Technologies = ["Angular", ".NET", "MongoDB"]
                }
            ],
            Certifications =
            [
                new ExtractedCertification
                {
                    Name = "AWS Certified Solutions Architect",
                    Issuer = "Amazon Web Services",
                    IssueDate = "2023-03",
                    ExpiryDate = "2026-03",
                    CredentialId = "AWS-SAA-123456",
                    Url = "https://aws.amazon.com/certification"
                }
            ],
            Languages =
            [
                new ExtractedLanguage { Language = "English", Proficiency = "Native" },
                new ExtractedLanguage { Language = "Spanish", Proficiency = "Conversational" }
            ],
            Links =
            [
                new ExtractedLink { Type = "GitHub", Url = "https://github.com/johndoe", Label = "GitHub Profile" },
                new ExtractedLink { Type = "LinkedIn", Url = "https://linkedin.com/in/johndoe", Label = "LinkedIn Profile" }
            ]
        };
    }

    public Task<ProfileExtractionStatus> GetExtractionStatusAsync(string masterProfileId)
    {
        if (_extractionStatuses.TryGetValue(masterProfileId, out var status))
        {
            return Task.FromResult(status);
        }

        // Default status - not started
        return Task.FromResult(new ProfileExtractionStatus
        {
            MasterProfileId = masterProfileId,
            Status = ExtractionStatus.Processing,
            Progress = 0,
            Error = null
        });
    }

    // Internal method to update status (called by background worker)
    public static void UpdateStatus(string masterProfileId, ProfileExtractionStatus status)
    {
        _extractionStatuses[masterProfileId] = status;
    }
}