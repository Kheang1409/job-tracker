using FluentValidation;
using JobTracker.JobDiscoveryService.Application.Repositories;
using JobTracker.JobDiscoveryService.Application.Services;
using JobTracker.JobDiscoveryService.Infrastructure.Repositories;
using JobTracker.JobDiscoveryService.Infrastructure.Services;
using JobTracker.SharedKernel.Behaviors;
using JobTracker.SharedKernel.Extensions;
using MediatR;
using Microsoft.Extensions.DependencyInjection;

namespace JobTracker.JobDiscoveryService.Infrastructure.Persistence;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddJobDiscoveryInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        JobDiscoveryMongoMappings.Register();
        services.AddJwtAuthentication(configuration);
        services.AddSwaggerDocumentation("Job Discovery API");
        services.AddMediatR(options => options.RegisterServicesFromAssemblyContaining<IJobPostingRepository>());
        services.AddValidatorsFromAssemblyContaining<IJobPostingRepository>();
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));
        services.AddCaching(configuration);

        services.AddMongoDb(configuration, context =>
        {
            context.AddSingleton<IJobPostingRepository, JobPostingRepository>();
            context.AddSingleton<ISavedSearchRepository, SavedSearchRepository>();
            context.AddSingleton<IJobAlertRepository, JobAlertRepository>();
            context.AddSingleton<IJobApplicationRepository, JobApplicationRepository>();
        });

        // HTTP Clients for job fetchers
        services.AddHttpClient<AdzunaJobFetcher>(client =>
        {
            client.Timeout = TimeSpan.FromSeconds(30);
            client.DefaultRequestHeaders.Add("User-Agent", "JobTracker/1.0");
        });

        services.AddHttpClient<JoobleJobFetcher>(client =>
        {
            client.Timeout = TimeSpan.FromSeconds(30);
            client.DefaultRequestHeaders.Add("User-Agent", "JobTracker/1.0");
        });

        services.AddHttpClient<RssJobFetcher>(client =>
        {
            client.Timeout = TimeSpan.FromSeconds(30);
            client.DefaultRequestHeaders.Add("User-Agent", "JobTracker/1.0");
        });

        services.AddHttpClient<HtmlScraperJobFetcher>(client =>
        {
            client.Timeout = TimeSpan.FromSeconds(30);
            client.DefaultRequestHeaders.Add("User-Agent", "Mozilla/5.0 (compatible; JobTracker/1.0)");
        });

        // Register job fetchers (MockJobFetcher removed - use real sources only)
        services.AddTransient<IJobSourceFetcher, AdzunaJobFetcher>();
        services.AddTransient<IJobSourceFetcher, JoobleJobFetcher>();
        services.AddTransient<IJobSourceFetcher, RssJobFetcher>();
        services.AddTransient<IJobSourceFetcher, HtmlScraperJobFetcher>();

        services.AddTransient<IJobFetcherService, JobFetcherService>();
        services.AddSingleton<IJobMatchingService, JobMatchingService>();
        services.AddSingleton<IUserProfileService, UserProfileService>();
        services.AddSingleton<IJobSyncService, JobSyncService>();
        services.AddSingleton<ISyncStatusService, SyncStatusService>();

        // Background services
        services.AddHostedService<JobDiscoveryIndexInitializer>();
        services.AddHostedService<JobSyncBackgroundService>();

        // Options
        services.Configure<JobFetcherOptions>(configuration.GetSection("JobFetcher"));
        services.Configure<JobSyncOptions>(configuration.GetSection("JobSync"));
        services.Configure<RssJobFetcherOptions>(configuration.GetSection("JobSources:Rss"));
        services.Configure<HtmlScraperOptions>(configuration.GetSection("JobSources:HtmlScraper"));

        return services;
    }
}