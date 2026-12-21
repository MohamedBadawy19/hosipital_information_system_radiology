
using HospitalSystem.Models;
using HospitalSystem.Models.ViewModels;
using HospitalSystem.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.Security.Claims;

namespace HospitalSystem.Controllers;

[Authorize]
public class VisitsController(IVisitService visitService) : Controller
{
    // Get the authenticated user's ID.
    private int? GetCurrentUserId()
    {
        var userIdValue = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (int.TryParse(userIdValue, out int userId))
            return userId;

        return null;
    }

    // --------------------------------------------------
    // 1. Display patient visit history
    // --------------------------------------------------

    [HttpGet]
    [Authorize(Roles = "Staff,Doctor,Admin")]
    public async Task<IActionResult> Index(int patientId)
    {
        if (patientId <= 0)
            return BadRequest();

        IReadOnlyList<Visit> visits;

        if (User.IsInRole("Doctor"))
        {
            var userId = GetCurrentUserId();

            if (!userId.HasValue)
                return Forbid();

            bool canAccess = await visitService.CanDoctorAccessPatientAsync(
                patientId, userId.Value);

            if (!canAccess)
                return Forbid();

            visits = await visitService.GetPatientHistoryForDoctorAsync(
                patientId, userId.Value);
        }
        else
        {
            visits = await visitService.GetPatientHistoryAsync(patientId);
        }

        ViewBag.PatientId = patientId;

        return View(visits);
    }


    // --------------------------------------------------
    // 2. Display Create form
    // --------------------------------------------------

    [HttpGet]
    [Authorize(Roles = "Staff,Doctor,Admin")]
    public async Task<IActionResult> Create(int? patientId)
    {
        var model = new VisitFormViewModel();

        if (User.IsInRole("Doctor"))
        {
            var userId = GetCurrentUserId();

            if (!userId.HasValue)
                return Forbid();

            if (patientId.HasValue)
            {
                if (patientId.Value <= 0)
                    return BadRequest();

                bool canAccess =
                    await visitService.CanDoctorAccessPatientAsync(
                        patientId.Value, userId.Value);

                if (!canAccess)
                    return Forbid();

                model.PatientId = patientId.Value;
            }

            // Doctors do not select their own DoctorId.
            // The service assigns it from their authenticated account.
            model.DoctorId = 0;
        }
        else
        {
            if (patientId.HasValue)
                model.PatientId = patientId.Value;
        }

        await PopulateDropdownsAsync(model);

        return View(model);
    }


    // --------------------------------------------------
    // 3. Process Create form
    // --------------------------------------------------

    [HttpPost]
    [Authorize(Roles = "Staff,Doctor,Admin")]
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

        bool created;

        if (User.IsInRole("Doctor"))
        {
            var userId = GetCurrentUserId();

            if (!userId.HasValue)
                return Forbid();

            // The service derives DoctorId from the authenticated user.
            created = await visitService.CreateForDoctorAsync(
                visit, userId.Value);
        }
        else
        {
            created = await visitService.CreateAsync(visit);
        }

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


    // --------------------------------------------------
    // 4. Display Edit form
    // --------------------------------------------------

    [HttpGet]
    [Authorize(Roles = "Staff,Doctor,Admin")]
    public async Task<IActionResult> Edit(int id)
    {
        Visit? visit;

        if (User.IsInRole("Doctor"))
        {
            var userId = GetCurrentUserId();

            if (!userId.HasValue)
                return Forbid();

            // Only retrieve visits belonging to this doctor.
            visit = await visitService.GetByIdForDoctorAsync(
                id, userId.Value);
        }
        else
        {
            visit = await visitService.GetByIdAsync(id);
        }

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

        await PopulateDropdownsAsync(model, id);

        return View(model);
    }


    // --------------------------------------------------
    // 5. Process Edit form
    // --------------------------------------------------

    [HttpPost]
    [Authorize(Roles = "Staff,Doctor,Admin")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        int id, VisitFormViewModel model)
    {
        if (id != model.VisitId)
            return BadRequest();

        if (!ModelState.IsValid)
        {
            await PopulateDropdownsAsync(model, id);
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

        bool updated;

        if (User.IsInRole("Doctor"))
        {
            var userId = GetCurrentUserId();

            if (!userId.HasValue)
                return Forbid();

            // The service checks ownership and preserves the
            // original PatientId and DoctorId.
            updated = await visitService.UpdateForDoctorAsync(
                visit, userId.Value);
        }
        else
        {
            updated = await visitService.UpdateAsync(visit);
        }

        if (!updated)
        {
            ModelState.AddModelError(
                string.Empty,
                "The visit could not be updated. Please check the selected patient, doctor, and appointment.");

            await PopulateDropdownsAsync(model, id);
            return View(model);
        }

        TempData["Success"] = "Visit updated successfully.";

        return RedirectToAction(
            nameof(Index),
            new { patientId = model.PatientId });
    }


    // --------------------------------------------------
    // 6. Delete a visit
    // --------------------------------------------------

    [HttpPost]
    [Authorize(Roles = "Staff,Doctor,Admin")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        int patientId;
        bool deleted;

        if (User.IsInRole("Doctor"))
        {
            var userId = GetCurrentUserId();

            if (!userId.HasValue)
                return Forbid();

            // This returns null if the visit belongs to another doctor.
            var visit = await visitService.GetByIdForDoctorAsync(
                id, userId.Value);

            if (visit == null)
                return NotFound();

            patientId = visit.PatientId;

            deleted = await visitService.DeleteForDoctorAsync(
                id, userId.Value);
        }
        else
        {
            var visit = await visitService.GetByIdAsync(id);

            if (visit == null)
                return NotFound();

            patientId = visit.PatientId;

            deleted = await visitService.DeleteAsync(id);
        }

        if (!deleted)
        {
            TempData["Error"] = "The visit could not be deleted.";

            return RedirectToAction(
                nameof(Index), new { patientId });
        }

        TempData["Success"] = "Visit deleted successfully.";

        return RedirectToAction(
            nameof(Index), new { patientId });
    }


    // --------------------------------------------------
    // 7. Populate dropdown lists
    // --------------------------------------------------

    private async Task PopulateDropdownsAsync(
        VisitFormViewModel model,
        int? visitId = null)
    {
        IReadOnlyList<Patient> patients;

    if (User.IsInRole("Doctor"))
    {
        var userId = GetCurrentUserId();

        if (!userId.HasValue)
            return;

        // Doctors only see patients they are authorized to access.
        patients = await visitService
            .GetPatientsForDoctorSelectionAsync(userId.Value);

        // Doctors do not select a doctor.
        model.Doctors = new List<SelectListItem>();
    }
    else
    {
       
    
            patients = await visitService.GetPatientsForSelectionAsync();

            var doctors = await visitService.GetDoctorsForSelectionAsync();

            model.Doctors = doctors.Select(d => new SelectListItem
            {
                Value = d.DoctorId.ToString(),
                Text = d.User?.FullName ?? $"Doctor #{d.DoctorId}",
                Selected = d.DoctorId == model.DoctorId
            }).ToList();
        }

        model.Patients = patients.Select(p => new SelectListItem
        {
            Value = p.PatientId.ToString(),
            Text = p.FullName,
            Selected = p.PatientId == model.PatientId
        }).ToList();

        // For Edit: include booked appointments and the appointment
        // already associated with the existing visit.
        var appointments = visitId.HasValue
            ? await visitService.GetAppointmentsForEditAsync(visitId.Value)
            : await visitService.GetAppointmentsForSelectionAsync();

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
}
