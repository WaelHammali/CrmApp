using CrmApp.Models;
using CrmApp.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CrmApp.Controllers;

[Authorize(Roles = Roles.Admin)]
public class AdminController(IAuditClient audit, IHealthClient health) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Audit(AuditSearchForm f)
    {
        // "To" is a calendar date picked by the admin; include the whole day by rolling to the next midnight.
        var to = f.To?.AddDays(1);
        var entries = await audit.SearchAsync(f.ActorEmail, f.EventType, f.From, to, f.Success);
        ViewData["Filters"] = f;
        return View(entries);
    }

    [HttpGet]
    public async Task<IActionResult> Health()
    {
        var statuses = await health.CheckAllAsync();
        return View(statuses);
    }
}
