using System.ComponentModel.DataAnnotations;

namespace CrmApp.Models;

public class Opportunity
{
    public static readonly string[] Stages = ["Lead", "Qualified", "Proposal", "Negotiation", "Won", "Lost"];

    public int Id { get; set; }
    public int ClientId { get; set; }
    [Display(Name = "Owner")] public int OwnerId { get; set; }
    [Required, StringLength(150)] public string Title { get; set; } = "";
    [Range(0, 1_000_000_000)] public decimal Amount { get; set; }
    [Required, RegularExpression("Lead|Qualified|Proposal|Negotiation|Won|Lost")] public string Stage { get; set; } = "Lead";
    [DataType(DataType.Date), Display(Name = "Expected close date")] public DateTime? ExpectedClose { get; set; }

    // Filled by joins, for display only.
    public string? ClientName { get; set; }
    public string? OwnerName { get; set; }
}

public class Activity
{
    public static readonly string[] Types = ["Call", "Meeting", "Email", "Task"];

    public int Id { get; set; }
    public int ClientId { get; set; }
    [Display(Name = "Assigned to")] public int AssignedToId { get; set; }
    [Required, RegularExpression("Call|Meeting|Email|Task")] public string Type { get; set; } = "Call";
    [Required, StringLength(150)] public string Subject { get; set; } = "";
    [StringLength(2000)] public string? Notes { get; set; }
    [DataType(DataType.Date), Display(Name = "Due date")] public DateTime DueDate { get; set; } = DateTime.Today;
    [Display(Name = "Done")] public bool IsDone { get; set; }

    public string? ClientName { get; set; }
    public string? AssignedName { get; set; }
    public DateTime? CompletedAt { get; set; }
    public int? CompletedById { get; set; }
    public string? CompletedByName { get; set; }
    public int CommentCount { get; set; }
    public bool IsOverdue => !IsDone && DueDate.Date < DateTime.Today;
}

public class TaskComment
{
    public int Id { get; set; }
    public int AuthorId { get; set; }
    public string Body { get; set; } = "";
    public DateTime CreatedAt { get; set; }
    public string? AuthorName { get; set; }
}
