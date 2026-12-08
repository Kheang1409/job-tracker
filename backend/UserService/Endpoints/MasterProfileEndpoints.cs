using JobTracker.UserService.Application.Resumes.Commands;
using JobTracker.UserService.Application.Resumes.Queries;
using JobTracker.UserService.Domain.Entities;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace JobTracker.UserService.API.Endpoints;

public static class MasterProfileEndpoints
{
    public static IEndpointRouteBuilder MapMasterProfileEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var masterProfile = endpoints.MapGroup("/api/master-profile").RequireAuthorization();

        masterProfile.MapPost("/upload", UploadResume)
            .DisableAntiforgery()
            .Accepts<IFormFile>("multipart/form-data")
            .Produces<ResumeUploadResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status401Unauthorized);

        masterProfile.MapGet("", GetMasterProfile)
            .Produces<MasterProfileResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status401Unauthorized);

        masterProfile.MapGet("/{masterProfileId}/extraction-status", GetExtractionStatus)
            .Produces<ProfileExtractionStatusResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status401Unauthorized);

        masterProfile.MapPost("/approve", ApproveProfile)
            .Produces<MasterProfileResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status401Unauthorized);

        masterProfile.MapPost("/{masterProfileId}/reject", RejectProfile)
            .Produces(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status401Unauthorized);

        masterProfile.MapGet("/{masterProfileId}/resume", DownloadResume)
            .Produces(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status401Unauthorized);

        masterProfile.MapDelete("", DeleteMasterProfile)
            .Produces(StatusCodes.Status204NoContent)
            .Produces(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status401Unauthorized);

        return endpoints;
    }

    private static async Task<Results<Ok<ResumeUploadResponse>, BadRequest<string>, UnauthorizedHttpResult>> UploadResume(
        HttpContext context,
        IMediator mediator)
    {
        var userId = context.GetUserId();

        if (!context.Request.HasFormContentType)
            return TypedResults.BadRequest("Expected multipart/form-data");

        var form = await context.Request.ReadFormAsync();
        var file = form.Files.GetFile("resume");

        if (file == null || file.Length == 0)
            return TypedResults.BadRequest("No file uploaded");

        // Validate file type
        var allowedTypes = new[] { "application/pdf", "application/msword", "application/vnd.openxmlformats-officedocument.wordprocessingml.document" };
        if (!allowedTypes.Contains(file.ContentType.ToLowerInvariant()))
            return TypedResults.BadRequest("Invalid file type. Please upload a PDF, DOC, or DOCX file.");

        // Validate file size (10MB)
        if (file.Length > 10 * 1024 * 1024)
            return TypedResults.BadRequest("File size exceeds 10MB limit.");

        // Read file content
        using var memoryStream = new MemoryStream();
        await file.CopyToAsync(memoryStream);
        var fileContent = memoryStream.ToArray();

        var command = new UploadResumeCommand(
            userId,
            file.FileName,
            file.ContentType,
            file.Length,
            fileContent);

        var result = await mediator.Send(command);

        var response = new ResumeUploadResponse(
            result.MasterProfileId,
            new ExtractedProfileDataResponse(
                result.ExtractedData.FirstName,
                result.ExtractedData.LastName,
                result.ExtractedData.Email,
                result.ExtractedData.Phone,
                result.ExtractedData.Location,
                result.ExtractedData.Summary,
                result.ExtractedData.Skills,
                result.ExtractedData.Experiences.Select(e => new ExtractedExperienceResponse(
                    e.Company, e.Position, e.StartDate, e.EndDate, e.IsCurrent, e.Description, e.Location)).ToList(),
                result.ExtractedData.Education.Select(e => new ExtractedEducationResponse(
                    e.Institution, e.Degree, e.FieldOfStudy, e.StartDate, e.EndDate, e.Gpa, e.Location)).ToList(),
                result.ExtractedData.Projects.Select(p => new ExtractedProjectResponse(
                    p.Name, p.Description, p.StartDate, p.EndDate, p.Url, p.Technologies)).ToList(),
                result.ExtractedData.Certifications.Select(c => new ExtractedCertificationResponse(
                    c.Name, c.Issuer, c.IssueDate, c.ExpiryDate, c.CredentialId, c.Url)).ToList(),
                result.ExtractedData.Languages.Select(l => new ExtractedLanguageResponse(l.Language, l.Proficiency)).ToList(),
                result.ExtractedData.Links.Select(l => new ExtractedLinkResponse(l.Type, l.Url, l.Label)).ToList()
            ));

        return TypedResults.Ok(response);
    }

    private static async Task<Results<Ok<MasterProfileResponse>, NotFound, UnauthorizedHttpResult>> GetMasterProfile(
        HttpContext context,
        IMediator mediator)
    {
        var userId = context.GetUserId();
        var masterProfile = await mediator.Send(new GetMasterProfileQuery(userId));

        if (masterProfile == null)
            return TypedResults.NotFound();

        var response = MapToResponse(masterProfile);
        return TypedResults.Ok(response);
    }

    private static async Task<Results<Ok<ProfileExtractionStatusResponse>, NotFound, UnauthorizedHttpResult>> GetExtractionStatus(
        string masterProfileId,
        HttpContext context,
        IMediator mediator)
    {
        var userId = context.GetUserId();
        var masterProfile = await mediator.Send(new GetMasterProfileQuery(userId));

        if (masterProfile == null || masterProfile.Id != masterProfileId)
            return TypedResults.NotFound();

        var status = await mediator.Send(new GetExtractionStatusQuery(masterProfileId));

        var response = new ProfileExtractionStatusResponse(
            status.MasterProfileId,
            status.Status.ToString(),
            status.Progress,
            status.Error);

        return TypedResults.Ok(response);
    }

    private static async Task<Results<Ok<MasterProfileResponse>, BadRequest<string>, NotFound, UnauthorizedHttpResult>> ApproveProfile(
        HttpContext context,
        IMediator mediator,
        [FromBody] ProfileApprovalRequest request)
    {
        var userId = context.GetUserId();

        if (request.ApprovedData == null)
            return TypedResults.BadRequest("Approved data is required.");

        var approvedData = MapToApprovedProfileData(request.ApprovedData);
        var command = new ApproveProfileCommand(userId, approvedData);

        try
        {
            var masterProfile = await mediator.Send(command);
            var response = MapToResponse(masterProfile);
            return TypedResults.Ok(response);
        }
        catch (InvalidOperationException ex)
        {
            return TypedResults.BadRequest(ex.Message);
        }
    }

    private static ApprovedProfileData MapToApprovedProfileData(ApprovedProfileDataRequest request) => new()
    {
        FirstName = request.FirstName,
        LastName = request.LastName,
        Email = request.Email,
        Phone = request.Phone,
        Location = request.Location,
        Summary = request.Summary,
        Skills = request.Skills,
        Experiences = request.Experiences.Select(e => new ApprovedExperience
        {
            Company = e.Company,
            Position = e.Position,
            StartDate = e.StartDate,
            EndDate = e.EndDate,
            IsCurrent = e.IsCurrent,
            Description = e.Description,
            Location = e.Location,
            BulletPoints = e.BulletPoints
        }).ToList(),
        Education = request.Education.Select(e => new ApprovedEducation
        {
            Institution = e.Institution,
            Degree = e.Degree,
            FieldOfStudy = e.FieldOfStudy,
            StartDate = e.StartDate,
            EndDate = e.EndDate,
            Gpa = e.Gpa,
            Location = e.Location
        }).ToList(),
        Projects = request.Projects.Select(p => new ApprovedProject
        {
            Name = p.Name,
            Description = p.Description,
            StartDate = p.StartDate,
            EndDate = p.EndDate,
            Url = p.Url,
            Technologies = p.Technologies
        }).ToList(),
        Certifications = request.Certifications.Select(c => new ApprovedCertification
        {
            Name = c.Name,
            Issuer = c.Issuer,
            IssueDate = c.IssueDate,
            ExpiryDate = c.ExpiryDate,
            CredentialId = c.CredentialId,
            Url = c.Url
        }).ToList(),
        Languages = request.Languages.Select(l => new ApprovedLanguage
        {
            Language = l.Language,
            Proficiency = l.Proficiency
        }).ToList(),
        Links = request.Links.Select(l => new ApprovedLink
        {
            Type = l.Type,
            Url = l.Url,
            Label = l.Label
        }).ToList()
    };

    private static async Task<Results<Ok, BadRequest<string>, NotFound, UnauthorizedHttpResult>> RejectProfile(
        string masterProfileId,
        HttpContext context,
        IMediator mediator,
        [FromBody] RejectProfileRequest request)
    {
        var userId = context.GetUserId();

        if (string.IsNullOrWhiteSpace(request.Reason))
            return TypedResults.BadRequest("Rejection reason is required.");

        var command = new RejectProfileCommand(userId, masterProfileId, request.Reason);

        try
        {
            await mediator.Send(command);
            return TypedResults.Ok();
        }
        catch (InvalidOperationException ex)
        {
            return TypedResults.BadRequest(ex.Message);
        }
        catch (UnauthorizedAccessException)
        {
            return TypedResults.NotFound();
        }
    }

    private static async Task<Results<FileContentHttpResult, NotFound, UnauthorizedHttpResult>> DownloadResume(
        string masterProfileId,
        HttpContext context,
        IMediator mediator)
    {
        var userId = context.GetUserId();
        var result = await mediator.Send(new DownloadResumeQuery(userId, masterProfileId));

        if (result == null)
            return TypedResults.NotFound();

        var (content, fileName, contentType) = result.Value;
        return TypedResults.File(content, contentType, fileName);
    }

    private static async Task<Results<NoContent, NotFound, UnauthorizedHttpResult>> DeleteMasterProfile(
        HttpContext context,
        IMediator mediator)
    {
        var userId = context.GetUserId();

        try
        {
            await mediator.Send(new DeleteMasterProfileCommand(userId));
            return TypedResults.NoContent();
        }
        catch (InvalidOperationException)
        {
            return TypedResults.NotFound();
        }
    }

    private static MasterProfileResponse MapToResponse(MasterProfile masterProfile)
    {
        return new MasterProfileResponse(
            masterProfile.Id,
            masterProfile.UserId,
            masterProfile.Status.ToString(),
            masterProfile.OriginalResumeFileName,
            masterProfile.OriginalResumeContentType,
            masterProfile.OriginalResumeSize,
            masterProfile.ExtractedData != null ? new ExtractedProfileDataResponse(
                masterProfile.ExtractedData.FirstName,
                masterProfile.ExtractedData.LastName,
                masterProfile.ExtractedData.Email,
                masterProfile.ExtractedData.Phone,
                masterProfile.ExtractedData.Location,
                masterProfile.ExtractedData.Summary,
                masterProfile.ExtractedData.Skills,
                masterProfile.ExtractedData.Experiences.Select(e => new ExtractedExperienceResponse(
                    e.Company, e.Position, e.StartDate, e.EndDate, e.IsCurrent, e.Description, e.Location)).ToList(),
                masterProfile.ExtractedData.Education.Select(e => new ExtractedEducationResponse(
                    e.Institution, e.Degree, e.FieldOfStudy, e.StartDate, e.EndDate, e.Gpa, e.Location)).ToList(),
                masterProfile.ExtractedData.Projects.Select(p => new ExtractedProjectResponse(
                    p.Name, p.Description, p.StartDate, p.EndDate, p.Url, p.Technologies)).ToList(),
                masterProfile.ExtractedData.Certifications.Select(c => new ExtractedCertificationResponse(
                    c.Name, c.Issuer, c.IssueDate, c.ExpiryDate, c.CredentialId, c.Url)).ToList(),
                masterProfile.ExtractedData.Languages.Select(l => new ExtractedLanguageResponse(l.Language, l.Proficiency)).ToList(),
                masterProfile.ExtractedData.Links.Select(l => new ExtractedLinkResponse(l.Type, l.Url, l.Label)).ToList()
            ) : null,
            masterProfile.ApprovedData != null ? new ApprovedProfileDataResponse(
                masterProfile.ApprovedData.FirstName,
                masterProfile.ApprovedData.LastName,
                masterProfile.ApprovedData.Email,
                masterProfile.ApprovedData.Phone,
                masterProfile.ApprovedData.Location,
                masterProfile.ApprovedData.Summary,
                masterProfile.ApprovedData.Skills,
                masterProfile.ApprovedData.Experiences.Select(e => new ApprovedExperienceResponse(
                    e.Company, e.Position, e.StartDate, e.EndDate, e.IsCurrent, e.Description, e.Location, e.BulletPoints)).ToList(),
                masterProfile.ApprovedData.Education.Select(e => new ApprovedEducationResponse(
                    e.Institution, e.Degree, e.FieldOfStudy, e.StartDate, e.EndDate, e.Gpa, e.Location)).ToList(),
                masterProfile.ApprovedData.Projects.Select(p => new ApprovedProjectResponse(
                    p.Name, p.Description, p.StartDate, p.EndDate, p.Url, p.Technologies)).ToList(),
                masterProfile.ApprovedData.Certifications.Select(c => new ApprovedCertificationResponse(
                    c.Name, c.Issuer, c.IssueDate, c.ExpiryDate, c.CredentialId, c.Url)).ToList(),
                masterProfile.ApprovedData.Languages.Select(l => new ApprovedLanguageResponse(l.Language, l.Proficiency)).ToList(),
                masterProfile.ApprovedData.Links.Select(l => new ApprovedLinkResponse(l.Type, l.Url, l.Label)).ToList()
            ) : null,
            masterProfile.CreatedAt,
            masterProfile.UpdatedAt,
            masterProfile.ApprovedAt,
            masterProfile.RejectionReason
        );
    }
}

