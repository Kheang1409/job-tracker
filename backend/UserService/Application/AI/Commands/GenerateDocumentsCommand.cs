using JobTracker.UserService.Application.Repositories;
using JobTracker.UserService.Application.Services;
using JobTracker.UserService.Domain.Entities;
using MediatR;

namespace JobTracker.UserService.Application.AI.Commands;

public record GenerateDocumentsCommand(
    string UserId,
    string JobApplicationId,
    string MasterProfileId,
    string DocumentType, // "resume" or "cover-letter"
    string JobDescription,
    string CompanyName,
    string RoleTitle,
    string? CustomInstructions = null) : IRequest<TailoredDocumentResult>;

public record TailoredDocumentResult(
    string DocumentId,
    DocumentStatus Status,
    int Progress,
    string CurrentStep);

public record TailoredDocument(
    string Id,
    string UserId,
    string JobApplicationId,
    string MasterProfileId,
    string DocumentType,
    DocumentStatus Status,
    string Content,
    string OriginalContent,
    DateTime CreatedAt,
    DateTime? UpdatedAt,
    DateTime? GeneratedAt,
    string? Error);

public record GetDocumentQuery(
    string UserId,
    string DocumentId) : IRequest<TailoredDocument?>;

public class GenerateDocumentsCommandHandler : IRequestHandler<GenerateDocumentsCommand, TailoredDocumentResult>
{
    private readonly ITailoredResumeRepository _resumeRepository;
    private readonly ICoverLetterRepository _coverLetterRepository;
    private readonly IMasterProfileRepository _masterProfileRepository;
    private readonly IAIApplicationDocumentService _documentService;

    public GenerateDocumentsCommandHandler(
        ITailoredResumeRepository resumeRepository,
        ICoverLetterRepository coverLetterRepository,
        IMasterProfileRepository masterProfileRepository,
        IAIApplicationDocumentService documentService)
    {
        _resumeRepository = resumeRepository;
        _coverLetterRepository = coverLetterRepository;
        _masterProfileRepository = masterProfileRepository;
        _documentService = documentService;
    }

    public async Task<TailoredDocumentResult> Handle(GenerateDocumentsCommand request, CancellationToken cancellationToken)
    {
        var masterProfile = await _masterProfileRepository.GetByIdAsync(request.MasterProfileId, cancellationToken);
        if (masterProfile == null)
            throw new InvalidOperationException("Master profile not found.");

        if (masterProfile.UserId != request.UserId)
            throw new UnauthorizedAccessException("Not authorized to use this master profile.");

        if (masterProfile.Status != MasterProfileStatus.Approved || masterProfile.ApprovedData == null)
            throw new InvalidOperationException("Master profile must be approved to generate documents.");

        // Create document with initial generating status
        string documentId;
        if (request.DocumentType.Equals("resume", StringComparison.OrdinalIgnoreCase))
        {
            var resume = new TailoredResume(
                request.UserId,
                request.JobApplicationId, // Using jobApplicationId as jobId for now
                request.MasterProfileId,
                request.JobApplicationId,
                "Generating...",
                "Markdown",
                "gpt-4",
                0);

            documentId = await _resumeRepository.AddAsync(resume, cancellationToken);
        }
        else
        {
            var coverLetter = new CoverLetter(
                request.UserId,
                request.JobApplicationId,
                request.MasterProfileId,
                request.JobApplicationId,
                "Generating...",
                "Markdown",
                "gpt-4",
                0);

            documentId = await _coverLetterRepository.AddAsync(coverLetter, cancellationToken);
        }

        // Start async generation
        _ = Task.Run(async () =>
        {
            try
            {
                var approvedData = masterProfile.ApprovedData!;

                var (content, originalContent, modelUsed, tokensUsed) = await _documentService.GenerateDocumentAsync(
                    request.DocumentType,
                    approvedData,
                    request.JobDescription,
                    request.CompanyName,
                    request.RoleTitle,
                    request.CustomInstructions);

                if (request.DocumentType.Equals("resume", StringComparison.OrdinalIgnoreCase))
                {
                    var resume = await _resumeRepository.GetByIdAsync(documentId, CancellationToken.None);
                    if (resume != null)
                    {
                        resume.MarkReady(content, originalContent, modelUsed, tokensUsed);
                        await _resumeRepository.UpdateAsync(resume, CancellationToken.None);
                    }
                }
                else
                {
                    var coverLetter = await _coverLetterRepository.GetByIdAsync(documentId, CancellationToken.None);
                    if (coverLetter != null)
                    {
                        coverLetter.MarkReady(content, originalContent, modelUsed, tokensUsed);
                        await _coverLetterRepository.UpdateAsync(coverLetter, CancellationToken.None);
                    }
                }
            }
            catch (Exception ex)
            {
                // Mark as failed
                if (request.DocumentType.Equals("resume", StringComparison.OrdinalIgnoreCase))
                {
                    var resume = await _resumeRepository.GetByIdAsync(documentId, CancellationToken.None);
                    if (resume != null)
                    {
                        resume.MarkFailed(ex.Message);
                        await _resumeRepository.UpdateAsync(resume, CancellationToken.None);
                    }
                }
                else
                {
                    var coverLetter = await _coverLetterRepository.GetByIdAsync(documentId, CancellationToken.None);
                    if (coverLetter != null)
                    {
                        coverLetter.MarkFailed(ex.Message);
                        await _coverLetterRepository.UpdateAsync(coverLetter, CancellationToken.None);
                    }
                }
            }
        });

        return new TailoredDocumentResult(documentId, DocumentStatus.Generating, 0, "Initializing generation...");
    }
}

