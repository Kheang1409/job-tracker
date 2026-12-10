using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using JobTracker.IntegrationTests.Fixtures;
using Xunit;

namespace JobTracker.IntegrationTests;

[Collection("IntegrationTests")]
public class JobApplicationsTests(IntegrationTestFixture fixture)
{
    private string _authToken = string.Empty;
    private string _testEmail = string.Empty;

    public async Task InitializeAsync()
    {
        _testEmail = $"jobapp-test-{Guid.NewGuid()}@example.com";
        _authToken = await fixture.RegisterAndLoginUserAsync(_testEmail, "TestPassword123!");
        fixture.SetAuthToken(fixture.ApiGatewayClient, _authToken);
        fixture.SetAuthToken(fixture.JobApplicationServiceClient, _authToken);
    }

    [Fact]
    public async Task CreateJobApplication_ValidRequest_ReturnsCreated()
    {
        await InitializeAsync();

        var request = new
        {
            company = "Test Company",
            position = "Software Engineer",
            location = "Remote",
            status = "Applied",
            notes = "Test application"
        };

        var response = await fixture.ApiGatewayClient.PostAsJsonAsync("/api/job-applications", request);

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var result = await response.Content.ReadFromJsonAsync<JobApplicationResponse>();
        result.Should().NotBeNull();
        result!.Id.Should().NotBeNullOrEmpty();
        result.Company.Should().Be("Test Company");
        result.Position.Should().Be("Software Engineer");
        result.Status.Should().Be("Applied");
    }

    [Fact]
    public async Task CreateJobApplication_MissingRequiredFields_ReturnsBadRequest()
    {
        await InitializeAsync();

        var request = new
        {
            company = "",
            position = "Software Engineer",
            location = "Remote",
            status = "Applied"
        };

        var response = await fixture.ApiGatewayClient.PostAsJsonAsync("/api/job-applications", request);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task GetJobApplications_ReturnsList()
    {
        await InitializeAsync();

        // Create a few applications
        await fixture.ApiGatewayClient.PostAsJsonAsync("/api/job-applications", new
        {
            company = "Company A",
            position = "Developer",
            location = "NYC",
            status = "Applied"
        });

        await fixture.ApiGatewayClient.PostAsJsonAsync("/api/job-applications", new
        {
            company = "Company B",
            position = "Engineer",
            location = "SF",
            status = "Interview"
        });

        var response = await fixture.ApiGatewayClient.GetAsync("/api/job-applications");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var result = await response.Content.ReadFromJsonAsync<List<JobApplicationResponse>>();
        result.Should().NotBeNull();
        result!.Count.Should().BeGreaterOrEqualTo(2);
    }

    [Fact]
    public async Task GetJobApplicationById_Existing_ReturnsApplication()
    {
        await InitializeAsync();

        var createResponse = await fixture.ApiGatewayClient.PostAsJsonAsync("/api/job-applications", new
        {
            company = "Get Test Company",
            position = "Developer",
            location = "Remote",
            status = "Applied"
        });
        var created = await createResponse.Content.ReadFromJsonAsync<JobApplicationResponse>();

        var response = await fixture.ApiGatewayClient.GetAsync($"/api/job-applications/{created!.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var result = await response.Content.ReadFromJsonAsync<JobApplicationResponse>();
        result.Should().NotBeNull();
        result!.Id.Should().Be(created.Id);
        result.Company.Should().Be("Get Test Company");
    }

    [Fact]
    public async Task GetJobApplicationById_NonExistent_ReturnsNotFound()
    {
        await InitializeAsync();

        var response = await fixture.ApiGatewayClient.GetAsync($"/api/job-applications/{Guid.NewGuid()}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task UpdateJobApplication_ValidRequest_ReturnsUpdated()
    {
        await InitializeAsync();

        var createResponse = await fixture.ApiGatewayClient.PostAsJsonAsync("/api/job-applications", new
        {
            company = "Update Test Company",
            position = "Developer",
            location = "Remote",
            status = "Applied"
        });
        var created = await createResponse.Content.ReadFromJsonAsync<JobApplicationResponse>();

        var updateRequest = new
        {
            company = "Updated Company",
            position = "Senior Developer",
            location = "San Francisco",
            status = "Interview",
            notes = "Updated notes"
        };

        var response = await fixture.ApiGatewayClient.PutAsJsonAsync($"/api/job-applications/{created!.Id}", updateRequest);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var result = await response.Content.ReadFromJsonAsync<JobApplicationResponse>();
        result.Should().NotBeNull();
        result!.Company.Should().Be("Updated Company");
        result.Position.Should().Be("Senior Developer");
        result.Status.Should().Be("Interview");
    }

    [Fact]
    public async Task UpdateJobApplication_NonExistent_ReturnsNotFound()
    {
        await InitializeAsync();

        var response = await fixture.ApiGatewayClient.PutAsJsonAsync($"/api/job-applications/{Guid.NewGuid()}", new
        {
            company = "Test",
            position = "Test",
            location = "Test",
            status = "Applied"
        });

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task DeleteJobApplication_Existing_ReturnsNoContent()
    {
        await InitializeAsync();

        var createResponse = await fixture.ApiGatewayClient.PostAsJsonAsync("/api/job-applications", new
        {
            company = "Delete Test Company",
            position = "Developer",
            location = "Remote",
            status = "Applied"
        });
        var created = await createResponse.Content.ReadFromJsonAsync<JobApplicationResponse>();

        var response = await fixture.ApiGatewayClient.DeleteAsync($"/api/job-applications/{created!.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);

        // Verify it's deleted
        var getResponse = await fixture.ApiGatewayClient.GetAsync($"/api/job-applications/{created.Id}");
        getResponse.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task DeleteJobApplication_NonExistent_ReturnsNotFound()
    {
        await InitializeAsync();

        var response = await fixture.ApiGatewayClient.DeleteAsync($"/api/job-applications/{Guid.NewGuid()}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task JobApplications_IsolatedPerUser()
    {
        await InitializeAsync();

        // Create application as user 1
        await fixture.ApiGatewayClient.PostAsJsonAsync("/api/job-applications", new
        {
            company = "User1 Company",
            position = "Developer",
            location = "Remote",
            status = "Applied"
        });

        // Register and login as user 2
        var user2Email = $"user2-{Guid.NewGuid()}@example.com";
        var user2Token = await fixture.RegisterAndLoginUserAsync(user2Email, "TestPassword123!");
        fixture.SetAuthToken(fixture.ApiGatewayClient, user2Token);

        // User 2 should not see User 1's applications
        var response = await fixture.ApiGatewayClient.GetAsync("/api/job-applications");
        var result = await response.Content.ReadFromJsonAsync<List<JobApplicationResponse>>();

        result.Should().NotBeNull();
        result!.Should().BeEmpty();
    }

    private sealed class JobApplicationResponse
    {
        public string Id { get; set; } = string.Empty;
        public string Company { get; set; } = string.Empty;
        public string Position { get; set; } = string.Empty;
        public string Location { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public string? Notes { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
    }
}