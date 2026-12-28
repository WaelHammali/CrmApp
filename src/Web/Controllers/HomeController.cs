using System.Security.Claims;
using CrmApp.Models;
using CrmApp.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CrmApp.Controllers;

public class HomeController(ICrmClient crm, IAuditClient audit) : Controller
{
    [AllowAnonymous]
    public async Task<IActionResult> Index()
    {
        if (User.Identity?.IsAuthenticated != true) return View("Landing");

        var stats = await crm.StatsAsync();
        var totals = await crm.OpportunityTotalsAsync();
        var myTasks = await crm.OpenActivitiesAsync(int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!));
        var fullName = User.FindFirstValue(ClaimTypes.Name) ?? "";
        foreach (var a in myTasks) a.AssignedName = fullName;

        // A quick recent-activity feed is a nice admin-only touch now that Audit is wired up.
        var recentAudit = User.IsInRole(Roles.Admin)
            ? (await audit.SearchAsync(null, null, null, null, null)).Take(5).ToList()
            : [];

        return View(new Dashboard(
            new DashboardStats(stats.Clients, stats.Contacts),
            totals.Select(t => new StageTotal(t.Stage, t.Count, t.Total)).ToList(),
            myTasks,
            recentAudit));
    }

    [AllowAnonymous, IgnoreAntiforgeryToken, ResponseCache(Duration = 0, NoStore = true)]
    public IActionResult Error() => View(new ErrorViewModel { RequestId = System.Diagnostics.Activity.Current?.Id ?? HttpContext.TraceIdentifier });
}