public class GetDocumentQueryHandler : IRequestHandler<GetDocumentQuery, TailoredDocument?>
{
    private readonly ITailoredResumeRepository _resumeRepository;
    private readonly ICoverLetterRepository _coverLetterRepository;

    public GetDocumentQueryHandler(ITailoredResumeRepository resumeRepository, ICoverLetterRepository coverLetterRepository)
    {
        _resumeRepository = resumeRepository;
        _coverLetterRepository = coverLetterRepository;
    }

    public async Task<TailoredDocument?> Handle(GetDocumentQuery request, CancellationToken cancellationToken)
    {
        var resume = await _resumeRepository.GetByIdAsync(request.DocumentId, cancellationToken);
        if (resume != null && resume.UserId == request.UserId)
        {
            return new TailoredDocument(
                resume.Id,
                resume.UserId,
                resume.JobApplicationId,
                resume.MasterProfileId,
                "resume",
                resume.Status,
                resume.Content,
                resume.OriginalContent,
                resume.CreatedAt,
                resume.UpdatedAt,
                resume.GeneratedAt,
                resume.Error);
        }

        var coverLetter = await _coverLetterRepository.GetByIdAsync(request.DocumentId, cancellationToken);
        if (coverLetter != null && coverLetter.UserId == request.UserId)
        {
            return new TailoredDocument(
                coverLetter.Id,
                coverLetter.UserId,
                coverLetter.JobApplicationId,
                coverLetter.MasterProfileId,
                "cover-letter",
                coverLetter.Status,
                coverLetter.Content,
                coverLetter.OriginalContent,
                coverLetter.CreatedAt,
                coverLetter.UpdatedAt,
                coverLetter.GeneratedAt,
                coverLetter.Error);
        }

        return null;
    }
}

public record GetDocumentsForApplicationQuery(
    string UserId,
    string JobApplicationId) : IRequest<List<TailoredDocument>>;

public class GetDocumentsForApplicationQueryHandler : IRequestHandler<GetDocumentsForApplicationQuery, List<TailoredDocument>>
{
    private readonly ITailoredResumeRepository _resumeRepository;
    private readonly ICoverLetterRepository _coverLetterRepository;

    public GetDocumentsForApplicationQueryHandler(ITailoredResumeRepository resumeRepository, ICoverLetterRepository coverLetterRepository)
    {
        _resumeRepository = resumeRepository;
        _coverLetterRepository = coverLetterRepository;
    }

