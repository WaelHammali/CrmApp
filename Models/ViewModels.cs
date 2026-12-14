using System.ComponentModel.DataAnnotations;

namespace CrmApp.Models;

public class LoginModel
{
    [Required, EmailAddress] public string Email { get; set; } = "";
    [Required, DataType(DataType.Password)] public string Password { get; set; } = "";
}

public class SetupModel
{
    [Required, StringLength(100), Display(Name = "Full name")] public string FullName { get; set; } = "";
    [Required, EmailAddress, StringLength(150)] public string Email { get; set; } = "";
    [Required, StringLength(100, MinimumLength = 8), DataType(DataType.Password)] public string Password { get; set; } = "";
}

public class UserForm
{
    public int Id { get; set; }
    [Required, StringLength(100), Display(Name = "Full name")] public string FullName { get; set; } = "";
    [Required, EmailAddress, StringLength(150)] public string Email { get; set; } = "";
    [Required, RegularExpression("Admin|User")] public string Role { get; set; } = Roles.User;
    [Display(Name = "Active")] public bool IsActive { get; set; } = true;
    // Required on creation; on edit, leave empty to keep the current password.
    [StringLength(100, MinimumLength = 8), DataType(DataType.Password)] public string? Password { get; set; }
}

public class ChangePasswordModel
{
    [Required, DataType(DataType.Password), Display(Name = "Current password")] public string Current { get; set; } = "";
    [Required, StringLength(100, MinimumLength = 8), DataType(DataType.Password), Display(Name = "New password")] public string New { get; set; } = "";
    [Required, Compare(nameof(New)), DataType(DataType.Password), Display(Name = "Confirm new password")] public string Confirm { get; set; } = "";
}

public record ClientDetails(Client Client, IEnumerable<Contact> Contacts,
    IEnumerable<Opportunity> Opportunities, IEnumerable<Activity> Activities);
public record DashboardStats(int Clients, int Contacts, int ActiveUsers);
public record StageTotal(string Stage, int Count, decimal Total);
public record Dashboard(DashboardStats Stats, IReadOnlyList<StageTotal> Stages, IEnumerable<Activity> MyTasks);