// Contracts
public record ResumeUploadResponse(string MasterProfileId, ExtractedProfileDataResponse ExtractedData);

public record ExtractedProfileDataResponse(
    string FirstName, string LastName, string Email, string Phone, string Location, string Summary,
    List<string> Skills,
    List<ExtractedExperienceResponse> Experiences,
    List<ExtractedEducationResponse> Education,
    List<ExtractedProjectResponse> Projects,
    List<ExtractedCertificationResponse> Certifications,
    List<ExtractedLanguageResponse> Languages,
    List<ExtractedLinkResponse> Links);

public record ExtractedExperienceResponse(string Company, string Position, string StartDate, string? EndDate, bool IsCurrent, string Description, string Location);
public record ExtractedEducationResponse(string Institution, string Degree, string FieldOfStudy, string StartDate, string? EndDate, string? Gpa, string Location);
public record ExtractedProjectResponse(string Name, string Description, string StartDate, string? EndDate, string Url, List<string> Technologies);
public record ExtractedCertificationResponse(string Name, string Issuer, string IssueDate, string? ExpiryDate, string? CredentialId, string Url);
public record ExtractedLanguageResponse(string Language, string Proficiency);
public record ExtractedLinkResponse(string Type, string Url, string Label);

public record ProfileExtractionStatusResponse(string MasterProfileId, string Status, int Progress, string? Error);