    public async Task<List<TailoredDocument>> Handle(GetDocumentsForApplicationQuery request, CancellationToken cancellationToken)
    {
        var results = new List<TailoredDocument>();

        var resumes = await _resumeRepository.GetByJobApplicationIdAsync(request.JobApplicationId, cancellationToken);
        foreach (var resume in resumes.ToList<TailoredResume>().Where(r => r.UserId == request.UserId))
        {
            results.Add(new TailoredDocument(
                resume.Id,
                resume.UserId,
                resume.JobApplicationId,
                resume.MasterProfileId,
                "resume",
                resume.Status,
                resume.Content,
                resume.OriginalContent,
                resume.CreatedAt,
                resume.UpdatedAt,
                resume.GeneratedAt,
                resume.Error));
        }

        var coverLetters = await _coverLetterRepository.GetByJobApplicationIdAsync(request.JobApplicationId, true, cancellationToken);
        foreach (var coverLetter in System.Linq.Enumerable.ToList<CoverLetter>(coverLetters).Where(c => c.UserId == request.UserId))
        {
            results.Add(new TailoredDocument(
                coverLetter.Id,
                coverLetter.UserId,
                coverLetter.JobApplicationId,
                coverLetter.MasterProfileId,
                "cover-letter",
                coverLetter.Status,
                coverLetter.Content,
                coverLetter.OriginalContent,
                coverLetter.CreatedAt,
                coverLetter.UpdatedAt,
                coverLetter.GeneratedAt,
                coverLetter.Error));
        }

        return results;
    }
}

public record GetGenerationProgressQuery(
    string UserId,
    string DocumentId) : IRequest<GenerationProgress>;

public record GenerationProgress(
    string DocumentId,
    DocumentStatus Status,
    int Progress,
    string CurrentStep);

public class GetGenerationProgressQueryHandler : IRequestHandler<GetGenerationProgressQuery, GenerationProgress>
{
    private readonly ITailoredResumeRepository _resumeRepository;
    private readonly ICoverLetterRepository _coverLetterRepository;

    public GetGenerationProgressQueryHandler(ITailoredResumeRepository resumeRepository, ICoverLetterRepository coverLetterRepository)
    {
        _resumeRepository = resumeRepository;
        _coverLetterRepository = coverLetterRepository;
    }

    public async Task<GenerationProgress> Handle(GetGenerationProgressQuery request, CancellationToken cancellationToken)
    {
        var resume = await _resumeRepository.GetByIdAsync(request.DocumentId, cancellationToken);
        if (resume != null && resume.UserId == request.UserId)
        {
            return new GenerationProgress(resume.Id, resume.Status, resume.Progress, resume.CurrentStep);
        }

        var coverLetter = await _coverLetterRepository.GetByIdAsync(request.DocumentId, cancellationToken);
        if (coverLetter != null && coverLetter.UserId == request.UserId)
        {
            return new GenerationProgress(coverLetter.Id, coverLetter.Status, coverLetter.Progress, coverLetter.CurrentStep);
        }

        throw new InvalidOperationException("Document not found.");
    }
}

public record ApproveDocumentCommand(
    string UserId,
    string DocumentId,
    string? Feedback = null) : IRequest<TailoredDocument>;

public class ApproveDocumentCommandHandler : IRequestHandler<ApproveDocumentCommand, TailoredDocument>
{
    private readonly ITailoredResumeRepository _resumeRepository;
    private readonly ICoverLetterRepository _coverLetterRepository;

    public ApproveDocumentCommandHandler(ITailoredResumeRepository resumeRepository, ICoverLetterRepository coverLetterRepository)
    {
        _resumeRepository = resumeRepository;
        _coverLetterRepository = coverLetterRepository;
    }

