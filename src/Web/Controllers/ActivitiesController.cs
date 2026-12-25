using System.Security.Claims;
using CrmApp.Models;
using CrmApp.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace CrmApp.Controllers;

public class ActivitiesController(ICrmClient crm, IIdentityClient identity) : Controller
{
    private int CurrentUserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    public async Task<IActionResult> Index(bool all = false)
    {
        ViewData["All"] = all;
        var tasks = await crm.OpenActivitiesAsync(all ? null : CurrentUserId);
        var users = (await identity.GetAllAsync()).ToDictionary(u => u.Id, u => u.FullName);
        foreach (var a in tasks) a.AssignedName = users.GetValueOrDefault(a.AssignedToId, "(unknown)");
        return View(tasks);
    }

    [HttpGet]
    public async Task<IActionResult> Create(int clientId) =>
        await crm.GetClientAsync(clientId) is null ? NotFound()
            : await FormAsync(new Activity { ClientId = clientId, AssignedToId = CurrentUserId });

    [HttpPost]
    public async Task<IActionResult> Create(Activity m)
    {
        m.Id = 0;
        if (await crm.GetClientAsync(m.ClientId) is null) return NotFound();
        if (await identity.GetByIdAsync(m.AssignedToId) is null) ModelState.AddModelError(nameof(m.AssignedToId), "Unknown user.");
        if (!ModelState.IsValid) return await FormAsync(m);
        await crm.AddActivityAsync(m);
        return RedirectToAction("Details", "Clients", new { id = m.ClientId });
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var activity = await crm.GetActivityAsync(id);
        return activity is null ? NotFound() : await FormAsync(activity);
    }

    [HttpPost]
    public async Task<IActionResult> Edit(int id, Activity m)
    {
        var existing = await crm.GetActivityAsync(id);
        if (existing is null) return NotFound();
        (m.Id, m.ClientId) = (id, existing.ClientId);
        if (await identity.GetByIdAsync(m.AssignedToId) is null) ModelState.AddModelError(nameof(m.AssignedToId), "Unknown user.");
        if (!ModelState.IsValid) return await FormAsync(m);
        await crm.UpdateActivityAsync(id, m);
        return RedirectToAction("Details", "Clients", new { id = m.ClientId });
    }

    [HttpPost]
    public async Task<IActionResult> Complete(int id, string? returnUrl)
    {
        await crm.CompleteActivityAsync(id);
        return Url.IsLocalUrl(returnUrl) ? LocalRedirect(returnUrl) : RedirectToAction(nameof(Index));
    }

    private async Task<IActionResult> FormAsync(Activity m)
    {
        ViewData["Users"] = (await identity.GetAllAsync())
            .Where(u => u.IsActive || u.Id == m.AssignedToId)
            .Select(u => new SelectListItem(u.FullName, u.Id.ToString())).ToList();
        return View("Form", m);
    }
}