public record MasterProfileResponse(
    string Id, string UserId, string Status, string OriginalResumeFileName, string OriginalResumeContentType, long OriginalResumeSize,
    ExtractedProfileDataResponse? ExtractedData,
    ApprovedProfileDataResponse? ApprovedData,
    DateTime CreatedAt, DateTime? UpdatedAt, DateTime? ApprovedAt, string? RejectionReason);

public record ApprovedProfileDataResponse(
    string FirstName, string LastName, string Email, string Phone, string Location, string Summary,
    List<string> Skills,
    List<ApprovedExperienceResponse> Experiences,
    List<ApprovedEducationResponse> Education,
    List<ApprovedProjectResponse> Projects,
    List<ApprovedCertificationResponse> Certifications,
    List<ApprovedLanguageResponse> Languages,
    List<ApprovedLinkResponse> Links);

public record ApprovedExperienceResponse(string Company, string Position, string StartDate, string? EndDate, bool IsCurrent, string Description, string Location, List<string> BulletPoints);
public record ApprovedEducationResponse(string Institution, string Degree, string FieldOfStudy, string StartDate, string? EndDate, string? Gpa, string Location);
public record ApprovedProjectResponse(string Name, string Description, string StartDate, string? EndDate, string Url, List<string> Technologies);
public record ApprovedCertificationResponse(string Name, string Issuer, string IssueDate, string? ExpiryDate, string? CredentialId, string Url);
public record ApprovedLanguageResponse(string Language, string Proficiency);
public record ApprovedLinkResponse(string Type, string Url, string Label);