    public async Task<TailoredDocument> Handle(ApproveDocumentCommand request, CancellationToken cancellationToken)
    {
        var resume = await _resumeRepository.GetByIdAsync(request.DocumentId, cancellationToken);
        if (resume != null && resume.UserId == request.UserId)
        {
            resume.Approve(request.Feedback);
            await _resumeRepository.UpdateAsync(resume, cancellationToken);
            return new TailoredDocument(
                resume.Id, resume.UserId, resume.JobApplicationId, resume.MasterProfileId,
                "resume", resume.Status, resume.Content, resume.OriginalContent,
                resume.CreatedAt, resume.UpdatedAt, resume.GeneratedAt, resume.Error);
        }

        var coverLetter = await _coverLetterRepository.GetByIdAsync(request.DocumentId, cancellationToken);
        if (coverLetter != null && coverLetter.UserId == request.UserId)
        {
            coverLetter.Approve(request.Feedback);
            await _coverLetterRepository.UpdateAsync(coverLetter, cancellationToken);
            return new TailoredDocument(
                coverLetter.Id, coverLetter.UserId, coverLetter.JobApplicationId, coverLetter.MasterProfileId,
                "cover-letter", coverLetter.Status, coverLetter.Content, coverLetter.OriginalContent,
                coverLetter.CreatedAt, coverLetter.UpdatedAt, coverLetter.GeneratedAt, coverLetter.Error);
        }

        throw new InvalidOperationException("Document not found.");
    }
}

public record RejectDocumentCommand(
    string UserId,
    string DocumentId,
    string Feedback) : IRequest<TailoredDocument>;

public class RejectDocumentCommandHandler : IRequestHandler<RejectDocumentCommand, TailoredDocument>
{
    private readonly ITailoredResumeRepository _resumeRepository;
    private readonly ICoverLetterRepository _coverLetterRepository;

    public RejectDocumentCommandHandler(ITailoredResumeRepository resumeRepository, ICoverLetterRepository coverLetterRepository)
    {
        _resumeRepository = resumeRepository;
        _coverLetterRepository = coverLetterRepository;
    }

    public async Task<TailoredDocument> Handle(RejectDocumentCommand request, CancellationToken cancellationToken)
    {
        var resume = await _resumeRepository.GetByIdAsync(request.DocumentId, cancellationToken);
        if (resume != null && resume.UserId == request.UserId)
        {
            resume.Reject(request.Feedback);
            await _resumeRepository.UpdateAsync(resume, cancellationToken);
            return new TailoredDocument(
                resume.Id, resume.UserId, resume.JobApplicationId, resume.MasterProfileId,
                "resume", resume.Status, resume.Content, resume.OriginalContent,
                resume.CreatedAt, resume.UpdatedAt, resume.GeneratedAt, resume.Error);
        }

        var coverLetter = await _coverLetterRepository.GetByIdAsync(request.DocumentId, cancellationToken);
        if (coverLetter != null && coverLetter.UserId == request.UserId)
        {
            coverLetter.Reject(request.Feedback);
            await _coverLetterRepository.UpdateAsync(coverLetter, cancellationToken);
            return new TailoredDocument(
                coverLetter.Id, coverLetter.UserId, coverLetter.JobApplicationId, coverLetter.MasterProfileId,
                "cover-letter", coverLetter.Status, coverLetter.Content, coverLetter.OriginalContent,
                coverLetter.CreatedAt, coverLetter.UpdatedAt, coverLetter.GeneratedAt, coverLetter.Error);
        }

        throw new InvalidOperationException("Document not found.");
    }
}

public record RegenerateDocumentCommand(
    string UserId,
    string DocumentId,
    string? CustomInstructions = null) : IRequest<TailoredDocumentResult>;

public class RegenerateDocumentCommandHandler : IRequestHandler<RegenerateDocumentCommand, TailoredDocumentResult>
{
    private readonly ITailoredResumeRepository _resumeRepository;
    private readonly ICoverLetterRepository _coverLetterRepository;
    private readonly IMasterProfileRepository _masterProfileRepository;
    private readonly IAIApplicationDocumentService _documentService;

    public RegenerateDocumentCommandHandler(
        ITailoredResumeRepository resumeRepository,
        ICoverLetterRepository coverLetterRepository,
        IMasterProfileRepository masterProfileRepository,
        IAIApplicationDocumentService documentService)
    {
        _resumeRepository = resumeRepository;
        _coverLetterRepository = coverLetterRepository;
        _masterProfileRepository = masterProfileRepository;
        _documentService = documentService;
    }

