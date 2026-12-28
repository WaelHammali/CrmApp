using System.ComponentModel.DataAnnotations;

namespace CrmApp.Models;

public static class Roles
{
    public const string Admin = "Admin";
    public const string ViceAdmin = "ViceAdmin";
    public const string User = "User";

    // Who may create, edit and assign tasks.
    public const string TaskManagers = Admin + "," + ViceAdmin;

    public static bool CanManageTasks(this System.Security.Claims.ClaimsPrincipal user) =>
        user.IsInRole(Admin) || user.IsInRole(ViceAdmin);

    public static string Label(string role) => role == ViceAdmin ? "Vice admin" : role;
}

// User, as seen by the Web service: never carries a password hash, which stays inside Identity.Api.
public class User
{
    public int Id { get; set; }
    public string FullName { get; set; } = "";
    public string Email { get; set; } = "";
    public string Role { get; set; } = Roles.User;
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; }
    // Set only right after a successful login, from the verification result; used for the auth cookie's "stamp" claim.
    public string? PasswordStamp { get; set; }
}

public class ApiToken
{
    public int Id { get; set; }
    [Required, StringLength(100)] public string Label { get; set; } = "";
    public DateTime CreatedAt { get; set; }
    public bool IsActive { get; set; }
}

public class Client
{
    public int Id { get; set; }
    [Required, StringLength(150)] public string Name { get; set; } = "";
    [EmailAddress, StringLength(150)] public string? Email { get; set; }
    [StringLength(30)] public string? Phone { get; set; }
    [StringLength(100)] public string? City { get; set; }
}

public class Contact
{
    public int Id { get; set; }
    public int ClientId { get; set; }
    [Required, StringLength(100), Display(Name = "Full name")] public string FullName { get; set; } = "";
    [EmailAddress, StringLength(150)] public string? Email { get; set; }
    [StringLength(30)] public string? Phone { get; set; }
    [StringLength(100), Display(Name = "Job title")] public string? JobTitle { get; set; }
}
