using System.Security.Claims;
using CrmApp.Models;
using CrmApp.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace CrmApp.Controllers;

public class ActivitiesController(ICrmClient crm, IIdentityClient identity) : Controller
{
    private const int MaxComment = 1000;

    private int CurrentUserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    public async Task<IActionResult> Index(bool all = false)
    {
        ViewData["Tab"] = all ? "all" : "mine";
        return View(await WithNamesAsync(await crm.OpenActivitiesAsync(all ? null : CurrentUserId)));
    }

    public async Task<IActionResult> History()
    {
        ViewData["Tab"] = "history";
        return View("Index", await WithNamesAsync(await crm.DoneActivitiesAsync()));
    }

    public async Task<IActionResult> Details(int id)
    {
        var task = await crm.GetActivityAsync(id);
        if (task is null) return NotFound();
        var comments = await crm.CommentsAsync(id);
        var users = await UserNamesAsync();
        SetNames(task, users);
        foreach (var c in comments) c.AuthorName = users.GetValueOrDefault(c.AuthorId, "(unknown)");
        return View(new TaskDetails(task, comments));
    }

    [HttpPost]
    public async Task<IActionResult> Comment(int id, string? comment)
    {
        if (comment?.Length > MaxComment) return BadRequest();
        if (await crm.GetActivityAsync(id) is null) return NotFound();
        if (!string.IsNullOrWhiteSpace(comment)) await crm.AddCommentAsync(id, comment);
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    public async Task<IActionResult> Complete(int id, string? comment)
    {
        if (comment?.Length > MaxComment) return BadRequest();
        var task = await crm.GetActivityAsync(id);
        if (task is null) return NotFound();
        if (task.AssignedToId != CurrentUserId && !User.CanManageTasks()) return Forbid();
        if (!task.IsDone)
        {
            if (!string.IsNullOrWhiteSpace(comment)) await crm.AddCommentAsync(id, comment);
            await crm.CompleteActivityAsync(id);
            TempData["Message"] = $"\"{task.Subject}\" is done. You can find it in the history.";
        }
        return RedirectToAction(nameof(Index));
    }

    [HttpGet, Authorize(Roles = Roles.TaskManagers)]
    public Task<IActionResult> Create(int? clientId) => FormAsync(new Activity { ClientId = clientId ?? 0 });

    // Each chosen person gets their own copy, so everyone completes and comments on their own task.
    [HttpPost, Authorize(Roles = Roles.TaskManagers)]
    public async Task<IActionResult> Create(Activity m, int[] assignees)
    {
        (m.Id, m.IsDone) = (0, false);
        if (await crm.GetClientAsync(m.ClientId) is null) ModelState.AddModelError(nameof(m.ClientId), "Choose a client.");
        var active = (await identity.GetAllAsync()).Where(u => u.IsActive).Select(u => u.Id).ToHashSet();
        if (assignees.Length == 0) ModelState.AddModelError(nameof(m.AssignedToId), "Choose at least one person.");
        else if (!assignees.All(active.Contains)) ModelState.AddModelError(nameof(m.AssignedToId), "Unknown user.");
        if (!ModelState.IsValid) return await FormAsync(m, assignees);
        foreach (var userId in assignees.Distinct())
        {
            m.AssignedToId = userId;
            await crm.AddActivityAsync(m);
        }
        TempData["Message"] = assignees.Length == 1 ? "Task assigned." : $"Task assigned to {assignees.Distinct().Count()} people.";
        return RedirectToAction("Details", "Clients", new { id = m.ClientId });
    }

    [HttpGet, Authorize(Roles = Roles.TaskManagers)]
    public async Task<IActionResult> Edit(int id)
    {
        var activity = await crm.GetActivityAsync(id);
        return activity is null ? NotFound() : await FormAsync(activity);
    }

    [HttpPost, Authorize(Roles = Roles.TaskManagers)]
    public async Task<IActionResult> Edit(int id, Activity m)
    {
        var existing = await crm.GetActivityAsync(id);
        if (existing is null) return NotFound();
        (m.Id, m.ClientId) = (id, existing.ClientId);
        if (await identity.GetByIdAsync(m.AssignedToId) is null) ModelState.AddModelError(nameof(m.AssignedToId), "Unknown user.");
        if (!ModelState.IsValid) return await FormAsync(m);
        await crm.UpdateActivityAsync(id, m);
        return RedirectToAction(nameof(Details), new { id });
    }

    private async Task<Dictionary<int, string>> UserNamesAsync() =>
        (await identity.GetAllAsync()).ToDictionary(u => u.Id, u => u.FullName);

    private static void SetNames(Activity a, Dictionary<int, string> users)
    {
        a.AssignedName = users.GetValueOrDefault(a.AssignedToId, "(unknown)");
        if (a.CompletedById is { } by) a.CompletedByName = users.GetValueOrDefault(by, "(unknown)");
    }

    private async Task<List<Activity>> WithNamesAsync(List<Activity> tasks)
    {
        var users = await UserNamesAsync();
        foreach (var a in tasks) SetNames(a, users);
        return tasks;
    }

    private async Task<IActionResult> FormAsync(Activity m, int[]? assignees = null)
    {
        ViewData["Users"] = (await identity.GetAllAsync())
            .Where(u => u.IsActive || u.Id == m.AssignedToId)
            .Select(u => new SelectListItem(u.FullName, u.Id.ToString(), assignees?.Contains(u.Id) == true)).ToList();
        if (m.Id == 0)
            ViewData["Clients"] = (await crm.SearchClientsAsync(null))
                .Select(c => new SelectListItem(c.Name, c.Id.ToString(), c.Id == m.ClientId)).ToList();
        return View("Form", m);
    }
}
