using System.Security.Claims;
using CrmApp.Models;
using CrmApp.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CrmApp.Controllers;

public class HomeController(ICrmClient crm) : Controller
{
    public async Task<IActionResult> Index()
    {
        var stats = await crm.StatsAsync();
        var totals = await crm.OpportunityTotalsAsync();
        var myTasks = await crm.OpenActivitiesAsync(int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!));
        var fullName = User.FindFirstValue(ClaimTypes.Name) ?? "";
        foreach (var a in myTasks) a.AssignedName = fullName;

        return View(new Dashboard(
            new DashboardStats(stats.Clients, stats.Contacts),
            totals.Select(t => new StageTotal(t.Stage, t.Count, t.Total)).ToList(),
            myTasks));
    }

    [AllowAnonymous, IgnoreAntiforgeryToken, ResponseCache(Duration = 0, NoStore = true)]
    public IActionResult Error() => View(new ErrorViewModel { RequestId = System.Diagnostics.Activity.Current?.Id ?? HttpContext.TraceIdentifier });
}
