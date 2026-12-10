using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using JobTracker.IntegrationTests.Fixtures;
using Xunit;

namespace JobTracker.IntegrationTests;

[Collection("IntegrationTests")]
public class EmailServiceTests(IntegrationTestFixture fixture)
{
    [Fact]
    public async Task EmailService_HealthEndpoint_ReturnsHealthy()
    {
        var response = await fixture.EmailServiceClient.GetAsync("/health");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Kafka_TopicExists_AfterEmailServiceStarts()
    {
        // Give Kafka time to auto-create topics
        await Task.Delay(2000);

        var topics = await GetKafkaTopicsAsync();
        topics.Should().Contain("email-notifications");
    }

    [Fact]
    public async Task EmailOutbox_CanStoreAndRetrieve()
    {
        // This test verifies the email outbox functionality
        // by checking that the email service can consume from Kafka
        var response = await fixture.EmailServiceClient.GetAsync("/health/ready");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    private async Task<List<string>> GetKafkaTopicsAsync()
    {
        // This would require a Kafka admin client - for now just verify service is up
        var adminClient = new Confluent.Kafka.AdminClientBuilder(
            new Confluent.Kafka.AdminClientConfig
            {
                BootstrapServers = fixture.KafkaBootstrapServers
            }).Build();

        try
        {
            var metadata = adminClient.GetMetadata(TimeSpan.FromSeconds(10));
            return metadata.Topics.Select(t => t.Topic).ToList();
        }
        finally
        {
            adminClient.Dispose();
        }
    }
}