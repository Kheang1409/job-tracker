using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using JobTracker.IntegrationTests.Fixtures;
using Xunit;

namespace JobTracker.IntegrationTests;

[Collection("IntegrationTests")]
public class AuthenticationTests(IntegrationTestFixture fixture)
{
    private const string TestEmail = "auth-test@example.com";
    private const string TestPassword = "TestPassword123!";

    [Fact]
    public async Task Register_ValidRequest_ReturnsToken()
    {
        var email = $"register-test-{Guid.NewGuid()}@example.com";
        var request = new { email, password = TestPassword, confirmPassword = TestPassword };

        var response = await fixture.UserServiceClient.PostAsJsonAsync("/api/users/register", request);

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var result = await response.Content.ReadFromJsonAsync<AuthResponse>();
        result.Should().NotBeNull();
        result!.Token.Should().NotBeNullOrEmpty();
        result.Email.Should().Be(email);
    }

    [Fact]
    public async Task Register_DuplicateEmail_ReturnsConflict()
    {
        var email = $"duplicate-test-{Guid.NewGuid()}@example.com";
        var request = new { email, password = TestPassword, confirmPassword = TestPassword };

        // First registration
        await fixture.UserServiceClient.PostAsJsonAsync("/api/users/register", request);

        // Second registration with same email
        var response = await fixture.UserServiceClient.PostAsJsonAsync("/api/users/register", request);

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task Register_WeakPassword_ReturnsBadRequest()
    {
        var email = $"weakpass-test-{Guid.NewGuid()}@example.com";
        var request = new { email, password = "weak", confirmPassword = "weak" };

        var response = await fixture.UserServiceClient.PostAsJsonAsync("/api/users/register", request);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Register_MismatchedPasswords_ReturnsBadRequest()
    {
        var email = $"mismatch-test-{Guid.NewGuid()}@example.com";
        var request = new { email, password = TestPassword, confirmPassword = "DifferentPassword123!" };

        var response = await fixture.UserServiceClient.PostAsJsonAsync("/api/users/register", request);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Login_ValidCredentials_ReturnsToken()
    {
        var email = $"login-test-{Guid.NewGuid()}@example.com";
        await fixture.UserServiceClient.PostAsJsonAsync("/api/users/register", new
        {
            email,
            password = TestPassword,
            confirmPassword = TestPassword
        });

        var response = await fixture.UserServiceClient.PostAsJsonAsync("/api/users/login", new
        {
            email,
            password = TestPassword
        });

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var result = await response.Content.ReadFromJsonAsync<AuthResponse>();
        result.Should().NotBeNull();
        result!.Token.Should().NotBeNullOrEmpty();
    }

    [Fact]
    public async Task Login_InvalidPassword_ReturnsUnauthorized()
    {
        var email = $"invalidpass-test-{Guid.NewGuid()}@example.com";
        await fixture.UserServiceClient.PostAsJsonAsync("/api/users/register", new
        {
            email,
            password = TestPassword,
            confirmPassword = TestPassword
        });

        var response = await fixture.UserServiceClient.PostAsJsonAsync("/api/users/login", new
        {
            email,
            password = "WrongPassword123!"
        });

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Login_NonExistentUser_ReturnsUnauthorized()
    {
        var response = await fixture.UserServiceClient.PostAsJsonAsync("/api/users/login", new
        {
            email = "nonexistent@example.com",
            password = TestPassword
        });

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task ProtectedEndpoint_WithoutToken_ReturnsUnauthorized()
    {
        var response = await fixture.ApiGatewayClient.GetAsync("/api/users/profile");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task ProtectedEndpoint_WithValidToken_ReturnsOk()
    {
        var email = $"protected-test-{Guid.NewGuid()}@example.com";
        var token = await fixture.RegisterAndLoginUserAsync(email, TestPassword);

        fixture.SetAuthToken(fixture.ApiGatewayClient, token);

        var response = await fixture.ApiGatewayClient.GetAsync("/api/users/profile");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task ProtectedEndpoint_WithInvalidToken_ReturnsUnauthorized()
    {
        fixture.SetAuthToken(fixture.ApiGatewayClient, "invalid-token");

        var response = await fixture.ApiGatewayClient.GetAsync("/api/users/profile");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    private sealed class AuthResponse
    {
        public string Token { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
    }
}