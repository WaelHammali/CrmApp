using System.ComponentModel.DataAnnotations;

namespace Identity.Api.Models;

public static class Roles
{
    public const string Admin = "Admin";
    public const string ViceAdmin = "ViceAdmin";
    public const string User = "User";
}

public class User
{
    public int Id { get; set; }
    public string FullName { get; set; } = "";
    public string Email { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    public string Role { get; set; } = Roles.User;
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; }
}

public class ApiToken
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public string Label { get; set; } = "";
    public string TokenHash { get; set; } = "";
    public DateTime CreatedAt { get; set; }
    public DateTime? RevokedAt { get; set; }
    public bool IsActive => RevokedAt is null;
}

// DTOs crossing the service boundary. Never expose PasswordHash/TokenHash.
public record UserDto(int Id, string FullName, string Email, string Role, bool IsActive, DateTime CreatedAt);

public record CreateUserRequest(
    [property: Required, StringLength(100)] string FullName,
    [property: Required, EmailAddress, StringLength(150)] string Email,
    [property: Required, StringLength(100, MinimumLength = 8)] string Password,
    [property: Required, RegularExpression("Admin|ViceAdmin|User")] string Role,
    bool IsActive);

public record UpdateUserRequest(
    [property: Required, StringLength(100)] string FullName,
    [property: Required, EmailAddress, StringLength(150)] string Email,
    [property: Required, RegularExpression("Admin|ViceAdmin|User")] string Role,
    bool IsActive,
    string? NewPassword);

public record VerifyCredentialsRequest([property: Required] string Email, [property: Required] string Password);
public record VerifyCredentialsResult(bool Success, string? FailureReason, UserDto? User, string? PasswordStamp);

public record TokenDto(int Id, string Label, DateTime CreatedAt, bool IsActive);
public record GenerateTokenRequest(string Label);
public record GenerateTokenResult(int Id, string RawToken);

public static class AuditTopics
{
    public const string PubSub = "auditpubsub";
    public const string Topic = "audit-events";
}

// The signed-in user behind a request, sent by Web in the query string of every change it makes.
public record struct Actor(int? ActorId, string? ActorEmail);

public record AuditEvent(string Action, string? ActorEmail, int? ActorId, string Entity, string? EntityId, bool Success, string? Details, DateTime At);
