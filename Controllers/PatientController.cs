
using HospitalSystem.Data;
using HospitalSystem.Models.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using HospitalSystem.Models;
using HospitalSystem.Services;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using HospitalSystem.Security;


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
    public async Task<IActionResult> Index(int page = 1, int pageSize = 10)
    {
        var model = await _patients.GetPatientsAsync(page, pageSize, Current());

        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var profile = await _patients.GetProfileAsync(id, Current());
        return profile is null ? NotFound() : View(profile);
    }

    [HttpGet]
    [Authorize(Roles = "Patient")]
    public async Task<IActionResult> MyProfile()
    {
        var profile = await _patients.GetMyProfileAsync(Current());
        return profile is null ? NotFound("No patient record is linked to this account.") : View("Details", profile);
    }

    [HttpPost, Authorize(Roles = "Staff,Admin")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(
        int id, int page = 1, int pageSize = 10)
    {
        await _patients.DeleteAsync(id);

        return RedirectToAction(nameof(Index), new { page, pageSize });
    }

    [HttpGet, Authorize(Roles = "Staff,Admin")]
    public IActionResult Create()
    {
        return View(new PatientFormViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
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
    public async Task<IActionResult> Edit(int id)
    {
        var model = await _patients.GetForEditAsync(id);

        if (model == null)
            return NotFound();

        return View(model);
    }

[HttpPost, Authorize(Roles = "Staff,Admin")]
[ValidateAntiForgeryToken]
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

    private CurrentUser Current() => new(int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!), Enum.Parse<UserRole>(User.FindFirstValue(ClaimTypes.Role)!));
}
