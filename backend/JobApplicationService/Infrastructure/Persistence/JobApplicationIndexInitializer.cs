using MongoDB.Driver;

namespace JobTracker.JobApplicationService.Infrastructure.Persistence;

internal sealed class JobApplicationIndexInitializer(IMongoDatabase database) : IHostedService
{
    public Task StartAsync(CancellationToken cancellationToken) =>
        JobApplicationMongoMappings.CreateIndexesAsync(database);

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}