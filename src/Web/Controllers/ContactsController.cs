using CrmApp.Models;
using CrmApp.Services;
using Microsoft.AspNetCore.Mvc;

namespace CrmApp.Controllers;

public class ContactsController(ICrmClient crm) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Create(int clientId) =>
        await crm.GetClientAsync(clientId) is null ? NotFound() : View("Form", new Contact { ClientId = clientId });

    [HttpPost]
    public async Task<IActionResult> Create(Contact m)
    {
        m.Id = 0;
        if (await crm.GetClientAsync(m.ClientId) is null) return NotFound();
        if (!ModelState.IsValid) return View("Form", m);
        await crm.AddContactAsync(m);
        return BackTo(m.ClientId);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var contact = await crm.GetContactAsync(id);
        return contact is null ? NotFound() : View("Form", contact);
    }

    [HttpPost]
    public async Task<IActionResult> Edit(int id, Contact m)
    {
        var existing = await crm.GetContactAsync(id);
        if (existing is null) return NotFound();
        (m.Id, m.ClientId) = (id, existing.ClientId);
        if (!ModelState.IsValid) return View("Form", m);
        await crm.UpdateContactAsync(id, m);
        return BackTo(m.ClientId);
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int id)
    {
        var contact = await crm.GetContactAsync(id);
        if (contact is null) return NotFound();
        await crm.DeleteContactAsync(id);
        return BackTo(contact.ClientId);
    }

    private IActionResult BackTo(int clientId) => RedirectToAction("Details", "Clients", new { id = clientId });
}
