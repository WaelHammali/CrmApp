using CrmApp.Models;
using Dapr.Client;

namespace CrmApp.Services;

// All calls go through the Dapr sidecar via service invocation (app-id "identity").
// The Identity service enforces, at its sidecar, that only "web" may call it.
public class IdentityClient(DaprClient dapr, IHttpContextAccessor http) : IIdentityClient
{
    private const string AppId = "identity";

    public record VerifyResult(bool Success, string? FailureReason, User? User);
    public record GenerateTokenResult(int Id, string RawToken);

    public Task<bool> AnyAsync() => dapr.InvokeMethodAsync<bool>(HttpMethod.Get, AppId, "api/users/any");

    public Task<List<User>> GetAllAsync() => dapr.InvokeMethodAsync<List<User>>(HttpMethod.Get, AppId, "api/users");

    public async Task<User?> GetByIdAsync(int id)
    {
        try { return await dapr.InvokeMethodAsync<User>(HttpMethod.Get, AppId, $"api/users/{id}"); }
        catch (InvocationException ex) when (ex.Response?.StatusCode == System.Net.HttpStatusCode.NotFound) { return null; }
    }

    public Task<User> CreateFirstAdminAsync(string fullName, string email, string password) =>
        dapr.InvokeMethodAsync<object, User>(HttpMethod.Post, AppId, "api/users/first-admin",
            new { FullName = fullName, Email = email, Password = password });

    public async Task<(bool Ok, string? Error, User? User)> CreateAsync(string fullName, string email, string password, string role, bool isActive)
    {
        try
        {
            var user = await dapr.InvokeMethodAsync<object, User>(HttpMethod.Post, AppId, http.WithActor("api/users"),
                new { FullName = fullName, Email = email, Password = password, Role = role, IsActive = isActive });
            return (true, null, user);
        }
        catch (InvocationException ex) when (IsConflict(ex))
        {
            return (false, "This email is already used.", null);
        }
    }

    public async Task<(bool Ok, string? Error, User? User)> UpdateAsync(int id, string fullName, string email, string role, bool isActive, string? newPassword)
    {
        try
        {
            var user = await dapr.InvokeMethodAsync<object, User>(HttpMethod.Put, AppId, http.WithActor($"api/users/{id}"),
                new { FullName = fullName, Email = email, Role = role, IsActive = isActive, NewPassword = newPassword });
            return (true, null, user);
        }
        catch (InvocationException ex) when (IsConflict(ex))
        {
            return (false, "This email is already used.", null);
        }
    }

    public async Task<VerifyResult> VerifyAsync(string email, string password)
    {
        var result = await dapr.InvokeMethodAsync<object, VerifyResultWire>(HttpMethod.Post, AppId, "api/users/verify",
            new { Email = email, Password = password });
        var user = result.User is null ? null : new User
        {
            Id = result.User.Id, FullName = result.User.FullName, Email = result.User.Email,
            Role = result.User.Role, IsActive = result.User.IsActive, CreatedAt = result.User.CreatedAt,
            PasswordStamp = result.PasswordStamp
        };
        return new VerifyResult(result.Success, result.FailureReason, user);
    }

    public record StampInfo(bool IsActive, string Role, string Stamp);

    public async Task<StampInfo?> GetStampAsync(int id)
    {
        try { return await dapr.InvokeMethodAsync<StampInfo>(HttpMethod.Get, AppId, $"api/users/{id}/stamp"); }
        catch (InvocationException ex) when (ex.Response?.StatusCode == System.Net.HttpStatusCode.NotFound) { return null; }
    }

    public Task<List<ApiToken>> TokensForUserAsync(int userId) =>
        dapr.InvokeMethodAsync<List<ApiToken>>(HttpMethod.Get, AppId, $"api/users/{userId}/tokens");

    public Task<GenerateTokenResult> GenerateTokenAsync(int userId, string label) =>
        dapr.InvokeMethodAsync<object, GenerateTokenResult>(HttpMethod.Post, AppId, http.WithActor($"api/users/{userId}/tokens"), new { Label = label });

    public Task RevokeTokenAsync(int userId, int tokenId) =>
        dapr.InvokeMethodAsync(HttpMethod.Post, AppId, http.WithActor($"api/users/{userId}/tokens/{tokenId}/revoke"));

    private static bool IsConflict(InvocationException ex) =>
        ex.Response?.StatusCode == System.Net.HttpStatusCode.Conflict;

    private record VerifyResultWire(bool Success, string? FailureReason, UserWire? User, string? PasswordStamp);
    private record UserWire(int Id, string FullName, string Email, string Role, bool IsActive, DateTime CreatedAt);
}
