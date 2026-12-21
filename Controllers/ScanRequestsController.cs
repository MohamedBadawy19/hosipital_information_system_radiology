using System.Security.Claims;
using HospitalSystem.Models;
using HospitalSystem.Models.ViewModels;
using HospitalSystem.Security;
using HospitalSystem.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HospitalSystem.Controllers;

[Authorize]
public sealed class ScanRequestsController(IScanRequestService scans) : Controller
{
    [HttpGet] public async Task<IActionResult> Index(CancellationToken token) => View(await scans.ListAsync(Current(), token));

    [HttpGet]
    [Authorize(Roles = "Doctor")]
    public async Task<IActionResult> Create(CancellationToken token) => View(await BuildFormAsync(new ScanRequestFormViewModel(), token));

    [HttpPost, Authorize(Roles = "Doctor"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ScanRequestFormViewModel model, CancellationToken token)
    {
        if (!ModelState.IsValid) return View(await BuildFormAsync(model, token));
        var result = await scans.CreateAsync(model.PatientId, model.VisitId, model.Modality, model.BodyPart, model.ClinicalNotes, Current(), token);
        if (result is null) { ModelState.AddModelError(string.Empty, "The patient or visit is invalid for this doctor."); return View(await BuildFormAsync(model, token)); }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, Authorize(Roles = "Staff,Admin"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Schedule(int id, DateTime scheduledFor, CancellationToken token) =>
        await scans.ScheduleAsync(id, scheduledFor, Current(), token) ? RedirectToAction(nameof(Index)) : BadRequest("Only a requested scan can be scheduled for a future time.");

    [HttpPost, Authorize(Roles = "Staff,Admin"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Performed(int id, CancellationToken token) =>
        await scans.MarkPerformedAsync(id, Current(), token) ? RedirectToAction(nameof(Index)) : BadRequest("Attach a scan file before marking this request performed.");

    [HttpPost, Authorize(Roles = "Doctor"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Report(int id, string report, CancellationToken token) =>
        await scans.ReportAsync(id, report, Current(), token) ? RedirectToAction(nameof(Index)) : BadRequest("The scan must be performed and the report cannot be empty.");

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id, CancellationToken token) =>
        await scans.CancelAsync(id, Current(), token) ? RedirectToAction(nameof(Index)) : BadRequest("This scan cannot be cancelled.");

    private CurrentUser Current() => new(int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!), Enum.Parse<UserRole>(User.FindFirstValue(ClaimTypes.Role)!));

    private async Task<ScanRequestFormViewModel> BuildFormAsync(ScanRequestFormViewModel model, CancellationToken token)
    {
        var patients = await scans.GetPatientsForSelectionAsync(Current(), token);
        model.Patients = patients.Select(x => new Microsoft.AspNetCore.Mvc.Rendering.SelectListItem(x.FullName, x.PatientId.ToString())).ToList();
        return model;
    }
}
