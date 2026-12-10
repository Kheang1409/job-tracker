using System.Net.Http.Headers;
using JobTracker.IntegrationTests.Fixtures;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Testcontainers.Kafka;
using Testcontainers.MongoDb;
using Testcontainers.Redis;

namespace JobTracker.IntegrationTests.Fixtures;

public sealed class IntegrationTestFixture : IAsyncLifetime
{
    private readonly MongoDbContainer _mongoDb = new MongoDbBuilder()
        .WithImage("mongo:7")
        .WithReplicaSet("rs0")
        .Build();

    private readonly RedisContainer _redis = new RedisBuilder()
        .WithImage("redis:7-alpine")
        .Build();

    private readonly KafkaContainer _kafka = new KafkaBuilder()
        .WithImage("confluentinc/cp-kafka:7.5.0")
        .Build();

    public WebApplicationFactory<Program> UserServiceFactory { get; private set; } = null!;
    public WebApplicationFactory<Program> JobApplicationServiceFactory { get; private set; } = null!;
    public WebApplicationFactory<Program> ApiGatewayFactory { get; private set; } = null!;
    public WebApplicationFactory<Program> EmailServiceFactory { get; private set; } = null!;

    public HttpClient UserServiceClient { get; private set; } = null!;
    public HttpClient JobApplicationServiceClient { get; private set; } = null!;
    public HttpClient ApiGatewayClient { get; private set; } = null!;
    public HttpClient EmailServiceClient { get; private set; } = null!;

    public string MongoConnectionString => _mongoDb.GetConnectionString();
    public string RedisConnectionString => _redis.GetConnectionString();
    public string KafkaBootstrapServers => _kafka.GetBootstrapAddress();

    public async Task InitializeAsync()
    {
        await Task.WhenAll(
            _mongoDb.StartAsync(),
            _redis.StartAsync(),
            _kafka.StartAsync()
        );

        // Initialize MongoDB replica set
        await InitializeReplicaSetAsync();

        // Create factories with test configuration
        UserServiceFactory = CreateUserServiceFactory();
        JobApplicationServiceFactory = CreateJobApplicationServiceFactory();
        ApiGatewayFactory = CreateApiGatewayFactory();
        EmailServiceFactory = CreateEmailServiceFactory();

        UserServiceClient = UserServiceFactory.CreateClient();
        JobApplicationServiceClient = JobApplicationServiceFactory.CreateClient();
        ApiGatewayClient = ApiGatewayFactory.CreateClient();
        EmailServiceClient = EmailServiceFactory.CreateClient();
    }

    public async Task DisposeAsync()
    {
        UserServiceClient.Dispose();
        JobApplicationServiceClient.Dispose();
        ApiGatewayClient.Dispose();
        EmailServiceClient.Dispose();

        await Task.WhenAll(
            UserServiceFactory.DisposeAsync().AsTask(),
            JobApplicationServiceFactory.DisposeAsync().AsTask(),
            ApiGatewayFactory.DisposeAsync().AsTask(),
            EmailServiceFactory.DisposeAsync().AsTask(),
            _mongoDb.DisposeAsync().AsTask(),
            _redis.DisposeAsync().AsTask(),
            _kafka.DisposeAsync().AsTask()
        );
    }

    private async Task InitializeReplicaSetAsync()
    {
        var client = new MongoDB.Driver.MongoClient(MongoConnectionString);
        try
        {
            await client.GetDatabase("admin").RunCommandAsync<MongoDB.Bson.BsonDocument>(
                new MongoDB.Bson.BsonDocument("replSetInitiate",
                    new MongoDB.Bson.BsonDocument
                    {
                        { "_id", "rs0" },
                        { "members", new MongoDB.Bson.BsonArray
                            {
                                new MongoDB.Bson.BsonDocument
                                {
                                    { "_id", 0 },
                                    { "host", new Uri(MongoConnectionString).Host + ":27017" }
                                }
                            }
                        }
                    }));
        }
        catch
        {
            // Replica set might already be initialized
        }
    }

