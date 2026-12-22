using System.Security.Claims;
using HospitalSystem.Models.ViewModels;
using HospitalSystem.Security;
using HospitalSystem.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HospitalSystem.Controllers;

[Authorize(Policy = Policies.ClinicalUsers)]
public class PatientFilesController(IPatientFileService files) : Controller
{
    private int UserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    private int? DoctorUserId => User.IsInRole("Doctor") ? UserId : null;

    [HttpGet]
    public async Task<IActionResult> Index(int patientId)
    {
        if (DoctorUserId is int docUserId && !await files.CanDoctorAccessPatientAsync(patientId, docUserId))
            return Forbid();

        ViewBag.PatientId = patientId;
        return View(await files.GetForPatientAsync(patientId, DoctorUserId));
    }

    [HttpPost, ValidateAntiForgeryToken]
    [RequestSizeLimit(25 * 1024 * 1024)]
    public async Task<IActionResult> Upload(FileUploadViewModel model)
    {
        var error = ModelState.IsValid
            ? await files.UploadAsync(model, UserId, DoctorUserId)
            : "Choose a file and a category.";

        TempData[error == null ? "Success" : "Error"] = error ?? "File uploaded.";

        return model.ScanRequestId.HasValue
            ? RedirectToAction("Details", "ScanRequests", new { id = model.ScanRequestId })
            : RedirectToAction(nameof(Index), new { patientId = model.PatientId });
    }

    [HttpGet]
    public async Task<IActionResult> Download(int id)
    {
        var file = await files.OpenAsync(id, UserId, DoctorUserId);
        if (file == null)
            return NotFound();

        Response.Headers["X-Content-Type-Options"] = "nosniff";
        return File(file.Value.Content, file.Value.ContentType, file.Value.OriginalName);
    }
}