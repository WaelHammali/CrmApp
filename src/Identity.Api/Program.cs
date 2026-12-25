using Dapr.Client;
using Identity.Api.Data;
using Identity.Api.Models;
using Microsoft.AspNetCore.Identity;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSingleton<Db>();
builder.Services.AddScoped<UserRepository>();
builder.Services.AddScoped<TokenRepository>();
builder.Services.AddSingleton<IPasswordHasher<User>, PasswordHasher<User>>();
builder.Services.AddDaprClient();

var app = builder.Build();

async Task PublishAuditAsync(DaprClient dapr, string action, string? actorEmail, int? actorId, string entity,
    string? entityId, bool success, string? details)
{
    try
    {
        await dapr.PublishEventAsync(AuditTopics.PubSub, AuditTopics.Topic,
            new AuditEvent(action, actorEmail, actorId, entity, entityId, success, details, DateTime.UtcNow));
    }
    catch (Exception)
    {
        // Audit delivery must never block or fail the primary operation (fire-and-forget, best-effort).
    }
}

static UserDto ToDto(User u) => new(u.Id, u.FullName, u.Email, u.Role, u.IsActive, u.CreatedAt);

app.MapGet("/health", () => Results.Ok(new { status = "healthy", service = "identity" }));

app.MapGet("/api/users/any", async (UserRepository users) => Results.Ok(await users.AnyAsync()));

app.MapGet("/api/users", async (UserRepository users) =>
    Results.Ok((await users.GetAllAsync()).Select(ToDto)));

app.MapGet("/api/users/{id:int}", async (int id, UserRepository users) =>
    await users.GetByIdAsync(id) is { } u ? Results.Ok(ToDto(u)) : Results.NotFound());

app.MapGet("/api/users/by-email/{email}", async (string email, UserRepository users) =>
    await users.GetByEmailAsync(email) is { } u ? Results.Ok(ToDto(u)) : Results.NotFound());

// Narrow endpoint used only by Web to detect "this session's password/role is stale" on every request.
app.MapGet("/api/users/{id:int}/stamp", async (int id, UserRepository users) =>
    await users.GetByIdAsync(id) is { } u
        ? Results.Ok(new { u.IsActive, u.Role, Stamp = u.PasswordHash[^16..] })
        : Results.NotFound());

app.MapPost("/api/users/first-admin", async (CreateUserRequest r, UserRepository users, IPasswordHasher<User> hasher) =>
{
    var user = new User { FullName = r.FullName, Email = r.Email, Role = Roles.Admin, IsActive = true };
    user.PasswordHash = hasher.HashPassword(user, r.Password);
    return await users.AddFirstAdminAsync(user) ? Results.Ok(ToDto(user)) : Results.Conflict("An administrator already exists.");
});

app.MapPost("/api/users", async (CreateUserRequest r, UserRepository users, IPasswordHasher<User> hasher, DaprClient dapr) =>
{
    if (await users.GetByEmailAsync(r.Email) is not null)
        return Results.Conflict(new { error = "This email is already used." });
    var user = new User { FullName = r.FullName, Email = r.Email, Role = r.Role, IsActive = r.IsActive };
    user.PasswordHash = hasher.HashPassword(user, r.Password);
    var id = await users.AddAsync(user);
    user.Id = id;
    await PublishAuditAsync(dapr, "user.created", null, null, "User", id.ToString(), true, $"{r.Email} ({r.Role})");
    return Results.Ok(ToDto(user));
});

app.MapPut("/api/users/{id:int}", async (int id, UpdateUserRequest r, UserRepository users, IPasswordHasher<User> hasher, DaprClient dapr) =>
{
    var user = await users.GetByIdAsync(id);
    if (user is null) return Results.NotFound();
    var dup = await users.GetByEmailAsync(r.Email);
    if (dup is not null && dup.Id != id) return Results.Conflict(new { error = "This email is already used." });
    (user.FullName, user.Email, user.Role, user.IsActive) = (r.FullName, r.Email, r.Role, r.IsActive);
    if (!string.IsNullOrEmpty(r.NewPassword)) user.PasswordHash = hasher.HashPassword(user, r.NewPassword);
    await users.UpdateAsync(user);
    await PublishAuditAsync(dapr, "user.updated", null, null, "User", id.ToString(), true,
        r.IsActive ? null : "disabled");
    return Results.Ok(ToDto(user));
});

app.MapPost("/api/users/verify", async (VerifyCredentialsRequest r, UserRepository users, IPasswordHasher<User> hasher, DaprClient dapr) =>
{
    var user = await users.GetByEmailAsync(r.Email);
    if (user is null || !user.IsActive ||
        hasher.VerifyHashedPassword(user, user.PasswordHash, r.Password) == PasswordVerificationResult.Failed)
    {
        await PublishAuditAsync(dapr, "login", r.Email, user?.Id, "Session", null, false,
            user is null ? "unknown email" : !user.IsActive ? "disabled account" : "wrong password");
        return Results.Ok(new VerifyCredentialsResult(false, "Wrong email or password.", null, null));
    }
    await PublishAuditAsync(dapr, "login", r.Email, user.Id, "Session", null, true, null);
    return Results.Ok(new VerifyCredentialsResult(true, null, ToDto(user), user.PasswordHash[^16..]));
});

app.MapGet("/api/users/{id:int}/tokens", async (int id, TokenRepository tokens) =>
    Results.Ok((await tokens.ForUserAsync(id)).Select(t => new TokenDto(t.Id, t.Label, t.CreatedAt, t.IsActive))));

app.MapPost("/api/users/{id:int}/tokens", async (int id, GenerateTokenRequest r, UserRepository users, TokenRepository tokens, DaprClient dapr) =>
{
    if (await users.GetByIdAsync(id) is null) return Results.NotFound();
    var label = string.IsNullOrWhiteSpace(r.Label) ? "Token" : r.Label;
    var (tokenId, raw) = await tokens.GenerateAsync(id, label);
    await PublishAuditAsync(dapr, "token.generated", null, null, "ApiToken", tokenId.ToString(), true, label);
    return Results.Ok(new GenerateTokenResult(tokenId, raw));
});

app.MapPost("/api/users/{userId:int}/tokens/{id:int}/revoke", async (int userId, int id, TokenRepository tokens, DaprClient dapr) =>
{
    await tokens.RevokeAsync(id, userId);
    await PublishAuditAsync(dapr, "token.revoked", null, null, "ApiToken", id.ToString(), true, null);
    return Results.Ok();
});

app.Run();
