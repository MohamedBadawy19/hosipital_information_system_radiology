using HospitalSystem.Models;
using HospitalSystem.ViewModels;
using HospitalSystem.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HospitalSystem.Controllers;

[AllowAnonymous]
public sealed class ContactController(IContactService contacts) : Controller
{
    [HttpGet] public IActionResult Index() => View(new ContactMessageViewModel());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(ContactMessageViewModel model, CancellationToken token)
    {
        if (!string.IsNullOrWhiteSpace(model.Website)) return RedirectToAction(nameof(Index));
        if (!ModelState.IsValid) return View(model);
        await contacts.SubmitAsync(new ContactMessage { Name = model.Name, Email = model.Email, Subject = model.Subject, Message = model.Message }, token);
        TempData["Success"] = "Your message was sent to the department.";
        return RedirectToAction(nameof(Index));
    }
}
