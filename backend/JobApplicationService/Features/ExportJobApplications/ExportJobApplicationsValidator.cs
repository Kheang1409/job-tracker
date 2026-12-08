using FluentValidation;
using JobTracker.JobApplicationService.Contracts.JobApplications;

namespace JobTracker.JobApplicationService.Application.JobApplications;

public sealed class ExportJobApplicationsValidator : AbstractValidator<ExportJobApplicationsCommand>
{
    public ExportJobApplicationsValidator()
    {
        RuleFor(x => x.UserId)
            .NotEmpty().WithMessage("User ID is required.");

        RuleFor(x => x.Format)
            .IsInEnum().WithMessage("Invalid export format.");
    }
}