using System.Security.Claims;
using HospitalSystem.Models;
using HospitalSystem.Models.ViewModels;
using HospitalSystem.Security;
using HospitalSystem.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HospitalSystem.Controllers;

//Handles user account management, mainly for administrators

[Authorize(Policy = Policies.AdminOnly)]
public class UsersController(IUserAdminService users) : Controller
{

    //Displays the list of registered users.
    [HttpGet]
    public async Task<IActionResult> Index(string? search, UserRole? role, int page = 1, int pageSize = 10)
    {
        var model = await users.GetUsersAsync(search, role, page, pageSize);
        return View(model);
    }

    [HttpGet]
    public IActionResult Create()
    {
        return View(new CreateUserViewModel());
    }
    
    //Allows administrators to create accounts.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateUserViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var actingUserId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var result = await users.CreateInternalUserAsync(model, actingUserId);

        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.Error ?? "The account could not be created.");
            return View(model);
        }

        TempData["Success"] = $"Account created for {model.FullName.Trim()}.";
        return RedirectToAction(nameof(Index));
    }
    
    //Allows administrators to activate or deactivate accounts.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetActive(int id, bool isActive, string? search, UserRole? role, int page = 1)
    {
        var actingUserId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var result = await users.SetActiveAsync(id, isActive, actingUserId);

        if (result.Succeeded)
            TempData["Success"] = isActive ? "Account activated." : "Account deactivated.";
        else
            TempData["Error"] = result.Error;

        return RedirectToAction(nameof(Index), new { search, role, page });
    }
}