    public async Task<TailoredDocumentResult> Handle(RegenerateDocumentCommand request, CancellationToken cancellationToken)
    {
        var resume = await _resumeRepository.GetByIdAsync(request.DocumentId, cancellationToken);
        if (resume != null && resume.UserId == request.UserId)
        {
            var masterProfile = await _masterProfileRepository.GetByIdAsync(resume.MasterProfileId, cancellationToken);
            if (masterProfile?.ApprovedData == null)
                throw new InvalidOperationException("Master profile must be approved.");

            resume.Regenerate(request.CustomInstructions ?? string.Empty);
            await _resumeRepository.UpdateAsync(resume, cancellationToken);

            // Start async regeneration
            _ = Task.Run(async () =>
            {
                try
                {
                    var (content, originalContent, modelUsed, tokensUsed) = await _documentService.GenerateDocumentAsync(
                        "resume",
                        masterProfile.ApprovedData!,
                        "", // Would need to store job description
                        "", // Would need to store company name
                        "", // Would need to store role title
                        request.CustomInstructions);

                    resume.MarkReady(content, originalContent, modelUsed, tokensUsed);
                    await _resumeRepository.UpdateAsync(resume, CancellationToken.None);
                }
                catch (Exception ex)
                {
                    resume.MarkFailed(ex.Message);
                    await _resumeRepository.UpdateAsync(resume, CancellationToken.None);
                }
            });

            return new TailoredDocumentResult(resume.Id, resume.Status, resume.Progress, resume.CurrentStep);
        }

        var coverLetter = await _coverLetterRepository.GetByIdAsync(request.DocumentId, cancellationToken);
        if (coverLetter != null && coverLetter.UserId == request.UserId)
        {
            var masterProfile = await _masterProfileRepository.GetByIdAsync(coverLetter.MasterProfileId, cancellationToken);
            if (masterProfile?.ApprovedData == null)
                throw new InvalidOperationException("Master profile must be approved.");

            coverLetter.Regenerate(request.CustomInstructions ?? string.Empty);
            await _coverLetterRepository.UpdateAsync(coverLetter, cancellationToken);

            _ = Task.Run(async () =>
            {
                try
                {
                    var (content, originalContent, modelUsed, tokensUsed) = await _documentService.GenerateDocumentAsync(
                        "cover-letter",
                        masterProfile.ApprovedData!,
                        "", "", "",
                        request.CustomInstructions);

                    coverLetter.MarkReady(content, originalContent, modelUsed, tokensUsed);
                    await _coverLetterRepository.UpdateAsync(coverLetter, CancellationToken.None);
                }
                catch (Exception ex)
                {
                    coverLetter.MarkFailed(ex.Message);
                    await _coverLetterRepository.UpdateAsync(coverLetter, CancellationToken.None);
                }
            });

            return new TailoredDocumentResult(coverLetter.Id, coverLetter.Status, coverLetter.Progress, coverLetter.CurrentStep);
        }

        throw new InvalidOperationException("Document not found.");
    }
}

public record CompareDocumentsQuery(
    string UserId,
    string OriginalId,
    string TailoredId) : IRequest<DocumentComparison>;

public record DocumentComparison(
    string Original,
    string Tailored,
    List<DiffSegment> Additions,
    List<DiffSegment> Deletions,
    List<DiffSegment> Modifications);

public record DiffSegment(
    DiffType Type,
    string? OriginalText,
    string? NewText,
    int Position,
    string? Context);

public enum DiffType
{
    Added,
    Removed,
    Modified
}

public class CompareDocumentsQueryHandler : IRequestHandler<CompareDocumentsQuery, DocumentComparison>
{
    private readonly ITailoredResumeRepository _resumeRepository;
    private readonly ICoverLetterRepository _coverLetterRepository;

    public CompareDocumentsQueryHandler(ITailoredResumeRepository resumeRepository, ICoverLetterRepository coverLetterRepository)
    {
        _resumeRepository = resumeRepository;
        _coverLetterRepository = coverLetterRepository;
    }

