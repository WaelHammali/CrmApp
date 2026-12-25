using CrmApp.Models;
using Dapr.Client;

namespace CrmApp.Services;

// All calls go through the Dapr sidecar via service invocation (app-id "audit").
// The Audit service enforces, at its sidecar, that only "web" may call it.
public class AuditClient(DaprClient dapr) : IAuditClient
{
    private const string AppId = "audit";

    public Task<List<AuditLogEntry>> SearchAsync(string? actorEmail, string? action, DateTime? from, DateTime? to, bool? success)
    {
        var query = new List<string>();
        if (!string.IsNullOrWhiteSpace(actorEmail)) query.Add($"actorEmail={Uri.EscapeDataString(actorEmail)}");
        if (!string.IsNullOrWhiteSpace(action)) query.Add($"action={Uri.EscapeDataString(action)}");
        if (from is not null) query.Add($"from={Uri.EscapeDataString(from.Value.ToString("o"))}");
        if (to is not null) query.Add($"to={Uri.EscapeDataString(to.Value.ToString("o"))}");
        if (success is not null) query.Add($"success={success.Value}");
        var path = "api/audit" + (query.Count > 0 ? "?" + string.Join("&", query) : "");
        return dapr.InvokeMethodAsync<List<AuditLogEntry>>(HttpMethod.Get, AppId, path);
    }
}
