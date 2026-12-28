using System.Security.Claims;

namespace CrmApp.Services;

// Tells the other services who is making a change, so the audit log can name them.
public static class ActorQuery
{
    public static string WithActor(this IHttpContextAccessor http, string path)
    {
        var user = http.HttpContext?.User;
        var parts = new List<string>();
        if (user?.FindFirstValue(ClaimTypes.NameIdentifier) is { } id) parts.Add($"actorId={id}");
        if (user?.FindFirstValue(ClaimTypes.Email) is { } email) parts.Add($"actorEmail={Uri.EscapeDataString(email)}");
        return parts.Count == 0 ? path : path + (path.Contains('?') ? "&" : "?") + string.Join("&", parts);
    }
}
