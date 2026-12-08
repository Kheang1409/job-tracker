using JobTracker.JobApplicationService.Domain.Entities;
using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using MongoDB.Bson.Serialization.Serializers;
using MongoDB.Driver;

namespace JobTracker.JobApplicationService.Infrastructure.Persistence;

internal static class JobApplicationMongoMappings
{
    private static readonly object RegistrationLock = new();
    private static bool _registered;

    internal static void Register()
    {
        lock (RegistrationLock)
        {
            if (_registered) return;
            BsonClassMap.RegisterClassMap<JobApplication>(map =>
            {
                map.AutoMap();
                map.MapIdProperty(application => application.Id)
                    .SetSerializer(new StringSerializer(BsonType.ObjectId));
            });
            _registered = true;
        }
    }

    public static async Task CreateIndexesAsync(IMongoDatabase database)
    {
        var collection = database.GetCollection<JobApplication>("JobApplications");

        var indexKeys = Builders<JobApplication>.IndexKeys;
        var indexes = new[]
        {
            new CreateIndexModel<JobApplication>(
                indexKeys.Ascending(a => a.UserId).Descending(a => a.ModifiedAt),
                new CreateIndexOptions { Name = "idx_userid_modifiedat" }),
            new CreateIndexModel<JobApplication>(
                indexKeys.Ascending(a => a.UserId).Ascending(a => a.Status),
                new CreateIndexOptions { Name = "idx_userid_status" }),
            new CreateIndexModel<JobApplication>(
                indexKeys.Ascending(a => a.UserId).Ascending(a => a.Company),
                new CreateIndexOptions { Name = "idx_userid_company" }),
            new CreateIndexModel<JobApplication>(
                indexKeys.Ascending(a => a.UserId).Ascending(a => a.AppliedOn),
                new CreateIndexOptions { Name = "idx_userid_appliedon" }),
            new CreateIndexModel<JobApplication>(
                indexKeys.Ascending(a => a.UserId)
                    .Ascending(a => a.Company)
                    .Ascending(a => a.Role)
                    .Ascending(a => a.Notes),
                new CreateIndexOptions { Name = "idx_userid_text_search" }),
        };

        await collection.Indexes.CreateManyAsync(indexes);
    }
}