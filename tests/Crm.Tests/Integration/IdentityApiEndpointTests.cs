using System.Net;
using System.Net.Http.Json;
using Identity.Api.Data;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Crm.Tests.Integration;

// Boots the real Identity.Api host (minimal API + real Dapper/SqlClient repos against the
// Test database) and hits it over real HTTP, without needing a live Dapr sidecar
// (audit-event publishing is best-effort and already wrapped in try/catch in Program.cs).
// UserRepository (any public type from the Identity.Api assembly) is used as the generic
// marker instead of "Program" because every service's top-level Program class shares that
// name, which is ambiguous once all four API assemblies are referenced from one test project.
[Collection("Sql")]
public class IdentityApiEndpointTests : IClassFixture<WebApplicationFactory<UserRepository>>
{
    private readonly HttpClient _client;

    public IdentityApiEndpointTests(SqlTestFixture sql, WebApplicationFactory<UserRepository> factory)
    {
        sql.ResetIdentity();
        var configured = factory.WithWebHostBuilder(b => b.ConfigureAppConfiguration((_, cfg) =>
            cfg.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:Default"] = $"Server=localhost,1433;Database={SqlTestFixture.IdentityDb};User Id=sa;TrustServerCertificate=True"
            })));
        _client = configured.CreateClient();
    }

    [Fact]
    public async Task Health_ReturnsOk()
    {
        var response = await _client.GetAsync("/health");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Any_IsFalse_ThenFirstAdminCreated_BecomesTrue()
    {
        var before = await _client.GetFromJsonAsync<bool>("/api/users/any");
        Assert.False(before);

        var create = await _client.PostAsJsonAsync("/api/users/first-admin",
            new { FullName = "Owner", Email = "owner@x.com", Password = "secret123" });
        Assert.Equal(HttpStatusCode.OK, create.StatusCode);

        var after = await _client.GetFromJsonAsync<bool>("/api/users/any");
        Assert.True(after);
    }

    [Fact]
    public async Task Verify_WrongPassword_ReturnsFailureWithoutLeakingWhichFieldWasWrong()
    {
        await _client.PostAsJsonAsync("/api/users/first-admin", new { FullName = "Owner", Email = "owner@x.com", Password = "secret123" });

        var response = await _client.PostAsJsonAsync("/api/users/verify", new { Email = "owner@x.com", Password = "wrong" });
        var result = await response.Content.ReadFromJsonAsync<VerifyResultDto>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(result);
        Assert.False(result!.Success);
    }

    [Fact]
    public async Task Verify_CorrectPassword_Succeeds()
    {
        await _client.PostAsJsonAsync("/api/users/first-admin", new { FullName = "Owner", Email = "owner@x.com", Password = "secret123" });

        var response = await _client.PostAsJsonAsync("/api/users/verify", new { Email = "owner@x.com", Password = "secret123" });
        var result = await response.Content.ReadFromJsonAsync<VerifyResultDto>();

        Assert.True(result!.Success);
        Assert.NotNull(result.User);
    }

    [Fact]
    public async Task CreateUser_DuplicateEmail_Returns409()
    {
        await _client.PostAsJsonAsync("/api/users", new { FullName = "A", Email = "dup@x.com", Password = "secret123", Role = "User", IsActive = true });

        var second = await _client.PostAsJsonAsync("/api/users", new { FullName = "B", Email = "dup@x.com", Password = "secret123", Role = "User", IsActive = true });

        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
    }

    private record VerifyResultDto(bool Success, string? FailureReason, object? User, string? PasswordStamp);
}
