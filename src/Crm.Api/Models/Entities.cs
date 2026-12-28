using System.ComponentModel.DataAnnotations;

namespace Crm.Api.Models;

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
    [Required, StringLength(100)] public string FullName { get; set; } = "";
    [EmailAddress, StringLength(150)] public string? Email { get; set; }
    [StringLength(30)] public string? Phone { get; set; }
    [StringLength(100)] public string? JobTitle { get; set; }
}

public class Opportunity
{
    public static readonly string[] Stages = ["Lead", "Qualified", "Proposal", "Negotiation", "Won", "Lost"];

    public int Id { get; set; }
    public int ClientId { get; set; }
    public int OwnerId { get; set; } // Owned by the Identity service; resolved by API composition in Web.
    [Required, StringLength(150)] public string Title { get; set; } = "";
    [Range(0, 1_000_000_000)] public decimal Amount { get; set; }
    [Required, RegularExpression("Lead|Qualified|Proposal|Negotiation|Won|Lost")] public string Stage { get; set; } = "Lead";
    public DateTime? ExpectedClose { get; set; }
    public DateTime CreatedAt { get; set; }

    public string? ClientName { get; set; } // Filled by a same-DB join; CRM owns Clients too.
}

public class Activity
{
    public static readonly string[] Types = ["Call", "Meeting", "Email", "Task"];

    public int Id { get; set; }
    public int ClientId { get; set; }
    public int AssignedToId { get; set; } // Owned by the Identity service; resolved by API composition in Web.
    [Required, RegularExpression("Call|Meeting|Email|Task")] public string Type { get; set; } = "Call";
    [Required, StringLength(150)] public string Subject { get; set; } = "";
    [StringLength(2000)] public string? Notes { get; set; }
    public DateTime DueDate { get; set; } = DateTime.Today;
    public bool IsDone { get; set; }
    public DateTime? CompletedAt { get; set; }
    public int? CompletedById { get; set; }

    public string? ClientName { get; set; }
    public int CommentCount { get; set; }
    public bool IsOverdue => !IsDone && DueDate.Date < DateTime.Today;
}

public class TaskComment
{
    public int Id { get; set; }
    public int ActivityId { get; set; }
    public int AuthorId { get; set; } // Owned by the Identity service; resolved by API composition in Web.
    public string Body { get; set; } = "";
    public DateTime CreatedAt { get; set; }
}

public record CommentRequest(string? Body);

public record DashboardStats(int Clients, int Contacts);
public record StageTotal(string Stage, int Count, decimal Total);

public static class AuditTopics
{
    public const string PubSub = "auditpubsub";
    public const string Topic = "audit-events";
}

// The signed-in user behind a request, sent by Web in the query string of every change it makes.
public record struct Actor(int? ActorId, string? ActorEmail);

public record AuditEvent(string Action, string? ActorEmail, int? ActorId, string Entity, string? EntityId, bool Success, string? Details, DateTime At);
