using JobTracker.UserService.Application.Repositories;
using JobTracker.UserService.Application.Services;
using JobTracker.UserService.Domain.Entities;
using MediatR;

namespace JobTracker.UserService.Application.Resumes.Commands;

public record UploadResumeCommand(
    string UserId,
    string FileName,
    string ContentType,
    long FileSize,
    byte[] Content) : IRequest<UploadResumeResult>;

public record UploadResumeResult(
    string MasterProfileId,
    ExtractedProfileData ExtractedData);

public class UploadResumeCommandHandler : IRequestHandler<UploadResumeCommand, UploadResumeResult>
{
    private readonly IMasterProfileRepository _masterProfileRepository;
    private readonly IAIResumeExtractionService _extractionService;

    public UploadResumeCommandHandler(
        IMasterProfileRepository masterProfileRepository,
        IAIResumeExtractionService extractionService)
    {
        _masterProfileRepository = masterProfileRepository;
        _extractionService = extractionService;
    }

    public async Task<UploadResumeResult> Handle(UploadResumeCommand request, CancellationToken cancellationToken)
    {
        // Check if user already has a master profile
        var existingProfile = await _masterProfileRepository.GetByUserIdAsync(request.UserId, cancellationToken);
        if (existingProfile != null)
        {
            // Delete existing profile to allow re-upload
            await _masterProfileRepository.DeleteAsync(existingProfile.Id, cancellationToken);
        }

        // Create new master profile
        var masterProfile = new MasterProfile(
            request.UserId,
            request.FileName,
            request.ContentType,
            request.FileSize,
            request.Content);

        await _masterProfileRepository.AddAsync(masterProfile, cancellationToken);

        // Start async extraction (simulated)
        _ = Task.Run(async () =>
        {
            try
            {
                var extractedData = await _extractionService.ExtractAsync(request.Content, request.ContentType);

                // Update master profile with extracted data
                masterProfile.SetExtractedData(extractedData);
                await _masterProfileRepository.UpdateAsync(masterProfile, CancellationToken.None);
            }
            catch (Exception ex)
            {
                // Log error - in production, use proper logging
                Console.WriteLine($"Extraction failed for {masterProfile.Id}: {ex.Message}");
            }
        });

        // Return immediately with master profile ID - extraction happens async
        // For now, return mock extracted data to simulate the flow
        var mockExtractedData = CreateMockExtractedData();

        return new UploadResumeResult(masterProfile.Id, mockExtractedData);
    }

    private static ExtractedProfileData CreateMockExtractedData()
    {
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
}