    public async Task<DocumentComparison> Handle(CompareDocumentsQuery request, CancellationToken cancellationToken)
    {
        // Get original document
        var originalResume = await _resumeRepository.GetByIdAsync(request.OriginalId, cancellationToken);
        var originalCoverLetter = await _coverLetterRepository.GetByIdAsync(request.OriginalId, cancellationToken);

        var original = originalResume as object ?? originalCoverLetter as object;
        if (original == null)
            throw new InvalidOperationException("Original document not found.");

        // Extract common properties using pattern matching
        string originalContent = "";
        string originalUserId = "";
        if (originalResume != null)
        {
            originalContent = originalResume.Content;
            originalUserId = originalResume.UserId;
        }
        else if (originalCoverLetter != null)
        {
            originalContent = originalCoverLetter.Content;
            originalUserId = originalCoverLetter.UserId;
        }

        if (originalUserId != request.UserId)
            throw new InvalidOperationException("Original document not found.");

        // Get tailored document
        var tailoredResume = await _resumeRepository.GetByIdAsync(request.TailoredId, cancellationToken);
        var tailoredCoverLetter = await _coverLetterRepository.GetByIdAsync(request.TailoredId, cancellationToken);

        var tailored = tailoredResume as object ?? tailoredCoverLetter as object;
        if (tailored == null)
            throw new InvalidOperationException("Tailored document not found.");

        string tailoredContent = "";
        string tailoredUserId = "";
        if (tailoredResume != null)
        {
            tailoredContent = tailoredResume.Content;
            tailoredUserId = tailoredResume.UserId;
        }
        else if (tailoredCoverLetter != null)
        {
            tailoredContent = tailoredCoverLetter.Content;
            tailoredUserId = tailoredCoverLetter.UserId;
        }

        if (tailoredUserId != request.UserId)
            throw new InvalidOperationException("Tailored document not found.");

        // Generate diff
        var comparison = GenerateDiff(originalContent, tailoredContent);
        return comparison;
    }

    private DocumentComparison GenerateDiff(string original, string tailored)
    {
        // Simple line-by-line diff
        var origLines = original.Split('\n');
        var tailoredLines = tailored.Split('\n');
        var additions = new List<DiffSegment>();
        var deletions = new List<DiffSegment>();
        var modifications = new List<DiffSegment>();

        for (int i = 0; i < tailoredLines.Length; i++)
        {
            var line = tailoredLines[i];
            if (i >= origLines.Length)
            {
                additions.Add(new DiffSegment(DiffType.Added, null, line, i, null));
            }
            else if (line != origLines[i])
            {
                modifications.Add(new DiffSegment(DiffType.Modified, origLines[i], line, i, null));
            }
        }

        for (int i = 0; i < origLines.Length; i++)
        {
            var line = origLines[i];
            if (i >= tailoredLines.Length)
            {
                deletions.Add(new DiffSegment(DiffType.Removed, line, null, i, null));
            }
        }

        return new DocumentComparison(original, tailored, additions, deletions, modifications);
    }
}

public record DeleteDocumentCommand(
    string UserId,
    string DocumentId) : IRequest;

public class DeleteDocumentCommandHandler : IRequestHandler<DeleteDocumentCommand>
{
    private readonly ITailoredResumeRepository _resumeRepository;
    private readonly ICoverLetterRepository _coverLetterRepository;

    public DeleteDocumentCommandHandler(ITailoredResumeRepository resumeRepository, ICoverLetterRepository coverLetterRepository)
    {
        _resumeRepository = resumeRepository;
        _coverLetterRepository = coverLetterRepository;
    }

    public async Task Handle(DeleteDocumentCommand request, CancellationToken cancellationToken)
    {
        var resume = await _resumeRepository.GetByIdAsync(request.DocumentId, cancellationToken);
        if (resume != null && resume.UserId == request.UserId)
        {
            // Note: No delete method in interface, would need to add
            return;
        }

        var coverLetter = await _coverLetterRepository.GetByIdAsync(request.DocumentId, cancellationToken);
        if (coverLetter != null && coverLetter.UserId == request.UserId)
        {
            // Note: No delete method in interface, would need to add
            return;
        }

        throw new InvalidOperationException("Document not found.");
    }
}