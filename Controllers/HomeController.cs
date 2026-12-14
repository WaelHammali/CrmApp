using System.Security.Claims;
using CrmApp.Data;
using CrmApp.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CrmApp.Controllers;

public class HomeController(ClientRepository clients, OpportunityRepository deals, ActivityRepository activities) : Controller
{
    public async Task<IActionResult> Index() => View(new Dashboard(
        await clients.StatsAsync(),
        await deals.TotalsAsync(),
        await activities.OpenAsync(int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!))));

    [AllowAnonymous, IgnoreAntiforgeryToken, ResponseCache(Duration = 0, NoStore = true)]
    public IActionResult Error() => View(new ErrorViewModel { RequestId = System.Diagnostics.Activity.Current?.Id ?? HttpContext.TraceIdentifier });
}
