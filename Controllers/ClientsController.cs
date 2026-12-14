using CrmApp.Data;
using CrmApp.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CrmApp.Controllers;

public class ClientsController(ClientRepository clients, ContactRepository contacts,
    OpportunityRepository deals, ActivityRepository activities) : Controller
{
    public async Task<IActionResult> Index(string? q)
    {
        ViewData["q"] = q;
        return View(await clients.SearchAsync(q));
    }

    public async Task<IActionResult> Details(int id)
    {
        var client = await clients.GetAsync(id);
        return client is null ? NotFound() : View(new ClientDetails(client,
            await contacts.ForClientAsync(id), await deals.ForClientAsync(id), await activities.ForClientAsync(id)));
    }

    [HttpGet]
    public IActionResult Create() => View("Form", new Client());

    [HttpPost]
    public async Task<IActionResult> Create(Client m)
    {
        m.Id = 0;
        if (!ModelState.IsValid) return View("Form", m);
        return RedirectToAction(nameof(Details), new { id = await clients.AddAsync(m) });
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var client = await clients.GetAsync(id);
        return client is null ? NotFound() : View("Form", client);
    }

    [HttpPost]
    public async Task<IActionResult> Edit(int id, Client m)
    {
        m.Id = id;
        if (!ModelState.IsValid) return View("Form", m);
        await clients.UpdateAsync(m);
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost, Authorize(Roles = Roles.Admin)]
    public async Task<IActionResult> Delete(int id)
    {
        await clients.DeleteAsync(id);
        return RedirectToAction(nameof(Index));
    }
}
