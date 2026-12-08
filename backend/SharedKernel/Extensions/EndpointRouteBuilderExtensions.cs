using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using MongoDB.Bson;
using MongoDB.Driver;

namespace JobTracker.SharedKernel.Extensions;

public static class EndpointRouteBuilderExtensions
{
    public static IEndpointRouteBuilder MapSharedHealthEndpoint(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/health", () => Results.Ok(new { Status = "Healthy", Timestamp = DateTimeOffset.UtcNow }))
            .AllowAnonymous()
            .WithName("Health");

        endpoints.MapGet("/health/ready", async (IMongoDatabase database) =>
        {
            try
            {
                await database.RunCommandAsync((Command<BsonDocument>)"{ ping: 1 }");
                return Results.Ok(new { Status = "Ready", Timestamp = DateTimeOffset.UtcNow, Database = "Connected" });
            }
            catch (Exception ex)
            {
                return Results.Problem(
                    detail: ex.Message,
                    statusCode: 503,
                    title: "Service Unavailable",
                    type: "https://tools.ietf.org/html/rfc7231#section-6.6.4");
            }
        })
        .AllowAnonymous()
        .WithName("Readiness");

        endpoints.MapGet("/health/live", () => Results.Ok(new { Status = "Alive", Timestamp = DateTimeOffset.UtcNow }))
            .AllowAnonymous()
            .WithName("Liveness");

        return endpoints;
    }
}