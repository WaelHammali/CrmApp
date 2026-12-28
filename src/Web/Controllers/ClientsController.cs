using CrmApp.Models;
using CrmApp.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CrmApp.Controllers;

public class ClientsController(ICrmClient crm, IIdentityClient identity) : Controller
{
    public async Task<IActionResult> Index(string? q)
    {
        ViewData["q"] = q;
        return View(await crm.SearchClientsAsync(q));
    }

    public async Task<IActionResult> Details(int id)
    {
        var client = await crm.GetClientAsync(id);
        if (client is null) return NotFound();
        var contacts = await crm.ContactsForClientAsync(id);
        var deals = await crm.OpportunitiesForClientAsync(id);
        var tasks = await crm.ActivitiesForClientAsync(id);

        var users = (await identity.GetAllAsync()).ToDictionary(u => u.Id, u => u.FullName);
        foreach (var o in deals) o.OwnerName = users.GetValueOrDefault(o.OwnerId, "(unknown)");
        foreach (var a in tasks) a.AssignedName = users.GetValueOrDefault(a.AssignedToId, "(unknown)");

        return View(new ClientDetails(client, contacts, deals, tasks));
    }

    [HttpGet]
    public IActionResult Create() => View("Form", new Client());

    [HttpPost]
    public async Task<IActionResult> Create(Client m)
    {
        m.Id = 0;
        if (!ModelState.IsValid) return View("Form", m);
        var created = await crm.AddClientAsync(m);
        return RedirectToAction(nameof(Details), new { id = created.Id });
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var client = await crm.GetClientAsync(id);
        return client is null ? NotFound() : View("Form", client);
    }

    [HttpPost]
    public async Task<IActionResult> Edit(int id, Client m)
    {
        m.Id = id;
        if (!ModelState.IsValid) return View("Form", m);
        await crm.UpdateClientAsync(id, m);
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost, Authorize(Roles = Roles.Admin)]
    public async Task<IActionResult> Delete(int id)
    {
        if (await crm.GetClientAsync(id) is null) return NotFound();
        await crm.DeleteClientAsync(id);
        return RedirectToAction(nameof(Index));
    }
}
