using System.Security.Claims;
using HospitalSystem.Models.ViewModels;
using HospitalSystem.Security;
using HospitalSystem.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HospitalSystem.Controllers;

[Authorize]
public sealed class PatientFilesController(IPatientFileService files, IFileStorageService storage) : Controller
{
    [HttpGet, Authorize(Roles = "Staff,Admin")]
    public IActionResult Upload(int patientId, int? scanRequestId) => View(new PatientFileUploadViewModel { PatientId = patientId, ScanRequestId = scanRequestId });

    [HttpPost, Authorize(Roles = "Staff,Admin"), ValidateAntiForgeryToken, RequestSizeLimit(26_214_400), RequestFormLimits(MultipartBodyLengthLimit = 26_214_400)]
    public async Task<IActionResult> Upload(PatientFileUploadViewModel model, CancellationToken token)
    {
        if (!ModelState.IsValid) return View(model);
        var result = await files.UploadAsync(model.PatientId, model.ScanRequestId, model.Category, model.File, Current(), token);
        if (result.File is null)
        {
            ModelState.AddModelError(nameof(model.File), result.Error ?? "Upload failed.");
            return View(model);
        }
        TempData["Success"] = "File uploaded securely.";
        return RedirectToAction("Index", "ScanRequests");
    }

    [HttpGet]
    public async Task<IActionResult> Download(int id, CancellationToken token)
    {
        var file = await files.FindForDownloadAsync(id, Current(), token);
        if (file is null) return NotFound();
        Response.Headers["X-Content-Type-Options"] = "nosniff";
        return PhysicalFile(storage.GetPath(file.StoredName), file.ContentType, file.OriginalName);
    }

    private CurrentUser Current() => new(int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!), Enum.Parse<Models.UserRole>(User.FindFirstValue(ClaimTypes.Role)!));
}
