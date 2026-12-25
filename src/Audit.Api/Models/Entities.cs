namespace Audit.Api.Models;

public class AuditLogEntry
{
    public int Id { get; set; }
    public string Action { get; set; } = "";
    public string? ActorEmail { get; set; }
    public int? ActorId { get; set; }
    public string Entity { get; set; } = "";
    public string? EntityId { get; set; }
    public bool Success { get; set; }
    public string? Details { get; set; }
    public DateTime At { get; set; }
}

// Mirrors the event contract published by Identity.Api and Crm.Api.
public record AuditEvent(string Action, string? ActorEmail, int? ActorId, string Entity, string? EntityId, bool Success, string? Details, DateTime At);

public static class AuditTopics
{
    public const string PubSub = "auditpubsub";
    public const string Topic = "audit-events";
}
