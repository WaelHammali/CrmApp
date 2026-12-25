using System.Security.Claims;
using CrmApp.Data;
using CrmApp.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace CrmApp.Controllers;

public class OpportunitiesController(OpportunityRepository deals, ClientRepository clients, UserRepository users) : Controller
{
    public async Task<IActionResult> Index() => View(await deals.GetAllAsync());

    [HttpGet]
    public async Task<IActionResult> Create(int clientId) =>
        await clients.GetAsync(clientId) is null ? NotFound()
            : await FormAsync(new Opportunity { ClientId = clientId, OwnerId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!) });

    [HttpPost]
    public async Task<IActionResult> Create(Opportunity m)
    {
        m.Id = 0;
        if (await clients.GetAsync(m.ClientId) is null) return NotFound();
        if (await users.GetByIdAsync(m.OwnerId) is null) ModelState.AddModelError(nameof(m.OwnerId), "Unknown user.");
        if (!ModelState.IsValid) return await FormAsync(m);
        await deals.AddAsync(m);
        return RedirectToAction("Details", "Clients", new { id = m.ClientId });
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var deal = await deals.GetAsync(id);
        return deal is null ? NotFound() : await FormAsync(deal);
    }

    [HttpPost]
    public async Task<IActionResult> Edit(int id, Opportunity m)
    {
        var existing = await deals.GetAsync(id);
        if (existing is null) return NotFound();
        (m.Id, m.ClientId) = (id, existing.ClientId);
        if (await users.GetByIdAsync(m.OwnerId) is null) ModelState.AddModelError(nameof(m.OwnerId), "Unknown user.");
        if (!ModelState.IsValid) return await FormAsync(m);
        await deals.UpdateAsync(m);
        return RedirectToAction("Details", "Clients", new { id = m.ClientId });
    }

    [HttpPost]
    public async Task<IActionResult> Move(int id, string stage)
    {
        if (!Opportunity.Stages.Contains(stage)) return BadRequest();
        await deals.SetStageAsync(id, stage);
        return RedirectToAction(nameof(Index));
    }

    private async Task<IActionResult> FormAsync(Opportunity m)
    {
        ViewData["Users"] = (await users.GetAllAsync())
            .Where(u => u.IsActive || u.Id == m.OwnerId)
            .Select(u => new SelectListItem(u.FullName, u.Id.ToString())).ToList();
        return View("Form", m);
    }
}
