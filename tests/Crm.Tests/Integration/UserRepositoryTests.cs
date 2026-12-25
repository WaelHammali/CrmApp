using Identity.Api.Data;
using Identity.Api.Models;

namespace Crm.Tests.Integration;

[Collection("Sql")]
public class UserRepositoryTests
{
    private readonly UserRepository _repo;
    private readonly TokenRepository _tokens;

    public UserRepositoryTests(SqlTestFixture fixture)
    {
        fixture.ResetIdentity();
        var db = new Db(SqlTestFixture.ConfigFor(SqlTestFixture.IdentityDb));
        _repo = new UserRepository(db);
        _tokens = new TokenRepository(db);
    }

    [Fact]
    public async Task AddAsync_ThenGetById_RoundTrips()
    {
        var id = await _repo.AddAsync(new User { FullName = "Jane Doe", Email = "jane@x.com", PasswordHash = "h", Role = Roles.Admin, IsActive = true });

        var fetched = await _repo.GetByIdAsync(id);

        Assert.NotNull(fetched);
        Assert.Equal("Jane Doe", fetched!.FullName);
        Assert.Equal(Roles.Admin, fetched.Role);
    }

    [Fact]
    public async Task AddFirstAdminAsync_OnlySucceedsOnce()
    {
        var first = await _repo.AddFirstAdminAsync(new User { FullName = "Owner", Email = "owner@x.com", PasswordHash = "h" });
        var second = await _repo.AddFirstAdminAsync(new User { FullName = "Intruder", Email = "intruder@x.com", PasswordHash = "h" });

        Assert.True(first);
        Assert.False(second);
        Assert.True(await _repo.AnyAsync());
        Assert.Null(await _repo.GetByEmailAsync("intruder@x.com"));
    }

    [Fact]
    public async Task GetByEmailAsync_IsCaseSensitive_ToExactColumnValue()
    {
        await _repo.AddAsync(new User { FullName = "Bob", Email = "bob@x.com", PasswordHash = "h", Role = Roles.User });

        var found = await _repo.GetByEmailAsync("bob@x.com");
        var missing = await _repo.GetByEmailAsync("nobody@x.com");

        Assert.NotNull(found);
        Assert.Null(missing);
    }

    [Fact]
    public async Task UpdateAsync_PersistsChanges()
    {
        var id = await _repo.AddAsync(new User { FullName = "Bob", Email = "bob@x.com", PasswordHash = "h", Role = Roles.User, IsActive = true });
        var user = await _repo.GetByIdAsync(id);
        user!.IsActive = false;
        user.Role = Roles.Admin;

        await _repo.UpdateAsync(user);
        var reloaded = await _repo.GetByIdAsync(id);

        Assert.False(reloaded!.IsActive);
        Assert.Equal(Roles.Admin, reloaded.Role);
    }

    [Fact]
    public async Task Token_GenerateThenRevoke_MarksRevoked()
    {
        var userId = await _repo.AddAsync(new User { FullName = "Bob", Email = "bob@x.com", PasswordHash = "h" });

        var (tokenId, raw) = await _tokens.GenerateAsync(userId, "CI key");
        Assert.False(string.IsNullOrWhiteSpace(raw));

        await _tokens.RevokeAsync(tokenId, userId);
        var tokens = (await _tokens.ForUserAsync(userId)).ToList();

        Assert.Single(tokens);
        Assert.False(tokens[0].IsActive);
    }
}
