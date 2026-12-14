using CrmApp.Data;
using CrmApp.Models;
using Microsoft.AspNetCore.Mvc;

namespace CrmApp.Controllers;

public class ContactsController(ContactRepository contacts, ClientRepository clients) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Create(int clientId) =>
        await clients.GetAsync(clientId) is null ? NotFound() : View("Form", new Contact { ClientId = clientId });

    [HttpPost]
    public async Task<IActionResult> Create(Contact m)
    {
        m.Id = 0;
        if (await clients.GetAsync(m.ClientId) is null) return NotFound();
        if (!ModelState.IsValid) return View("Form", m);
        await contacts.AddAsync(m);
        return BackTo(m.ClientId);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var contact = await contacts.GetAsync(id);
        return contact is null ? NotFound() : View("Form", contact);
    }

    [HttpPost]
    public async Task<IActionResult> Edit(int id, Contact m)
    {
        var existing = await contacts.GetAsync(id);
        if (existing is null) return NotFound();
        (m.Id, m.ClientId) = (id, existing.ClientId);
        if (!ModelState.IsValid) return View("Form", m);
        await contacts.UpdateAsync(m);
        return BackTo(m.ClientId);
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int id)
    {
        var contact = await contacts.GetAsync(id);
        if (contact is null) return NotFound();
        await contacts.DeleteAsync(id);
        return BackTo(contact.ClientId);
    }

    private IActionResult BackTo(int clientId) => RedirectToAction("Details", "Clients", new { id = clientId });
}
