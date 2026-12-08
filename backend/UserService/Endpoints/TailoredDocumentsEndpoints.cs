using JobTracker.UserService.Application.AI.Commands;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace JobTracker.UserService.API.Endpoints;

public static class TailoredDocumentsEndpoints
{
    public static IEndpointRouteBuilder MapTailoredDocumentsEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var tailoredDocs = endpoints.MapGroup("/api/tailored-documents").RequireAuthorization();

        tailoredDocs.MapPost("/generate", GenerateDocument)
            .Produces<TailoredDocumentResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status401Unauthorized);

        tailoredDocs.MapGet("/{documentId}", GetDocument)
            .Produces<TailoredDocumentResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status401Unauthorized);

        tailoredDocs.MapGet("/application/{jobApplicationId}", GetDocumentsForApplication)
            .Produces<List<TailoredDocumentResponse>>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status401Unauthorized);

        tailoredDocs.MapGet("/{documentId}/progress", GetGenerationProgress)
            .Produces<GenerationProgressResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status401Unauthorized);

        tailoredDocs.MapPost("/{documentId}/approve", ApproveDocument)
            .Produces<TailoredDocumentResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status401Unauthorized);

        tailoredDocs.MapPost("/{documentId}/reject", RejectDocument)
            .Produces<TailoredDocumentResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status401Unauthorized);

        tailoredDocs.MapGet("/compare", CompareDocuments)
            .Produces<DocumentComparisonResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status401Unauthorized);

        tailoredDocs.MapPost("/{documentId}/regenerate", RegenerateDocument)
            .Produces<TailoredDocumentResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status401Unauthorized);

        tailoredDocs.MapDelete("/{documentId}", DeleteDocument)
            .Produces(StatusCodes.Status204NoContent)
            .Produces(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status401Unauthorized);

        return endpoints;
    }

    private static async Task<Results<Ok<TailoredDocumentResponse>, BadRequest<string>, UnauthorizedHttpResult>> GenerateDocument(
        HttpContext context,
        IMediator mediator,
        [FromBody] GenerateDocumentRequest request)
    {
        var userId = context.GetUserId();

        if (string.IsNullOrWhiteSpace(request.JobApplicationId))
            return TypedResults.BadRequest("Job application ID is required.");
        if (string.IsNullOrWhiteSpace(request.MasterProfileId))
            return TypedResults.BadRequest("Master profile ID is required.");
        if (string.IsNullOrWhiteSpace(request.DocumentType) ||
            (!request.DocumentType.Equals("resume", StringComparison.OrdinalIgnoreCase) &&
             !request.DocumentType.Equals("cover-letter", StringComparison.OrdinalIgnoreCase)))
            return TypedResults.BadRequest("Document type must be 'resume' or 'cover-letter'.");
        if (string.IsNullOrWhiteSpace(request.JobDescription))
            return TypedResults.BadRequest("Job description is required.");
        if (string.IsNullOrWhiteSpace(request.CompanyName))
            return TypedResults.BadRequest("Company name is required.");
        if (string.IsNullOrWhiteSpace(request.RoleTitle))
            return TypedResults.BadRequest("Role title is required.");

        var command = new GenerateDocumentsCommand(
            userId, request.JobApplicationId, request.MasterProfileId,
            request.DocumentType, request.JobDescription, request.CompanyName, request.RoleTitle, request.CustomInstructions);

        var result = await mediator.Send(command);

        var response = new TailoredDocumentResponse(
            result.DocumentId, userId, request.JobApplicationId, request.MasterProfileId,
            request.DocumentType, result.Status.ToString(), null, null,
            DateTime.UtcNow, null, null, null);

        return TypedResults.Ok(response);
    }

    private static async Task<Results<Ok<TailoredDocumentResponse>, NotFound, UnauthorizedHttpResult>> GetDocument(
        string documentId,
        HttpContext context,
        IMediator mediator)
    {
        var userId = context.GetUserId();
        var document = await mediator.Send(new GetDocumentQuery(userId, documentId));

        if (document == null)
            return TypedResults.NotFound();

        var response = new TailoredDocumentResponse(
            document.Id, document.UserId, document.JobApplicationId, document.MasterProfileId,
            document.DocumentType, document.Status.ToString(), document.Content, document.OriginalContent,
            document.CreatedAt, document.UpdatedAt, document.GeneratedAt, document.Error);

        return TypedResults.Ok(response);
    }

    private static async Task<Results<Ok<List<TailoredDocumentResponse>>, UnauthorizedHttpResult>> GetDocumentsForApplication(
        string jobApplicationId,
        HttpContext context,
        IMediator mediator)
    {
        var userId = context.GetUserId();
        var documents = await mediator.Send(new GetDocumentsForApplicationQuery(userId, jobApplicationId));

        var response = documents.Select(d => new TailoredDocumentResponse(
            d.Id, d.UserId, d.JobApplicationId, d.MasterProfileId,
            d.DocumentType, d.Status.ToString(), d.Content, d.OriginalContent,
            d.CreatedAt, d.UpdatedAt, d.GeneratedAt, d.Error)).ToList();

        return TypedResults.Ok(response);
    }

    private static async Task<Results<Ok<GenerationProgressResponse>, NotFound, UnauthorizedHttpResult>> GetGenerationProgress(
        string documentId,
        HttpContext context,
        IMediator mediator)
    {
        var userId = context.GetUserId();
        var progress = await mediator.Send(new GetGenerationProgressQuery(userId, documentId));

        var response = new GenerationProgressResponse(progress.DocumentId, progress.Status.ToString(), progress.Progress, progress.CurrentStep);
        return TypedResults.Ok(response);
    }

    private static async Task<Results<Ok<TailoredDocumentResponse>, BadRequest<string>, NotFound, UnauthorizedHttpResult>> ApproveDocument(
        string documentId,
        HttpContext context,
        IMediator mediator,
        [FromBody] ApproveDocumentRequest request)
    {
        var userId = context.GetUserId();

        var command = new ApproveDocumentCommand(userId, documentId, request.Feedback);

        try
        {
            var document = await mediator.Send(command);
            var response = new TailoredDocumentResponse(
                document.Id, document.UserId, document.JobApplicationId, document.MasterProfileId,
                document.DocumentType, document.Status.ToString(), document.Content, document.OriginalContent,
                document.CreatedAt, document.UpdatedAt, document.GeneratedAt, document.Error);

            return TypedResults.Ok(response);
        }
        catch (InvalidOperationException)
        {
            return TypedResults.NotFound();
        }
        catch (UnauthorizedAccessException)
        {
            return TypedResults.NotFound();
        }
    }

    private static async Task<Results<Ok<TailoredDocumentResponse>, BadRequest<string>, NotFound, UnauthorizedHttpResult>> RejectDocument(
        string documentId,
        HttpContext context,
        IMediator mediator,
        [FromBody] RejectDocumentRequest request)
    {
        var userId = context.GetUserId();

        if (string.IsNullOrWhiteSpace(request.Feedback))
            return TypedResults.BadRequest("Feedback is required for rejection.");

        var command = new RejectDocumentCommand(userId, documentId, request.Feedback);

        try
        {
            var document = await mediator.Send(command);
            var response = new TailoredDocumentResponse(
                document.Id, document.UserId, document.JobApplicationId, document.MasterProfileId,
                document.DocumentType, document.Status.ToString(), document.Content, document.OriginalContent,
                document.CreatedAt, document.UpdatedAt, document.GeneratedAt, document.Error);

            return TypedResults.Ok(response);
        }
        catch (InvalidOperationException)
        {
            return TypedResults.NotFound();
        }
        catch (UnauthorizedAccessException)
        {
            return TypedResults.NotFound();
        }
    }

    private static async Task<Results<Ok<DocumentComparisonResponse>, NotFound, UnauthorizedHttpResult>> CompareDocuments(
        HttpContext context,
        IMediator mediator,
        [FromQuery] string originalId,
        [FromQuery] string tailoredId)
    {
        var userId = context.GetUserId();
        var comparison = await mediator.Send(new CompareDocumentsQuery(userId, originalId, tailoredId));

        var response = new DocumentComparisonResponse(
            comparison.Original, comparison.Tailored,
            comparison.Additions.Select(d => new DiffSegmentResponse(d.Type.ToString(), d.OriginalText, d.NewText, d.Position, d.Context)).ToList(),
            comparison.Deletions.Select(d => new DiffSegmentResponse(d.Type.ToString(), d.OriginalText, d.NewText, d.Position, d.Context)).ToList(),
            comparison.Modifications.Select(d => new DiffSegmentResponse(d.Type.ToString(), d.OriginalText, d.NewText, d.Position, d.Context)).ToList()
        );

        return TypedResults.Ok(response);
    }

    private static async Task<Results<Ok<TailoredDocumentResponse>, NotFound, UnauthorizedHttpResult>> RegenerateDocument(
        string documentId,
        HttpContext context,
        IMediator mediator,
        [FromBody] RegenerateDocumentRequest request)
    {
        var userId = context.GetUserId();

        var command = new RegenerateDocumentCommand(userId, documentId, request.CustomInstructions);
        var result = await mediator.Send(command);

        var response = new TailoredDocumentResponse(
            result.DocumentId, userId, "", "", "",
            result.Status.ToString(), null, null,
            DateTime.UtcNow, null, null, null);

        return TypedResults.Ok(response);
    }

    private static async Task<Results<NoContent, NotFound, UnauthorizedHttpResult>> DeleteDocument(
        string documentId,
        HttpContext context,
        IMediator mediator)
    {
        var userId = context.GetUserId();

        try
        {
            await mediator.Send(new DeleteDocumentCommand(userId, documentId));
            return TypedResults.NoContent();
        }
        catch (InvalidOperationException)
        {
            return TypedResults.NotFound();
        }
        catch (UnauthorizedAccessException)
        {
            return TypedResults.NotFound();
        }
    }
}

// Contracts
public record GenerateDocumentRequest(
    string JobApplicationId, string MasterProfileId, string DocumentType,
    string JobDescription, string CompanyName, string RoleTitle, string? CustomInstructions);

public record TailoredDocumentResponse(
    string Id, string UserId, string JobApplicationId, string MasterProfileId,
    string DocumentType, string Status, string? Content, string? OriginalContent,
    DateTime CreatedAt, DateTime? UpdatedAt, DateTime? GeneratedAt, string? Error);

public record GenerationProgressResponse(string DocumentId, string Status, int Progress, string CurrentStep);

public record ApproveDocumentRequest(string? Feedback);
public record RejectDocumentRequest(string Feedback);
public record RegenerateDocumentRequest(string? CustomInstructions);

public record DocumentComparisonResponse(
    string Original, string Tailored,
    List<DiffSegmentResponse> Additions,
    List<DiffSegmentResponse> Deletions,
    List<DiffSegmentResponse> Modifications);

public record DiffSegmentResponse(string Type, string? OriginalText, string? NewText, int Position, string? Context);