    private WebApplicationFactory<Program> CreateUserServiceFactory()
    {
        return new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder =>
            {
                builder.ConfigureServices(services =>
                {
                    // Override configuration for testing
                    var config = new ConfigurationBuilder()
                        .AddInMemoryCollection(new Dictionary<string, string?>
                        {
                            ["ConnectionStrings:MongoDb"] = MongoConnectionString,
                            ["ConnectionStrings:Redis"] = RedisConnectionString,
                            ["Kafka:BootstrapServers"] = KafkaBootstrapServers,
                            ["Kafka:SecurityProtocol"] = "Plaintext",
                            ["Jwt:SecretKey"] = "TestSecretKeyForIntegrationTestsOnly12345678901234567890",
                            ["Jwt:Issuer"] = "test-user-service",
                            ["Jwt:Audience"] = "JobTrackerTest",
                            ["Jwt:ExpiryMinutes"] = "60",
                            ["Outbox:EncryptionKey"] = "TestEncryptionKeyForIntegrationTestsOnly12345678901234567890",
                            ["FrontendOrigin"] = "http://localhost:4200",
                            ["Caching:UseRedis"] = "true",
                            ["Caching:InstanceName"] = "JobTracker:UserService:Test:"
                        })
                        .Build();

                    services.AddSingleton<IConfiguration>(config);
                });
            });
    }

    private WebApplicationFactory<Program> CreateJobApplicationServiceFactory()
    {
        return new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder =>
            {
                builder.ConfigureServices(services =>
                {
                    var config = new ConfigurationBuilder()
                        .AddInMemoryCollection(new Dictionary<string, string?>
                        {
                            ["ConnectionStrings:MongoDb"] = MongoConnectionString,
                            ["ConnectionStrings:Redis"] = RedisConnectionString,
                            ["MongoDb:DatabaseName"] = "JobTrackerApplicationsDb_Test",
                            ["Jwt:SecretKey"] = "TestSecretKeyForIntegrationTestsOnly12345678901234567890",
                            ["Jwt:Issuer"] = "test-user-service",
                            ["Jwt:Audience"] = "JobTrackerTest",
                            ["FrontendOrigin"] = "http://localhost:4200",
                            ["Caching:UseRedis"] = "true",
                            ["Caching:InstanceName"] = "JobTracker:JobApplicationService:Test:"
                        })
                        .Build();

                    services.AddSingleton<IConfiguration>(config);
                });
            });
    }

    private WebApplicationFactory<Program> CreateApiGatewayFactory()
    {
        return new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder =>
            {
                builder.ConfigureServices(services =>
                {
                    var config = new ConfigurationBuilder()
                        .AddInMemoryCollection(new Dictionary<string, string?>
                        {
                            ["Routes:UserService"] = UserServiceClient.BaseAddress!.ToString(),
                            ["Routes:JobApplicationService"] = JobApplicationServiceClient.BaseAddress!.ToString(),
                            ["Jwt:SecretKey"] = "TestSecretKeyForIntegrationTestsOnly12345678901234567890",
                            ["Jwt:Issuer"] = "test-user-service",
                            ["Jwt:Audience"] = "JobTrackerTest"
                        })
                        .Build();

                    services.AddSingleton<IConfiguration>(config);
                });
            });
    }

    private WebApplicationFactory<Program> CreateEmailServiceFactory()
    {
        return new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder =>
            {
                builder.ConfigureServices(services =>
                {
                    var config = new ConfigurationBuilder()
                        .AddInMemoryCollection(new Dictionary<string, string?>
                        {
                            ["Kafka:BootstrapServers"] = KafkaBootstrapServers,
                            ["Kafka:SecurityProtocol"] = "Plaintext",
                            ["Kafka:EmailTopic"] = "email-notifications",
                            ["Kafka:EmailConsumerGroup"] = "email-service-test",
                            ["Kafka:EmailDlqTopic"] = "email-notifications.dead-letter",
                            ["Email:MaxDeliveryAttempts"] = "3",
                            ["Smtp:Server"] = "localhost",
                            ["Smtp:Port"] = "25",
                            ["Smtp:SenderEmail"] = "test@example.com",
                            ["Smtp:SenderPassword"] = "test",
                            ["FrontendOrigin"] = "http://localhost:4200"
                        })
                        .Build();

                    services.AddSingleton<IConfiguration>(config);
                });
            });
    }

    public async Task<string> RegisterAndLoginUserAsync(string email, string password)
    {
        var registerResponse = await UserServiceClient.PostAsJsonAsync("/api/users/register", new
        {
            email,
            password,
            confirmPassword = password
        });

        registerResponse.EnsureSuccessStatusCode();
        var registerResult = await registerResponse.Content.ReadFromJsonAsync<AuthResponse>();
        return registerResult!.Token;
    }

    public void SetAuthToken(HttpClient client, string token)
    {
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
    }

    private sealed class AuthResponse
    {
        public string Token { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
    }
}

[CollectionDefinition("IntegrationTests")]
public class IntegrationTestCollection : ICollectionFixture<IntegrationTestFixture>
{
}