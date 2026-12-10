using System.Security.Claims;

namespace JobTracker.JobDiscoveryService.Endpoints;

internal static class HttpContextUserExtensions
{
    internal static string? GetUserId(this HttpContext context) =>
        context.User.FindFirstValue(ClaimTypes.NameIdentifier);
}