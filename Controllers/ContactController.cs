
using HospitalSystem.Models;
using HospitalSystem.Services;
using HospitalSystem.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HospitalSystem.Controllers;

[Authorize]
public class ContactController : Controller
{
    private readonly IContactMessageService _contactService;

    public ContactController(IContactMessageService contactService)
    {
        _contactService = contactService;
    }

    // GET: /Contact
    // Visitors can access the contact form without signing in.
    [HttpGet]
    [AllowAnonymous]
    public IActionResult Index()
    {
        return View(new ContactMessageViewModel());
    }

    // POST: /Contact
    // Submit a new contact message.
    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(ContactMessageViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var contactMessage = new ContactMessage
        {
            Name = model.Name,
            Email = model.Email,
            Subject = model.Subject,
            Message = model.Message
        };

        await _contactService.CreateAsync(contactMessage);

        TempData["Success"] =
            "Your message has been submitted successfully.";

        return RedirectToAction(nameof(Index));
    }

    // GET: /Contact/Inbox
    // Only staff and administrators can access the inbox.
    [HttpGet]
    [Authorize(Roles = "Staff,Admin")]
    public async Task<IActionResult> Inbox(int page = 1, int pageSize = 10)
    {
        var messages = await _contactService.GetAllAsync(page, pageSize);

        return View(messages);
    }

    // GET: /Contact/Details/5
    [HttpGet]
    [Authorize(Roles = "Staff,Admin")]
    public async Task<IActionResult> Details(int id)
    {
        var message = await _contactService.GetByIdAsync(id);

        if (message == null)
            return NotFound();

        return View(message);
    }

    // POST: /Contact/MarkAsRead/5
    [HttpPost]
    [Authorize(Roles = "Staff,Admin")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkAsRead(int id)
    {
        var updated = await _contactService.MarkAsReadAsync(id);

        if (!updated)
            return NotFound();

        TempData["Success"] = "Message marked as read.";

        return RedirectToAction(nameof(Details), new { id });
    }
}
