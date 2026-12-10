using System.Net;
using FluentAssertions;
using JobTracker.IntegrationTests.Fixtures;
using Xunit;

namespace JobTracker.IntegrationTests;

[Collection("IntegrationTests")]
public class HealthChecksTests(IntegrationTestFixture fixture)
{
    [Fact]
    public async Task UserService_HealthEndpoint_ReturnsHealthy()
    {
        var response = await fixture.UserServiceClient.GetAsync("/health/ready");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var content = await response.Content.ReadAsStringAsync();
        content.Should().Contain("Healthy");
    }

    [Fact]
    public async Task UserService_LivenessEndpoint_ReturnsHealthy()
    {
        var response = await fixture.UserServiceClient.GetAsync("/health/live");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task JobApplicationService_HealthEndpoint_ReturnsHealthy()
    {
        var response = await fixture.JobApplicationServiceClient.GetAsync("/health/ready");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var content = await response.Content.ReadAsStringAsync();
        content.Should().Contain("Healthy");
    }

    [Fact]
    public async Task JobApplicationService_LivenessEndpoint_ReturnsHealthy()
    {
        var response = await fixture.JobApplicationServiceClient.GetAsync("/health/live");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task ApiGateway_HealthEndpoint_ReturnsHealthy()
    {
        var response = await fixture.ApiGatewayClient.GetAsync("/health");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task AllServices_HealthEndpoints_RespondWithinTimeout()
    {
        var timeout = TimeSpan.FromSeconds(5);

        var userServiceTask = fixture.UserServiceClient.GetAsync("/health/ready");
        var jobAppTask = fixture.JobApplicationServiceClient.GetAsync("/health/ready");
        var gatewayTask = fixture.ApiGatewayClient.GetAsync("/health");

        var completed = await Task.WhenAll(
            userServiceTask.WaitAsync(timeout),
            jobAppTask.WaitAsync(timeout),
            gatewayTask.WaitAsync(timeout)
        );

        completed.Should().AllSatisfy(r => r.StatusCode.Should().Be(HttpStatusCode.OK));
    }
}