using FluentValidation;
using JobTracker.SharedKernel.Behaviors;
using JobTracker.SharedKernel.Extensions;
using JobTracker.UserService.Application.Auths.Commands.ForgotPassword;
using JobTracker.UserService.Application.Repositories;
using JobTracker.UserService.Application.Services;
using JobTracker.UserService.Infrastructure.Repositories;
using JobTracker.UserService.Infrastructure.Services;
using MediatR;

namespace JobTracker.UserService.Infrastructure.Extensions;

public static class ApplicationServiceCollectionExtensions
{
    public static IServiceCollection AddApplicationServices(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddMediatR(cfg =>
            cfg.RegisterServicesFromAssemblyContaining<ForgotPasswordCommand>());
        services.AddValidatorsFromAssemblyContaining<ForgotPasswordCommand>();
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));
        services.AddScoped<IJwtService, JwtService>();

        // Repositories
        services.AddScoped<IMasterProfileRepository, MasterProfileRepository>();
        services.AddScoped<IJobRepository, JobRepository>();
        services.AddScoped<ITailoredResumeRepository, TailoredResumeRepository>();
        services.AddScoped<ICoverLetterRepository, CoverLetterRepository>();
        services.AddScoped<ISavedSearchRepository, SavedSearchRepository>();
        services.AddScoped<IJobAlertRepository, JobAlertRepository>();
        services.AddScoped<IUserAutomationSettingsRepository, UserAutomationSettingsRepository>();
        services.AddScoped<IEmailDeliveryPreferencesRepository, EmailDeliveryPreferencesRepository>();
        services.AddScoped<IDonationRepository, DonationRepository>();

        // AI Services
        services.AddScoped<IAIResumeExtractionService, AIResumeExtractionService>();
        services.AddScoped<IAIApplicationDocumentService, AIApplicationDocumentService>();

        services.AddCaching(configuration);

        return services;
    }
}