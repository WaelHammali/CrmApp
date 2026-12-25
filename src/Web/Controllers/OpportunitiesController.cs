using System.Security.Claims;
using CrmApp.Models;
using CrmApp.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace CrmApp.Controllers;

public class OpportunitiesController(ICrmClient crm, IIdentityClient identity) : Controller
{
    public async Task<IActionResult> Index()
    {
        var deals = await crm.GetOpportunitiesAsync();
        var users = (await identity.GetAllAsync()).ToDictionary(u => u.Id, u => u.FullName);
        foreach (var o in deals) o.OwnerName = users.GetValueOrDefault(o.OwnerId, "(unknown)");
        return View(deals);
    }

    [HttpGet]
    public async Task<IActionResult> Create(int clientId) =>
        await crm.GetClientAsync(clientId) is null ? NotFound()
            : await FormAsync(new Opportunity { ClientId = clientId, OwnerId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!) });

    [HttpPost]
    public async Task<IActionResult> Create(Opportunity m)
    {
        m.Id = 0;
        if (await crm.GetClientAsync(m.ClientId) is null) return NotFound();
        if (await identity.GetByIdAsync(m.OwnerId) is null) ModelState.AddModelError(nameof(m.OwnerId), "Unknown user.");
        if (!ModelState.IsValid) return await FormAsync(m);
        await crm.AddOpportunityAsync(m);
        return RedirectToAction("Details", "Clients", new { id = m.ClientId });
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var deal = await crm.GetOpportunityAsync(id);
        return deal is null ? NotFound() : await FormAsync(deal);
    }

    [HttpPost]
    public async Task<IActionResult> Edit(int id, Opportunity m)
    {
        var existing = await crm.GetOpportunityAsync(id);
        if (existing is null) return NotFound();
        (m.Id, m.ClientId) = (id, existing.ClientId);
        if (await identity.GetByIdAsync(m.OwnerId) is null) ModelState.AddModelError(nameof(m.OwnerId), "Unknown user.");
        if (!ModelState.IsValid) return await FormAsync(m);
        await crm.UpdateOpportunityAsync(id, m);
        return RedirectToAction("Details", "Clients", new { id = m.ClientId });
    }

    [HttpPost]
    public async Task<IActionResult> Move(int id, string stage)
    {
        if (!Opportunity.Stages.Contains(stage)) return BadRequest();
        await crm.MoveOpportunityAsync(id, stage);
        return RedirectToAction(nameof(Index));
    }

    private async Task<IActionResult> FormAsync(Opportunity m)
    {
        ViewData["Users"] = (await identity.GetAllAsync())
            .Where(u => u.IsActive || u.Id == m.OwnerId)
            .Select(u => new SelectListItem(u.FullName, u.Id.ToString())).ToList();
        return View("Form", m);
    }
}
