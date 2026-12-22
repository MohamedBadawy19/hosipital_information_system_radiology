using System.Security.Claims;
using HospitalSystem.Models;
using HospitalSystem.Models.ViewModels;
using HospitalSystem.Security;
using HospitalSystem.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HospitalSystem.Controllers;

[Authorize(Policy = Policies.ClinicalUsers)]
public class ScanRequestsController(IScanRequestService scans, IPatientFileService files) : Controller
{
    private int UserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    private int? DoctorUserId => User.IsInRole("Doctor") ? UserId : null;

    [HttpGet]
    public async Task<IActionResult> Index(ScanStatus? status, int? patientId, int page = 1)
    {
        return View(await scans.GetAllAsync(status, patientId, page, DoctorUserId));
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var request = await scans.GetByIdAsync(id, DoctorUserId);
        if (request == null)
            return NotFound();

        ViewBag.Files = await files.GetForScanAsync(id, DoctorUserId);
        return View(request);
    }

    [HttpGet, Authorize(Policy = Policies.DoctorOnly)]
    public async Task<IActionResult> Create(int? patientId)
    {
        var model = new ScanRequestFormViewModel { PatientId = patientId ?? 0 };
        await scans.PopulateListsAsync(model, DoctorUserId);
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Policy = Policies.DoctorOnly)]
    public async Task<IActionResult> Create(ScanRequestFormViewModel model)
    {
        if (ModelState.IsValid)
        {
            var (id, error) = await scans.CreateAsync(model, UserId);
            if (error == null)
            {
                TempData["Success"] = "Scan requested.";
                return RedirectToAction(nameof(Details), new { id });
            }
            ModelState.AddModelError(string.Empty, error);
        }

        await scans.PopulateListsAsync(model, DoctorUserId);
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Policy = Policies.StaffOrAdmin)]
    public async Task<IActionResult> Schedule(int id, DateTime? scheduledFor)
    {
        var error = scheduledFor == null
            ? "Choose a date and time."
            : await scans.ScheduleAsync(id, scheduledFor.Value, UserId);
        return BackToDetails(id, error, "Scan scheduled.");
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Policy = Policies.StaffOrAdmin)]
    public async Task<IActionResult> Perform(int id) =>
        BackToDetails(id, await scans.MarkPerformedAsync(id, UserId), "Scan marked as performed.");

    [HttpGet, Authorize(Policy = Policies.DoctorOnly)]
    public async Task<IActionResult> Report(int id)
    {
        var request = await scans.GetByIdAsync(id, DoctorUserId);
        if (request == null)
            return NotFound();
        if (request.Status != ScanStatus.Performed)
            return BackToDetails(id, "Only a performed scan can be reported.", "");

        return View(new ScanReportViewModel { ScanRequestId = id });
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Policy = Policies.DoctorOnly)]
    public async Task<IActionResult> Report(ScanReportViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var error = await scans.ReportAsync(model.ScanRequestId, model.ReportText, UserId);
        if (error != null)
        {
            ModelState.AddModelError(string.Empty, error);
            return View(model); // keeps the typed report
        }

        return BackToDetails(model.ScanRequestId, null, "Report saved.");
    }

    private RedirectToActionResult BackToDetails(int id, string? error, string success)
    {
        TempData[error == null ? "Success" : "Error"] = error ?? success;
        return RedirectToAction(nameof(Details), new { id });
    }
}
