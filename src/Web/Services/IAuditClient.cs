using CrmApp.Models;

namespace CrmApp.Services;

public interface IAuditClient
{
    Task<List<AuditLogEntry>> SearchAsync(string? actorEmail, string? action, DateTime? from, DateTime? to, bool? success);
}
