using MongoDB.Driver;

namespace JobTracker.UserService.Infrastructure.Persistence;

internal sealed class MongoIndexInitializer(IMongoDatabase database) : IHostedService
{
    public Task StartAsync(CancellationToken cancellationToken) =>
        MongoMappings.CreateIndexesAsync(database);

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}