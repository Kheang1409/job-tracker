using JobTracker.JobApplicationService.Endpoints;
using JobTracker.JobApplicationService.Hubs;
using JobTracker.JobDiscoveryService.Endpoints;
using JobTracker.UserService.API.Endpoints;
using Microsoft.AspNetCore.Routing;

// Type alias to disambiguate JobDiscoveryService.Endpoints.JobDiscoveryEndpoints
// from UserService.API.Endpoints.JobDiscoveryEndpoints
using JobDiscoveryServiceEndpoints = JobTracker.JobDiscoveryService.Endpoints.JobDiscoveryEndpoints;

namespace JobTracker.JobTrackerApi;

/// <summary>
/// Unified endpoint mapping for combined deployment.
/// Maps all service endpoints in a single application.
/// </summary>
public static class EndpointMappingExtensions
{
    public static IEndpointRouteBuilder MapAllServiceEndpoints(this IEndpointRouteBuilder endpoints)
    {
        // UserService endpoints
        endpoints.MapAuthenticationEndpoints();
        endpoints.MapUserEndpoints();
        endpoints.MapMasterProfileEndpoints();
        // NOTE: Skip UserService.MapJobDiscoveryEndpoints() - use JobDiscoveryService's implementation instead
        endpoints.MapTailoredDocumentsEndpoints();
        endpoints.MapAutomationSettingsEndpoints();
        endpoints.MapEmailPreferencesEndpoints();
        endpoints.MapDonationEndpoints();

        // JobApplicationService endpoints
        endpoints.MapJobApplicationEndpoints();
        endpoints.MapHub<JobApplicationsHub>("/api/job-applications-hub");

        // JobDiscoveryService endpoints (real implementation with job fetching/sync)
        JobDiscoveryServiceEndpoints.MapJobDiscoveryEndpoints(endpoints);

        return endpoints;
    }
}