
using HospitalSystem.Data;
using HospitalSystem.Models.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using HospitalSystem.Models;
using HospitalSystem.Services;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.Rendering;


namespace HospitalSystem.Controllers;

[Authorize]
public class PatientsController : Controller
{
    private readonly IPatientService _patients;

    public PatientsController(IPatientService patients)
    {
        _patients = patients;
    }


    [HttpGet]
    [Authorize(Roles = "Staff,Admin,Doctor")]

    public async Task<IActionResult> Index(string? search, int page = 1, int pageSize = 10)
    {
        PatientsListViewModel model;

        if (User.IsInRole("Doctor"))
        {
            var userIdValue = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (!int.TryParse(userIdValue, out var userId))
                return Forbid();

            model = await _patients.GetPatientsForDoctorAsync(
                userId, page, pageSize, search);
        }
        else
        {
            model = await _patients.GetPatientsAsync(page, pageSize, search);
        }

        return View(model);

        // - Staff sees all patients.
        // - Admin sees all patients.
        // - Doctor sees only patients with a visit or appointment with them.
        // - Patient cannot access this list.
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Staff,Admin")]
    public async Task<IActionResult> Delete(
        int id, string? search, int page = 1, int pageSize = 10)
    {
        var error = await _patients.DeleteAsync(id);
        TempData[error == null ? "Success" : "Error"] = error ?? "Patient deleted successfully.";

        return RedirectToAction(nameof(Index), new { search, page, pageSize });
    }

    [HttpGet]
    [Authorize(Roles = "Staff,Admin")]
    public IActionResult Create()
    {
        return View(new PatientFormViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Staff,Admin")]
    public async Task<IActionResult> Create(PatientFormViewModel model)
    {
        var photoError = await _patients.ValidatePhotoAsync(model.Photo);

        if (photoError != null)
            ModelState.AddModelError(nameof(model.Photo), photoError);

        if (!ModelState.IsValid)
            return View(model);

        var userId = int.Parse(
            User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        await _patients.CreateAsync(model, userId);

        TempData["Success"] = "Patient registered successfully.";

        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    [Authorize(Roles = "Staff,Admin")]
    public async Task<IActionResult> Edit(int id)
    {
        var model = await _patients.GetForEditAsync(id);

        if (model == null)
            return NotFound();

        return View(model);
    }

[HttpPost]
[ValidateAntiForgeryToken]
[Authorize(Roles = "Staff,Admin")]
public async Task<IActionResult> Edit(PatientFormViewModel model)
{
    var photoError = await _patients.ValidatePhotoAsync(model.Photo);

    if (photoError != null)
        ModelState.AddModelError(nameof(model.Photo), photoError);

    if (!ModelState.IsValid)
    {
        var existingPatient = await _patients.GetForEditAsync(model.PatientId);

        if (existingPatient == null)
            return NotFound();

        model.ExistingPhotoPath = existingPatient.ExistingPhotoPath;

        return View(model);
    }

    var updated = await _patients.UpdateAsync(model);

    if (!updated)
        return NotFound();

    TempData["Success"] = "Patient updated successfully.";

    return RedirectToAction(nameof(Index));
}

[HttpGet]
[Authorize(Roles = "Staff,Admin,Doctor")]
public async Task<IActionResult> Profile(int id, [FromServices] AppDbContext db)
{
    if (id <= 0)
        return BadRequest();

    Patient? patient;

    if (User.IsInRole("Doctor"))
    {
        var userIdValue = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (!int.TryParse(userIdValue, out var userId))
            return Forbid();

        patient = await _patients.GetWithVisitHistoryForDoctorAsync(
            id, userId);
    }
    else
    {
        patient = await _patients.GetWithVisitHistoryAsync(id);
    }

    if (patient == null)
        return NotFound();

var model = new PatientProfileViewModel
{
    Patient = patient,
    Visits = patient.Visits
        .OrderByDescending(v => v.VisitDate)
        .ToList(),
    Scans = await db.ScanRequests
        .AsNoTracking()
        .Where(s => s.PatientId == patient.PatientId)
        .OrderByDescending(s => s.RequestedAt)
        .ToListAsync()
};

    return View(model);
}

// GET: Display the linking form
[HttpGet]
[Authorize(Roles = "Staff,Admin")]
public async Task<IActionResult> LinkAccount()
{
    var model = new LinkPatientAccountViewModel();
    await PopulateLinkingOptionsAsync(model);

    return View(model);
}

// POST: Link the selected account
[HttpPost]
[Authorize(Roles = "Staff,Admin")]
[ValidateAntiForgeryToken]
public async Task<IActionResult> LinkAccount(LinkPatientAccountViewModel model)
{
    if (!ModelState.IsValid)
    {
        await PopulateLinkingOptionsAsync(model);
        return View(model);
    }

    var linked = await _patients.LinkAccountAsync(
        model.PatientId,
        model.UserId);

    if (!linked)
    {
        ModelState.AddModelError(
            string.Empty,
            "The account could not be linked. The patient or account may already be linked, or the account may be invalid.");

        await PopulateLinkingOptionsAsync(model);
        return View(model);
    }

    TempData["Success"] = "Patient account linked successfully.";

    return RedirectToAction(nameof(Profile), new { id = model.PatientId });
}

private async Task PopulateLinkingOptionsAsync(
    LinkPatientAccountViewModel model)
{
    var patients = await _patients.GetUnlinkedPatientsAsync();

    var accounts = await _patients.GetUnlinkedPatientAccountsAsync();

    model.Patients = patients.Select(p => new SelectListItem
    {
        Value = p.PatientId.ToString(),
        Text = $"{p.FullName} (Patient ID: {p.PatientId})"
    }).ToList();

    model.PatientAccounts = accounts.Select(u => new SelectListItem
    {
        Value = u.UserId.ToString(),
        Text = $"{u.FullName} ({u.Email})"
    }).ToList();
}

[HttpGet]
[Authorize(Roles = "Patient")]
public async Task<IActionResult> MyProfile([FromServices] AppDbContext db)
{
    var userIdValue = User.FindFirstValue(ClaimTypes.NameIdentifier);

    if (!int.TryParse(userIdValue, out var userId))
        return Forbid();

    var patient = await _patients.GetWithVisitHistoryForUserAsync(userId);

    if (patient == null)
    {
      return View("NoRecord");
    }

var model = new PatientProfileViewModel
{
    Patient = patient,
    Visits = patient.Visits
        .OrderByDescending(v => v.VisitDate)
        .ToList(),
    Scans = await db.ScanRequests
        .AsNoTracking()
        .Where(s => s.PatientId == patient.PatientId)
        .OrderByDescending(s => s.RequestedAt)
        .ToListAsync()
};

    return View("Profile", model);
}

}


