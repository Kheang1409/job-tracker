using JobTracker.UserService.Domain.Entities;
using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using MongoDB.Bson.Serialization.Serializers;
using MongoDB.Driver;
using JobTracker.UserService.Application.Services;

namespace JobTracker.UserService.Infrastructure.Persistence;

internal static class MongoMappings
{
    private static readonly object RegistrationLock = new();
    private static bool _registered;

    public static void Register()
    {
        lock (RegistrationLock)
        {
            if (_registered)
                return;

            BsonClassMap.RegisterClassMap<User>(map =>
            {
                map.AutoMap();
                map.MapIdProperty(user => user.Id).SetSerializer(new StringSerializer(BsonType.ObjectId));
                map.MapField("_skills").SetElementName("Skills");
                map.MapField("_experiences").SetElementName("Experiences");
                map.MapField("_projects").SetElementName("Projects");
                map.UnmapProperty(user => user.Skills);
                map.UnmapProperty(user => user.Experiences);
                map.UnmapProperty(user => user.Projects);
                map.UnmapProperty(user => user.EmailVerificationDeliveryToken);
            });

            BsonClassMap.RegisterClassMap<EmailOutboxMessage>(map =>
            {
                map.AutoMap();
                map.UnmapProperty(message => message.Token);
            });

            BsonClassMap.RegisterClassMap<MasterProfile>(map =>
            {
                map.AutoMap();
                map.MapIdProperty(mp => mp.Id).SetSerializer(new StringSerializer(BsonType.ObjectId));
                map.MapField(mp => mp.OriginalResumeContent).SetElementName("OriginalResumeContent");
            });

            BsonClassMap.RegisterClassMap<Job>(map =>
            {
                map.AutoMap();
                map.MapIdProperty(j => j.Id).SetSerializer(new StringSerializer(BsonType.ObjectId));
            });

            BsonClassMap.RegisterClassMap<TailoredResume>(map =>
            {
                map.AutoMap();
                map.MapIdProperty(r => r.Id).SetSerializer(new StringSerializer(BsonType.ObjectId));
            });

            BsonClassMap.RegisterClassMap<CoverLetter>(map =>
            {
                map.AutoMap();
                map.MapIdProperty(c => c.Id).SetSerializer(new StringSerializer(BsonType.ObjectId));
            });

            BsonClassMap.RegisterClassMap<SavedSearch>(map =>
            {
                map.AutoMap();
                map.MapIdProperty(s => s.Id).SetSerializer(new StringSerializer(BsonType.ObjectId));
            });

            BsonClassMap.RegisterClassMap<JobAlert>(map =>
            {
                map.AutoMap();
                map.MapIdProperty(a => a.Id).SetSerializer(new StringSerializer(BsonType.ObjectId));
            });

            BsonClassMap.RegisterClassMap<UserAutomationSettings>(map =>
            {
                map.AutoMap();
                map.MapIdProperty(s => s.Id).SetSerializer(new StringSerializer(BsonType.ObjectId));
            });

            BsonClassMap.RegisterClassMap<EmailDeliveryPreferences>(map =>
            {
                map.AutoMap();
                map.MapIdProperty(p => p.Id).SetSerializer(new StringSerializer(BsonType.ObjectId));
            });

            BsonClassMap.RegisterClassMap<Donation>(map =>
            {
                map.AutoMap();
                map.MapIdProperty(d => d.Id).SetSerializer(new StringSerializer(BsonType.ObjectId));
            });

            _registered = true;
        }
    }

