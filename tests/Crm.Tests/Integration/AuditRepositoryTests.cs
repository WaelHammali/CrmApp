using Audit.Api.Data;
using Audit.Api.Models;

namespace Crm.Tests.Integration;

[Collection("Sql")]
public class AuditRepositoryTests
{
    private readonly AuditRepository _repo;

    public AuditRepositoryTests(SqlTestFixture fixture)
    {
        fixture.ResetAudit();
        _repo = new AuditRepository(new Db(SqlTestFixture.ConfigFor(SqlTestFixture.AuditDb)));
    }

    [Fact]
    public async Task SearchAsync_FiltersBySuccessAndActorEmail()
    {
        var now = DateTime.UtcNow;
        await _repo.AddAsync(new AuditEvent("login", "alice@x.com", 1, "User", "1", true, null, now));
        await _repo.AddAsync(new AuditEvent("login", "alice@x.com", 1, "User", "1", false, "bad password", now));
        await _repo.AddAsync(new AuditEvent("login", "bob@x.com", 2, "User", "2", true, null, now));

        var failedForAlice = (await _repo.SearchAsync("alice@x.com", "login", null, null, false)).ToList();

        Assert.Single(failedForAlice);
        Assert.False(failedForAlice[0].Success);
        Assert.Equal("alice@x.com", failedForAlice[0].ActorEmail);
    }

    [Fact]
    public async Task SearchAsync_FiltersByDateRange()
    {
        var old = DateTime.UtcNow.AddDays(-10);
        var recent = DateTime.UtcNow;
        await _repo.AddAsync(new AuditEvent("client.deleted", "a@x.com", 1, "Client", "5", true, null, old));
        await _repo.AddAsync(new AuditEvent("client.deleted", "a@x.com", 1, "Client", "6", true, null, recent));

        var results = (await _repo.SearchAsync(null, null, DateTime.UtcNow.AddDays(-1), null, null)).ToList();

        Assert.Single(results);
        Assert.Equal("6", results[0].EntityId);
    }

    [Fact]
    public async Task SearchAsync_ReturnsNewestFirst()
    {
        var t1 = DateTime.UtcNow.AddMinutes(-5);
        var t2 = DateTime.UtcNow;
        await _repo.AddAsync(new AuditEvent("login", "a@x.com", 1, "User", "1", true, null, t1));
        await _repo.AddAsync(new AuditEvent("login", "a@x.com", 1, "User", "1", true, null, t2));

        var results = (await _repo.SearchAsync(null, null, null, null, null)).ToList();

        Assert.True(results[0].At >= results[1].At);
    }
}
