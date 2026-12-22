using System.Security.Claims;
using HospitalSystem.Models;
using HospitalSystem.Models.ViewModels;
using HospitalSystem.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace HospitalSystem.Controllers;

[Authorize(Roles = "Staff,Doctor,Admin")]
public class VisitsController(IVisitService visits) : Controller
{
    private int CurrentUserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    private int? DoctorUserId => User.IsInRole("Doctor") ? CurrentUserId : null;

    [HttpGet]
    public async Task<IActionResult> Index(int patientId)
    {
        if (patientId <= 0)
            return BadRequest();
        if (DoctorUserId is int userId && !await visits.CanDoctorAccessPatientAsync(patientId, userId))
            return Forbid();

        ViewBag.PatientId = patientId;
        return View(await visits.GetPatientHistoryAsync(patientId));
    }

    // With appointmentId: from an appointment. Without: walk-in.
    [HttpGet]
    public async Task<IActionResult> Create(int? appointmentId, int? patientId)
    {
        var model = new VisitFormViewModel { PatientId = patientId ?? 0, VisitDate = Minute(DateTime.Now) };

        if (appointmentId is int id)
        {
            var appointment = await visits.GetAppointmentForVisitAsync(id, DoctorUserId);
            if (appointment is null)
            {
                TempData["Error"] = "A visit cannot be recorded for that appointment.";
                return RedirectToAction("Index", "Appointments");
            }

            model.AppointmentId = id;
            model.PatientId = appointment.PatientId;
            model.DoctorId = appointment.DoctorId;
            if (appointment.StartTime.Date != DateTime.Today)
                model.VisitDate = appointment.StartTime;
        }
        else if (patientId.HasValue && DoctorUserId is int userId
                 && !await visits.CanDoctorAccessPatientAsync(patientId.Value, userId))
        {
            return Forbid();
        }

        await PopulateAsync(model);
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(VisitFormViewModel model)
    {
        if (ModelState.IsValid)
        {
            var visit = ToVisit(model);
            var error = await visits.CreateAsync(visit, DoctorUserId);
            if (error is null)
            {
                TempData["Success"] = "Visit recorded.";
                return RedirectToAction(nameof(Index), new { patientId = visit.PatientId });
            }
            ModelState.AddModelError(string.Empty, error);
        }

        await PopulateAsync(model);
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var visit = await visits.GetByIdAsync(id, DoctorUserId);
        if (visit is null)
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
            Notes = visit.Notes,
            PatientName = visit.Patient?.FullName,
            DoctorName = visit.Doctor?.User.FullName
        };
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, VisitFormViewModel model)
    {
        if (id != model.VisitId)
            return BadRequest();

        var existing = await visits.GetByIdAsync(id, DoctorUserId);
        if (existing is null)
            return NotFound();

        // Restore the fixed values for redisplay and redirect.
        model.PatientId = existing.PatientId;
        model.DoctorId = existing.DoctorId;
        model.AppointmentId = existing.AppointmentId;
        model.PatientName = existing.Patient?.FullName;
        model.DoctorName = existing.Doctor?.User.FullName;

        if (ModelState.IsValid)
        {
            var error = await visits.UpdateAsync(ToVisit(model), DoctorUserId);
            if (error is null)
            {
                TempData["Success"] = "Visit updated.";
                return RedirectToAction(nameof(Index), new { patientId = model.PatientId });
            }
            ModelState.AddModelError(string.Empty, error);
        }

        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var visit = await visits.GetByIdAsync(id, DoctorUserId);
        if (visit is null)
            return NotFound();

        var patientId = visit.PatientId;
        var error = await visits.DeleteAsync(id, DoctorUserId);
        TempData[error is null ? "Success" : "Error"] = error ?? "Visit deleted.";
        return RedirectToAction(nameof(Index), new { patientId });
    }

    private static DateTime Minute(DateTime value) =>
        value.AddTicks(-(value.Ticks % TimeSpan.TicksPerMinute));

    private static Visit ToVisit(VisitFormViewModel model) => new()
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

    private async Task PopulateAsync(VisitFormViewModel model)
    {
        if (model.AppointmentId is int id)
        {
            var appointment = await visits.GetAppointmentForVisitAsync(id, DoctorUserId);
            model.PatientName = appointment?.Patient.FullName;
            model.DoctorName = appointment?.Doctor.User.FullName;
            return;
        }

        model.Patients = (await visits.GetPatientsForSelectionAsync(DoctorUserId))
            .Select(p => new SelectListItem(p.FullName, p.PatientId.ToString()))
            .ToList();

        if (!User.IsInRole("Doctor"))
        {
            model.Doctors = (await visits.GetDoctorsForSelectionAsync())
                .Select(d => new SelectListItem(d.User.FullName, d.DoctorId.ToString()))
                .ToList();
        }
    }
}
