using JobTracker.JobDiscoveryService.Domain.Entities;
using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using MongoDB.Bson.Serialization.Attributes;
using MongoDB.Bson.Serialization.IdGenerators;
using MongoDB.Bson.Serialization.Serializers;
using MongoDB.Driver;

namespace JobTracker.JobDiscoveryService.Infrastructure.Persistence;

public static class JobDiscoveryMongoMappings
{
    public static void Register()
    {
        if (BsonClassMap.IsClassMapRegistered(typeof(JobPosting)))
            return;

        BsonClassMap.RegisterClassMap<JobPosting>(cm =>
        {
            cm.AutoMap();
            cm.MapIdProperty(c => c.Id)
                .SetIdGenerator(StringObjectIdGenerator.Instance)
                .SetSerializer(new StringSerializer(BsonType.ObjectId));
            cm.MapProperty(c => c.JobTypes)
                .SetSerializer(new ArraySerializer<JobType>(new EnumSerializer<JobType>(BsonType.String)));
            cm.MapProperty(c => c.ExperienceLevel)
                .SetSerializer(new EnumSerializer<ExperienceLevel>(BsonType.String));
            cm.MapProperty(c => c.Status)
                .SetSerializer(new EnumSerializer<JobStatus>(BsonType.String));
            cm.SetIgnoreExtraElements(true);
        });

        BsonClassMap.RegisterClassMap<SavedSearch>(cm =>
        {
            cm.AutoMap();
            cm.MapIdProperty(c => c.Id)
                .SetIdGenerator(StringObjectIdGenerator.Instance)
                .SetSerializer(new StringSerializer(BsonType.ObjectId));
            cm.SetIgnoreExtraElements(true);
        });

        BsonClassMap.RegisterClassMap<JobAlert>(cm =>
        {
            cm.AutoMap();
            cm.MapIdProperty(c => c.Id)
                .SetIdGenerator(StringObjectIdGenerator.Instance)
                .SetSerializer(new StringSerializer(BsonType.ObjectId));
            cm.SetIgnoreExtraElements(true);
        });

        BsonClassMap.RegisterClassMap<UserProfile>(cm =>
        {
            cm.AutoMap();
            cm.MapIdProperty(c => c.UserId);
            cm.MapProperty(c => c.ExperienceLevel)
                .SetSerializer(new EnumSerializer<ExperienceLevel>(BsonType.String));
            cm.MapProperty(c => c.PreferredJobTypes)
                .SetSerializer(new ArraySerializer<JobType>(new EnumSerializer<JobType>(BsonType.String)));
            cm.SetIgnoreExtraElements(true);
        });
    }
}

public sealed class JobDiscoveryIndexInitializer : IHostedService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<JobDiscoveryIndexInitializer> _logger;

    public JobDiscoveryIndexInitializer(IServiceProvider serviceProvider, ILogger<JobDiscoveryIndexInitializer> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    public async Task StartAsync(CancellationToken ct)
    {
        using var scope = _serviceProvider.CreateScope();
        var database = scope.ServiceProvider.GetRequiredService<IMongoDatabase>();
        _logger.LogInformation("MongoDB database resolved: {DatabaseName}", database.DatabaseNamespace.DatabaseName);

        var models = GetJobPostingIndexModels();

        for (int i = 0; i < models.Length; i++)
        {
            var model = models[i];
            var indexName = model.Options?.Name ?? $"index_{i}";
            try
            {
                var collection = database.GetCollection<JobPosting>("job_postings");
                _logger.LogInformation("Creating index {Index} ({Name}) on collection {CollectionName}", i, indexName, collection.CollectionNamespace.CollectionName);
                await collection.Indexes.CreateOneAsync(model, cancellationToken: ct);
                _logger.LogInformation("Created index: {Name}", indexName);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to create index {Index} ({Name}): {Message}", i, indexName, ex.Message);
            }
        }

        // Create indexes for other collections
        await CreateSavedSearchIndexes(database, ct);
        await CreateJobAlertIndexes(database, ct);
        await CreateUserProfileIndexes(database, ct);
    }

    private static CreateIndexModel<JobPosting>[] GetJobPostingIndexModels()
    {
        return
        [
            new(Builders<JobPosting>.IndexKeys.Text(j => j.Title).Text(j => j.Company).Text(j => j.Description).Text(j => j.Location)),
            new(Builders<JobPosting>.IndexKeys.Ascending(j => j.Status)),
            new(Builders<JobPosting>.IndexKeys.Ascending(j => j.Source).Ascending(j => j.ExternalId)),
            new(Builders<JobPosting>.IndexKeys.Descending(j => j.PostedDate)),
            new(Builders<JobPosting>.IndexKeys.Ascending(j => j.IsRemote)),
            new(Builders<JobPosting>.IndexKeys.Ascending(j => j.ExperienceLevel)),
            new(Builders<JobPosting>.IndexKeys.Ascending(j => j.JobTypes)),
            new(Builders<JobPosting>.IndexKeys.Descending(j => j.MatchingScore)),
            new(Builders<JobPosting>.IndexKeys.Ascending(j => j.CreatedAt))
        ];
    }

    public Task StopAsync(CancellationToken ct) => Task.CompletedTask;

    private static async Task CreateSavedSearchIndexes(IMongoDatabase database, CancellationToken ct)
    {
        var collection = database.GetCollection<SavedSearch>("saved_searches");
        var models = new[]
        {
            new CreateIndexModel<SavedSearch>(Builders<SavedSearch>.IndexKeys.Ascending(s => s.UserId)),
            new CreateIndexModel<SavedSearch>(Builders<SavedSearch>.IndexKeys.Descending(s => s.CreatedAt))
        };

        foreach (var model in models)
        {
            try { await collection.Indexes.CreateOneAsync(model, cancellationToken: ct); }
            catch { }
        }
    }

    private static async Task CreateJobAlertIndexes(IMongoDatabase database, CancellationToken ct)
    {
        var collection = database.GetCollection<JobAlert>("job_alerts");
        var models = new[]
        {
            new CreateIndexModel<JobAlert>(Builders<JobAlert>.IndexKeys.Ascending(a => a.SearchId)),
            new CreateIndexModel<JobAlert>(Builders<JobAlert>.IndexKeys.Descending(a => a.SentAt)),
            new CreateIndexModel<JobAlert>(Builders<JobAlert>.IndexKeys.Ascending(a => a.Read))
        };

        foreach (var model in models)
        {
            try { await collection.Indexes.CreateOneAsync(model, cancellationToken: ct); }
            catch { }
        }
    }

    private static async Task CreateUserProfileIndexes(IMongoDatabase database, CancellationToken ct)
    {
        var collection = database.GetCollection<UserProfile>("user_profiles");
        var model = new CreateIndexModel<UserProfile>(Builders<UserProfile>.IndexKeys.Ascending(p => p.UserId));

        try { await collection.Indexes.CreateOneAsync(model, cancellationToken: ct); }
        catch { }
    }
}

// UserProfile for index initializer
public sealed class UserProfile
{
    public string UserId { get; set; } = string.Empty;
    public string[] Skills { get; set; } = [];
    public ExperienceLevel ExperienceLevel { get; set; }
    public string? PreferredLocation { get; set; }
    public bool RemotePreference { get; set; }
    public JobType[] PreferredJobTypes { get; set; } = [];
    public decimal? SalaryExpectationMin { get; set; }
    public decimal? SalaryExpectationMax { get; set; }
    public string[] Keywords { get; set; } = [];
}