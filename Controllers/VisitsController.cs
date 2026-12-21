using HospitalSystem.Models;
using HospitalSystem.Models.ViewModels;
using HospitalSystem.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.Security.Claims;
using HospitalSystem.Security;

namespace HospitalSystem.Controllers;

[Authorize]
public class VisitsController(IVisitService visitService) : Controller
{
    // Display the visit history of a selected patient.
    [HttpGet]
    public async Task<IActionResult> Index(int patientId)
    {
        if (patientId <= 0)
            return BadRequest();

        var visits = await visitService.GetPatientHistoryAsync(patientId, Current());

        ViewBag.PatientId = patientId;

        return View(visits);
    }

    // Display the form for creating a visit.
    [HttpGet, Authorize(Roles = "Doctor")]
    public async Task<IActionResult> Create(int? patientId)
    {
        var model = new VisitFormViewModel();

        if (patientId.HasValue)
            model.PatientId = patientId.Value;

        await PopulateDropdownsAsync(model);

        return View(model);
    }

    // Process the creation form.
    [HttpPost, Authorize(Roles = "Doctor")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(VisitFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            await PopulateDropdownsAsync(model);
            return View(model);
        }

        var visit = new Visit
        {
            PatientId = model.PatientId,
            DoctorId = model.DoctorId,
            AppointmentId = model.AppointmentId,
            VisitDate = model.VisitDate,
            VisitType = model.VisitType,
            Outcome = model.Outcome,
            Notes = model.Notes
        };

        bool created = await visitService.CreateAsync(visit, Current());

        if (!created)
        {
            ModelState.AddModelError(
                string.Empty,
                "The visit could not be created. Please check the selected patient, doctor, and appointment.");

            await PopulateDropdownsAsync(model);
            return View(model);
        }

        TempData["Success"] = "Visit created successfully.";

        return RedirectToAction(
            nameof(Index),
            new { patientId = model.PatientId });
    }

    // Display the form for editing an existing visit.
    [HttpGet, Authorize(Roles = "Doctor")]
    public async Task<IActionResult> Edit(int id)
    {
        var visit = await visitService.GetByIdAsync(id, Current());

        if (visit == null)
            return NotFound();

        var model = new VisitFormViewModel
        {
            VisitId = visit.VisitId,
            PatientId = visit.PatientId,
            DoctorId = visit.DoctorId,
            AppointmentId = visit.AppointmentId,
            VisitDate = visit.VisitDate,
            VisitType = visit.VisitType,
            Outcome = visit.Outcome,
            Notes = visit.Notes
        };

        await PopulateDropdownsAsync(model);

        return View(model);
    }

    // Process the editing form.
    [HttpPost, Authorize(Roles = "Doctor")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, VisitFormViewModel model)
    {
        if (id != model.VisitId)
            return BadRequest();

        if (!ModelState.IsValid)
        {
            await PopulateDropdownsAsync(model);
            return View(model);
        }

        var visit = new Visit
        {
            VisitId = model.VisitId,
            PatientId = model.PatientId,
            DoctorId = model.DoctorId,
            AppointmentId = model.AppointmentId,
            VisitDate = model.VisitDate,
            VisitType = model.VisitType,
            Outcome = model.Outcome,
            Notes = model.Notes
        };

        bool updated = await visitService.UpdateAsync(visit, Current());

        if (!updated)
        {
            ModelState.AddModelError(
                string.Empty,
                "The visit could not be updated. Please check the selected patient, doctor, and appointment.");

            await PopulateDropdownsAsync(model);
            return View(model);
        }

        TempData["Success"] = "Visit updated successfully.";

        return RedirectToAction(
            nameof(Index),
            new { patientId = model.PatientId });
    }

    // Delete an existing visit.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var visit = await visitService.GetByIdAsync(id, Current());

        if (visit == null)
            return NotFound();

        int patientId = visit.PatientId;

        bool deleted = await visitService.DeleteAsync(id, Current());

        if (!deleted)
        {
            TempData["Error"] = "The visit could not be deleted.";
            return RedirectToAction(nameof(Index), new { patientId });
        }

        TempData["Success"] = "Visit deleted successfully.";

        return RedirectToAction(
            nameof(Index),
            new { patientId });
    }

    // Populate the dropdown lists used by Create and Edit.
    private async Task PopulateDropdownsAsync(VisitFormViewModel model)
    {
        var patients = await visitService.GetPatientsForSelectionAsync();
        var doctors = await visitService.GetDoctorsForSelectionAsync();
        var appointments = await visitService.GetAppointmentsForSelectionAsync();

        model.Patients = patients.Select(p => new SelectListItem
        {
            Value = p.PatientId.ToString(),
            Text = p.FullName,
            Selected = p.PatientId == model.PatientId
        }).ToList();

        model.Doctors = doctors.Select(d => new SelectListItem
        {
            Value = d.DoctorId.ToString(),
            Text = d.User?.FullName ?? $"Doctor #{d.DoctorId}",
            Selected = d.DoctorId == model.DoctorId
        }).ToList();

        model.Appointments = appointments.Select(a => new SelectListItem
        {
            Value = a.AppointmentId.ToString(),
            Text = $"Appointment #{a.AppointmentId}",
            Selected = a.AppointmentId == model.AppointmentId
        }).ToList();

        model.Appointments.Insert(0, new SelectListItem
        {
            Value = "",
            Text = "No associated appointment"
        });
    }

    private CurrentUser Current() => new(int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!), Enum.Parse<UserRole>(User.FindFirstValue(ClaimTypes.Role)!));
}