    public static async Task CreateIndexesAsync(IMongoDatabase database)
    {
        var users = database.GetCollection<User>("Users");
        var outbox = database.GetCollection<EmailOutboxMessage>("EmailOutbox");
        var masterProfiles = database.GetCollection<MasterProfile>("MasterProfiles");
        var jobs = database.GetCollection<Job>("Jobs");
        var tailoredResumes = database.GetCollection<TailoredResume>("TailoredResumes");
        var coverLetters = database.GetCollection<CoverLetter>("CoverLetters");
        var savedSearches = database.GetCollection<SavedSearch>("SavedSearches");
        var jobAlerts = database.GetCollection<JobAlert>("JobAlerts");
        var automationSettings = database.GetCollection<UserAutomationSettings>("UserAutomationSettings");
        var emailPreferences = database.GetCollection<EmailDeliveryPreferences>("EmailDeliveryPreferences");
        var donations = database.GetCollection<Donation>("Donations");

        var userIndexKeys = Builders<User>.IndexKeys;
        var userIndexes = new[]
        {
            new CreateIndexModel<User>(
                userIndexKeys.Ascending(u => u.Email),
                new CreateIndexOptions { Name = "idx_email", Unique = true }),
            new CreateIndexModel<User>(
                userIndexKeys.Ascending(u => u.Username),
                new CreateIndexOptions { Name = "idx_username", Unique = true }),
            new CreateIndexModel<User>(
                userIndexKeys.Ascending(u => u.FirstName).Ascending(u => u.LastName),
                new CreateIndexOptions { Name = "idx_name" }),
        };

        var outboxIndexKeys = Builders<EmailOutboxMessage>.IndexKeys;
        var outboxIndexes = new[]
        {
            new CreateIndexModel<EmailOutboxMessage>(
                outboxIndexKeys.Ascending(m => m.NextAttemptAt).Ascending(m => m.CreatedAt),
                new CreateIndexOptions { Name = "idx_outbox_processing" }),
            new CreateIndexModel<EmailOutboxMessage>(
                outboxIndexKeys.Ascending(m => m.Type).Ascending(m => m.CreatedAt),
                new CreateIndexOptions { Name = "idx_outbox_type" }),
        };

        var masterProfileIndexKeys = Builders<MasterProfile>.IndexKeys;
        var masterProfileIndexes = new[]
        {
            new CreateIndexModel<MasterProfile>(
                masterProfileIndexKeys.Ascending(mp => mp.UserId),
                new CreateIndexOptions { Name = "idx_masterprofile_userid", Unique = true }),
        };

        var jobIndexKeys = Builders<Job>.IndexKeys;
        var jobIndexes = new[]
        {
            new CreateIndexModel<Job>(
                jobIndexKeys.Ascending(j => j.UserId).Ascending(j => j.DiscoveredAt),
                new CreateIndexOptions { Name = "idx_job_user_discovered" }),
            new CreateIndexModel<Job>(
                jobIndexKeys.Ascending(j => j.UserId).Ascending(j => j.SourceUrl),
                new CreateIndexOptions { Name = "idx_job_user_sourceurl", Unique = true }),
            new CreateIndexModel<Job>(
                jobIndexKeys.Ascending(j => j.MatchingScore),
                new CreateIndexOptions { Name = "idx_job_matchingscore" }),
            new CreateIndexModel<Job>(
                jobIndexKeys.Ascending(j => j.DuplicateClassification),
                new CreateIndexOptions { Name = "idx_job_duplicate" }),
        };

        var resumeIndexKeys = Builders<TailoredResume>.IndexKeys;
        var resumeIndexes = new[]
        {
            new CreateIndexModel<TailoredResume>(
                resumeIndexKeys.Ascending(r => r.UserId).Ascending(r => r.JobApplicationId),
                new CreateIndexOptions { Name = "idx_resume_user_app" }),
            new CreateIndexModel<TailoredResume>(
                resumeIndexKeys.Ascending(r => r.Status),
                new CreateIndexOptions { Name = "idx_resume_status" }),
        };

        var coverLetterIndexKeys = Builders<CoverLetter>.IndexKeys;
        var coverLetterIndexes = new[]
        {
            new CreateIndexModel<CoverLetter>(
                coverLetterIndexKeys.Ascending(c => c.UserId).Ascending(c => c.JobApplicationId),
                new CreateIndexOptions { Name = "idx_coverletter_user_app" }),
            new CreateIndexModel<CoverLetter>(
                coverLetterIndexKeys.Ascending(c => c.Status),
                new CreateIndexOptions { Name = "idx_coverletter_status" }),
        };

        var savedSearchIndexKeys = Builders<SavedSearch>.IndexKeys;
        var savedSearchIndexes = new[]
        {
            new CreateIndexModel<SavedSearch>(
                savedSearchIndexKeys.Ascending(s => s.UserId),
                new CreateIndexOptions { Name = "idx_savedsearch_userid" }),
        };

        var jobAlertIndexKeys = Builders<JobAlert>.IndexKeys;
        var jobAlertIndexes = new[]
        {
            new CreateIndexModel<JobAlert>(
                jobAlertIndexKeys.Ascending(a => a.UserId).Ascending(a => a.SentAt),
                new CreateIndexOptions { Name = "idx_jobalert_user_sent" }),
            new CreateIndexModel<JobAlert>(
                jobAlertIndexKeys.Ascending(a => a.Read),
                new CreateIndexOptions { Name = "idx_jobalert_read" }),
        };

        var automationSettingsIndexKeys = Builders<UserAutomationSettings>.IndexKeys;
        var automationSettingsIndexes = new[]
        {
            new CreateIndexModel<UserAutomationSettings>(
                automationSettingsIndexKeys.Ascending(s => s.UserId),
                new CreateIndexOptions { Name = "idx_automation_userid", Unique = true }),
        };

        var emailPreferencesIndexKeys = Builders<EmailDeliveryPreferences>.IndexKeys;
        var emailPreferencesIndexes = new[]
        {
            new CreateIndexModel<EmailDeliveryPreferences>(
                emailPreferencesIndexKeys.Ascending(p => p.UserId),
                new CreateIndexOptions { Name = "idx_emailprefs_userid", Unique = true }),
            new CreateIndexModel<EmailDeliveryPreferences>(
                emailPreferencesIndexKeys.Ascending(p => p.UnsubscribeToken),
                new CreateIndexOptions { Name = "idx_emailprefs_unsub_token", Unique = true }),
        };

        var donationIndexKeys = Builders<Donation>.IndexKeys;
        var donationIndexes = new[]
        {
            new CreateIndexModel<Donation>(
                donationIndexKeys.Ascending(d => d.UserId).Ascending(d => d.CreatedAt),
                new CreateIndexOptions { Name = "idx_donation_user_created" }),
            new CreateIndexModel<Donation>(
                donationIndexKeys.Ascending(d => d.ProviderTransactionId),
                new CreateIndexOptions { Name = "idx_donation_provider_txn", Unique = true, Sparse = true }),
            new CreateIndexModel<Donation>(
                donationIndexKeys.Ascending(d => d.ProviderSessionId),
                new CreateIndexOptions { Name = "idx_donation_provider_session", Unique = true }),
            new CreateIndexModel<Donation>(
                donationIndexKeys.Ascending(d => d.Status),
                new CreateIndexOptions { Name = "idx_donation_status" }),
        };

        // Create indexes idempotently - skip if already exists with same or different name
        await CreateIndexesIfNotExistsAsync(users, userIndexes);
        await CreateIndexesIfNotExistsAsync(outbox, outboxIndexes);
        await CreateIndexesIfNotExistsAsync(masterProfiles, masterProfileIndexes);
        await CreateIndexesIfNotExistsAsync(jobs, jobIndexes);
        await CreateIndexesIfNotExistsAsync(tailoredResumes, resumeIndexes);
        await CreateIndexesIfNotExistsAsync(coverLetters, coverLetterIndexes);
        await CreateIndexesIfNotExistsAsync(savedSearches, savedSearchIndexes);
        await CreateIndexesIfNotExistsAsync(jobAlerts, jobAlertIndexes);
        await CreateIndexesIfNotExistsAsync(automationSettings, automationSettingsIndexes);
        await CreateIndexesIfNotExistsAsync(emailPreferences, emailPreferencesIndexes);
        await CreateIndexesIfNotExistsAsync(donations, donationIndexes);
    }

    private static async Task CreateIndexesIfNotExistsAsync<TDocument>(
        IMongoCollection<TDocument> collection,
        IEnumerable<CreateIndexModel<TDocument>> indexes)
    {
        var existingIndexes = await collection.Indexes.ListAsync();
        var existingNames = await existingIndexes.ToListAsync()
            .ContinueWith(t => t.Result.Select(i => i["name"].AsString).ToHashSet());

        foreach (var index in indexes)
        {
            if (!existingNames.Contains(index.Options.Name))
            {
                try
                {
                    await collection.Indexes.CreateOneAsync(index);
                }
                catch (MongoCommandException ex) when (ex.Code == 86 || ex.CodeName == "IndexOptionsConflict")
                {
                    // Index with same key pattern but different name already exists - skip
                    // This can happen if the database was created with different index names
                }
            }
        }
    }
}