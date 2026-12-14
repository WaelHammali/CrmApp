using System.Security.Claims;
using CrmApp.Data;
using CrmApp.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace CrmApp.Controllers;

public class ActivitiesController(ActivityRepository activities, ClientRepository clients, UserRepository users) : Controller
{
    private int CurrentUserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    public async Task<IActionResult> Index(bool all = false)
    {
        ViewData["All"] = all;
        return View(await activities.OpenAsync(all ? null : CurrentUserId));
    }

    [HttpGet]
    public async Task<IActionResult> Create(int clientId) =>
        await clients.GetAsync(clientId) is null ? NotFound()
            : await FormAsync(new Activity { ClientId = clientId, AssignedToId = CurrentUserId });

    [HttpPost]
    public async Task<IActionResult> Create(Activity m)
    {
        m.Id = 0;
        if (await clients.GetAsync(m.ClientId) is null) return NotFound();
        if (await users.GetByIdAsync(m.AssignedToId) is null) ModelState.AddModelError(nameof(m.AssignedToId), "Unknown user.");
        if (!ModelState.IsValid) return await FormAsync(m);
        await activities.AddAsync(m);
        return RedirectToAction("Details", "Clients", new { id = m.ClientId });
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var activity = await activities.GetAsync(id);
        return activity is null ? NotFound() : await FormAsync(activity);
    }

    [HttpPost]
    public async Task<IActionResult> Edit(int id, Activity m)
    {
        var existing = await activities.GetAsync(id);
        if (existing is null) return NotFound();
        (m.Id, m.ClientId) = (id, existing.ClientId);
        if (await users.GetByIdAsync(m.AssignedToId) is null) ModelState.AddModelError(nameof(m.AssignedToId), "Unknown user.");
        if (!ModelState.IsValid) return await FormAsync(m);
        await activities.UpdateAsync(m);
        return RedirectToAction("Details", "Clients", new { id = m.ClientId });
    }

    [HttpPost]
    public async Task<IActionResult> Complete(int id, string? returnUrl)
    {
        await activities.CompleteAsync(id);
        return Url.IsLocalUrl(returnUrl) ? LocalRedirect(returnUrl) : RedirectToAction(nameof(Index));
    }

    private async Task<IActionResult> FormAsync(Activity m)
    {
        ViewData["Users"] = (await users.GetAllAsync())
            .Where(u => u.IsActive || u.Id == m.AssignedToId)
            .Select(u => new SelectListItem(u.FullName, u.Id.ToString())).ToList();
        return View("Form", m);
    }
}
