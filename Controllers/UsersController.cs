using System.Security.Claims;
using CrmApp.Data;
using CrmApp.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

namespace CrmApp.Controllers;

[Authorize(Roles = Roles.Admin)]
public class UsersController(UserRepository users, TokenRepository tokens, IPasswordHasher<User> hasher) : Controller
{
    public async Task<IActionResult> Index() => View(await users.GetAllAsync());

    [HttpGet]
    public IActionResult Create() => View("Form", new UserForm());

    [HttpPost]
    public async Task<IActionResult> Create(UserForm f)
    {
        f.Id = 0;
        if (string.IsNullOrEmpty(f.Password)) ModelState.AddModelError(nameof(f.Password), "Password is required.");
        if (!ModelState.IsValid) return View("Form", f);
        var user = new User { FullName = f.FullName, Email = f.Email, Role = f.Role, IsActive = f.IsActive };
        user.PasswordHash = hasher.HashPassword(user, f.Password!);
        return await SaveAsync(null, f, () => users.AddAsync(user));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var u = await users.GetByIdAsync(id);
        if (u is null) return NotFound();
        ViewData["Tokens"] = await tokens.ForUserAsync(id);
        return View("Form", new UserForm { Id = u.Id, FullName = u.FullName, Email = u.Email, Role = u.Role, IsActive = u.IsActive });
    }

    [HttpPost]
    public async Task<IActionResult> Edit(int id, UserForm f)
    {
        var user = await users.GetByIdAsync(id);
        if (user is null) return NotFound();
        f.Id = id;
        // An administrator cannot lock themselves out.
        if (id.ToString() == User.FindFirstValue(ClaimTypes.NameIdentifier) && (!f.IsActive || f.Role != Roles.Admin))
            ModelState.AddModelError("", "You cannot deactivate or demote your own account.");
        if (!ModelState.IsValid)
        {
            ViewData["Tokens"] = await tokens.ForUserAsync(id);
            return View("Form", f);
        }
        (user.FullName, user.Email, user.Role, user.IsActive) = (f.FullName, f.Email, f.Role, f.IsActive);
        if (!string.IsNullOrEmpty(f.Password)) user.PasswordHash = hasher.HashPassword(user, f.Password);
        return await SaveAsync(id, f, () => users.UpdateAsync(user));
    }

    [HttpPost]
    public async Task<IActionResult> GenerateToken(int userId, string label)
    {
        if (await users.GetByIdAsync(userId) is null) return NotFound();
        if (string.IsNullOrWhiteSpace(label)) label = "Token";
        TempData["NewToken"] = await tokens.GenerateAsync(userId, label);
        return RedirectToAction(nameof(Edit), new { id = userId });
    }

    [HttpPost]
    public async Task<IActionResult> RevokeToken(int id, int userId)
    {
        await tokens.RevokeAsync(id, userId);
        return RedirectToAction(nameof(Edit), new { id = userId });
    }

    private async Task<IActionResult> SaveAsync(int? id, UserForm f, Func<Task> save)
    {
        try { await save(); }
        catch (SqlException e) when (e.Number is 2601 or 2627)
        {
            ModelState.AddModelError(nameof(f.Email), "This email is already used.");
            if (id is not null) ViewData["Tokens"] = await tokens.ForUserAsync(id.Value);
            return View("Form", f);
        }
        return RedirectToAction(nameof(Index));
    }
}
