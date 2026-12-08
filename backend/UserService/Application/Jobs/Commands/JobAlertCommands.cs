using JobTracker.UserService.Application.Jobs.Queries;
using JobTracker.UserService.Application.Repositories;
using JobTracker.UserService.Domain.Entities;
using MediatR;

namespace JobTracker.UserService.Application.Jobs.Commands;

public record GetJobAlertsQuery(
    string UserId,
    bool UnreadOnly = false) : IRequest<List<JobAlert>>;

public record JobAlert(
    string Id,
    string SearchId,
    string JobId,
    string JobTitle,
    string Company,
    DateTime SentAt,
    bool Read);

public class GetJobAlertsQueryHandler : IRequestHandler<GetJobAlertsQuery, List<JobAlert>>
{
    private readonly IJobAlertRepository _jobAlertRepository;

    public GetJobAlertsQueryHandler(IJobAlertRepository jobAlertRepository)
    {
        _jobAlertRepository = jobAlertRepository;
    }

    public async Task<List<JobAlert>> Handle(GetJobAlertsQuery request, CancellationToken cancellationToken)
    {
        var alerts = await _jobAlertRepository.GetByUserIdAsync(request.UserId, request.UnreadOnly, cancellationToken);
        return alerts.Select(a => new JobAlert(a.Id, a.SearchId, a.JobId, a.JobTitle, a.Company, a.SentAt, a.Read)).ToList();
    }
}

public record MarkAlertAsReadCommand(
    string UserId,
    string Id) : IRequest;

public class MarkAlertAsReadCommandHandler : IRequestHandler<MarkAlertAsReadCommand>
{
    private readonly IJobAlertRepository _jobAlertRepository;

    public MarkAlertAsReadCommandHandler(IJobAlertRepository jobAlertRepository)
    {
        _jobAlertRepository = jobAlertRepository;
    }

    public async Task Handle(MarkAlertAsReadCommand request, CancellationToken cancellationToken)
    {
        var alert = await _jobAlertRepository.GetByIdAsync(request.Id, cancellationToken);

        if (alert == null)
            throw new InvalidOperationException("Alert not found.");

        if (alert.UserId != request.UserId)
            throw new UnauthorizedAccessException("Not authorized to update this alert.");

        alert.MarkAsRead();
        await _jobAlertRepository.UpdateAsync(alert, cancellationToken);
    }
}

public record DismissAlertCommand(
    string UserId,
    string Id) : IRequest;

public class DismissAlertCommandHandler : IRequestHandler<DismissAlertCommand>
{
    private readonly IJobAlertRepository _jobAlertRepository;

    public DismissAlertCommandHandler(IJobAlertRepository jobAlertRepository)
    {
        _jobAlertRepository = jobAlertRepository;
    }

    public async Task Handle(DismissAlertCommand request, CancellationToken cancellationToken)
    {
        var alert = await _jobAlertRepository.GetByIdAsync(request.Id, cancellationToken);

        if (alert == null)
            throw new InvalidOperationException("Alert not found.");

        if (alert.UserId != request.UserId)
            throw new UnauthorizedAccessException("Not authorized to dismiss this alert.");

        await _jobAlertRepository.DeleteAsync(request.Id, cancellationToken);
    }
}

public record CaptureJobFromExtensionCommand(
    string UserId,
    string Company,
    string Title,
    string? Location,
    bool IsRemote,
    List<string> JobType,
    string ExperienceLevel,
    decimal? SalaryMin,
    decimal? SalaryMax,
    string SalaryCurrency,
    string Description,
    List<string> Requirements,
    List<string> Benefits,
    DateTime? PostedDate,
    string Source,
    string SourceUrl,
    string? CompanyLogo,
    string? CompanyDescription,
    string? CompanySize,
    string? CompanyIndustry,
    List<string> Skills) : IRequest<JobSearchResult>;

public class CaptureJobFromExtensionCommandHandler : IRequestHandler<CaptureJobFromExtensionCommand, JobSearchResult>
{
    private readonly IJobRepository _jobRepository;
    private readonly IMasterProfileRepository _masterProfileRepository;

    public CaptureJobFromExtensionCommandHandler(
        IJobRepository jobRepository,
        IMasterProfileRepository masterProfileRepository)
    {
        _jobRepository = jobRepository;
        _masterProfileRepository = masterProfileRepository;
    }

    public async Task<JobSearchResult> Handle(CaptureJobFromExtensionCommand request, CancellationToken cancellationToken)
    {
        // Check for duplicate
        var existingJob = await _jobRepository.CheckDuplicateAsync(
            request.UserId, request.Company, request.Title, request.Location, cancellationToken);

        DuplicateClassification classification = DuplicateClassification.Unique;
        string? duplicateOfJobId = null;

        if (existingJob != null)
        {
            classification = DuplicateClassification.ConfirmedDuplicate;
            duplicateOfJobId = existingJob.Id;
        }

        var job = new Job(
            request.UserId,
            request.Company,
            request.Title,
            request.Location,
            request.IsRemote,
            request.JobType,
            request.ExperienceLevel,
            request.SalaryMin,
            request.SalaryMax,
            request.SalaryCurrency,
            request.Description,
            request.Requirements,
            request.Benefits,
            request.PostedDate,
            request.Source,
            request.SourceUrl,
            request.CompanyLogo ?? string.Empty,
            request.CompanyDescription ?? string.Empty,
            request.CompanySize ?? string.Empty,
            request.CompanyIndustry ?? string.Empty,
            request.Skills);

        job.SetDuplicateClassification(classification, duplicateOfJobId);
        await _jobRepository.AddAsync(job, cancellationToken);

        // Calculate matching score if master profile exists
        var masterProfile = await _masterProfileRepository.GetByUserIdAsync(request.UserId, cancellationToken);
        if (masterProfile?.ApprovedData != null)
        {
            var userSkills = masterProfile.ApprovedData.Skills.Select(s => s.ToLowerInvariant()).ToHashSet();
            var jobSkills = job.Skills.Select(s => s.ToLowerInvariant()).ToHashSet();

            var matchedSkills = jobSkills.Intersect(userSkills).ToList();
            var missingSkills = jobSkills.Except(userSkills).ToList();

            var score = jobSkills.Count > 0
                ? (int)Math.Round((double)matchedSkills.Count / jobSkills.Count * 100)
                : 0;

            job.UpdateMatchingResult(score, matchedSkills, missingSkills, masterProfile.Id);
            await _jobRepository.UpdateAsync(job, cancellationToken);
        }

        return new JobSearchResult(
            job.Id,
            job.Title,
            job.Company,
            job.CompanyLogo,
            job.Location ?? string.Empty,
            job.IsRemote,
            job.JobType,
            job.ExperienceLevel,
            job.SalaryMin,
            job.SalaryMax,
            job.SalaryCurrency,
            job.Description,
            job.Requirements,
            job.Benefits,
            job.PostedDate,
            job.Source,
            job.SourceUrl,
            job.MatchingScore,
            job.DuplicateClassification,
            job.DuplicateOfJobId);
    }
}