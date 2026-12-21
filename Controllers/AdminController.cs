using HospitalSystem.Models;
using HospitalSystem.Models.ViewModels;
using HospitalSystem.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HospitalSystem.Controllers;

[Authorize(Roles = "Admin")]
public sealed class AdminController(IDashboardService dashboard, IContactService contacts, IAuditService audit) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Dashboard(CancellationToken token) => View(await dashboard.GetAsync(token));

    [HttpGet]
    public async Task<IActionResult> Messages(CancellationToken token) => View(await contacts.GetMessagesAsync(token));

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkRead(int id, CancellationToken token)
    {
        if (!await contacts.MarkReadAsync(id, token)) return NotFound();
        return RedirectToAction(nameof(Messages));
    }

    [HttpGet]
    public async Task<IActionResult> Audit(int page = 1, CancellationToken token = default)
    {
        return View(await audit.GetPageAsync(page, 25, token));
    }
}