public record ProfileApprovalRequest(ApprovedProfileDataRequest ApprovedData);
public record ApprovedProfileDataRequest(
    string FirstName, string LastName, string Email, string Phone, string Location, string Summary,
    List<string> Skills,
    List<ApprovedExperienceRequest> Experiences,
    List<ApprovedEducationRequest> Education,
    List<ApprovedProjectRequest> Projects,
    List<ApprovedCertificationRequest> Certifications,
    List<ApprovedLanguageRequest> Languages,
    List<ApprovedLinkRequest> Links);

public record ApprovedExperienceRequest(string Company, string Position, string StartDate, string? EndDate, bool IsCurrent, string Description, string Location, List<string> BulletPoints);
public record ApprovedEducationRequest(string Institution, string Degree, string FieldOfStudy, string StartDate, string? EndDate, string? Gpa, string Location);
public record ApprovedProjectRequest(string Name, string Description, string StartDate, string? EndDate, string Url, List<string> Technologies);
public record ApprovedCertificationRequest(string Name, string Issuer, string IssueDate, string? ExpiryDate, string? CredentialId, string Url);
public record ApprovedLanguageRequest(string Language, string Proficiency);
public record ApprovedLinkRequest(string Type, string Url, string Label);

public record RejectProfileRequest(string Reason);