using System.Security.Claims;
using HospitalSystem.Models;
using HospitalSystem.Models.ViewModels;
using HospitalSystem.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace HospitalSystem.Controllers;

[Authorize]
public sealed class AppointmentsController(IAppointmentService appointments) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var items = await appointments.GetListAsync(CurrentActor(), cancellationToken);
        return View(items);
    }

    [HttpGet]
    public async Task<IActionResult> AvailableSlots(
        int doctorId,
        DateOnly date,
        int? patientId,
        int? excludedAppointmentId,
        CancellationToken cancellationToken)
    {
        var actor = CurrentActor();
        if (actor.Role == UserRole.Patient)
        {
            var ownPatient = (await appointments.GetPatientsForSelectionAsync(actor, cancellationToken)).SingleOrDefault();
            patientId = ownPatient?.PatientId;
        }
        else if (actor.Role is not (UserRole.Staff or UserRole.Admin))
            return Forbid();

        var slots = await appointments.GetSlotsForDayAsync(
            doctorId,
            date,
            cancellationToken,
            patientId,
            excludedAppointmentId);
        return Json(slots);
    }

    [HttpGet, Authorize(Roles = "Patient,Staff,Admin")]
    public async Task<IActionResult> Create(int? patientId, int? doctorId, DateOnly? date, CancellationToken cancellationToken)
    {
        var model = new AppointmentFormViewModel
        {
            PatientId = patientId ?? 0,
            DoctorId = doctorId ?? 0,
            Date = date ?? DateOnly.FromDateTime(DateTime.Today.AddDays(1))
        };

        model = await BuildFormAsync(model, cancellationToken);
        if (CurrentActor().Role == UserRole.Patient && model.PatientId == 0)
        {
            TempData["Error"] = "No single patient record matches your login email. Contact hospital staff to confirm which record belongs to you.";
            return RedirectToAction("MyProfile", "Patients");
        }

        return View("Form", model);
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = "Patient,Staff,Admin")]
    public async Task<IActionResult> Create(AppointmentFormViewModel model, CancellationToken cancellationToken)
    {
        var actor = CurrentActor();
        if (actor.Role == UserRole.Patient)
        {
            var ownPatient = (await appointments.GetPatientsForSelectionAsync(actor, cancellationToken)).SingleOrDefault();
            if (ownPatient is null)
            {
                TempData["Error"] = "No single patient record matches your login email. Contact hospital staff to confirm which record belongs to you.";
                return RedirectToAction("MyProfile", "Patients");
            }

            model.PatientId = ownPatient.PatientId;
            ModelState.Remove(nameof(model.PatientId));
        }

        if (!ModelState.IsValid)
            return View("Form", await BuildFormAsync(model, cancellationToken));

        var result = await appointments.BookAsync(
            model.PatientId,
            model.DoctorId,
            model.Date.ToDateTime(model.StartTime),
            model.Reason,
            CurrentActor(),
            cancellationToken);

        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.Error!);
            return View("Form", await BuildFormAsync(model, cancellationToken));
        }

        TempData["Success"] = "Appointment booked.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Reschedule(int id, CancellationToken cancellationToken)
    {
        var appointment = await appointments.FindAsync(id, CurrentActor(), cancellationToken);
        if (appointment is null)
            return NotFound();
        if (appointment.Status != AppointmentStatus.Booked)
            return BadRequest("Only booked appointments can be rescheduled.");

        var model = new AppointmentFormViewModel
        {
            AppointmentId = appointment.AppointmentId,
            PatientId = appointment.PatientId,
            DoctorId = appointment.DoctorId,
            Date = DateOnly.FromDateTime(appointment.StartTime),
            StartTime = TimeOnly.FromDateTime(appointment.StartTime),
            Reason = appointment.Reason
        };

        return View("Form", await BuildFormAsync(model, cancellationToken));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Reschedule(AppointmentFormViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return View("Form", await BuildFormAsync(model, cancellationToken));

        var result = await appointments.RescheduleAsync(
            model.AppointmentId,
            model.PatientId,
            model.DoctorId,
            model.Date.ToDateTime(model.StartTime),
            model.Reason,
            CurrentActor(),
            cancellationToken);

        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.Error!);
            return View("Form", await BuildFormAsync(model, cancellationToken));
        }

        TempData["Success"] = "Appointment rescheduled.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id, CancellationToken cancellationToken)
    {
        var result = await appointments.CancelAsync(id, CurrentActor(), cancellationToken);
        TempData[result.Succeeded ? "Success" : "Error"] = result.Succeeded
            ? "Appointment cancelled."
            : result.Error;

        return RedirectToAction(nameof(Index));
    }

    // [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = "Admin,Doctor")]
    // public async Task<IActionResult> Complete(int id, CancellationToken cancellationToken)
    // {
    //     var result = await appointments.CompleteAsync(id, CurrentActor(), cancellationToken);
    //     TempData[result.Succeeded ? "Success" : "Error"] = result.Succeeded
    //         ? "Appointment marked as completed."
    //         : result.Error;

    //     return RedirectToAction(nameof(Index));
    // }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> RetrySync(int id, CancellationToken cancellationToken)
    {
        var result = await appointments.RetrySyncAsync(id, CurrentActor(), cancellationToken);
        TempData[result.Succeeded ? "Success" : "Error"] = result.Succeeded
            ? "Calendar synchronization retried."
            : result.Error;

        return RedirectToAction(nameof(Index));
    }

    private async Task<AppointmentFormViewModel> BuildFormAsync(
        AppointmentFormViewModel model,
        CancellationToken cancellationToken)
    {
        var actor = CurrentActor();
        var patients = await appointments.GetPatientsForSelectionAsync(actor, cancellationToken);
        if (actor.Role == UserRole.Patient && patients.Count == 1)
            model.PatientId = patients[0].PatientId;
        model.Patients = patients
            .Select(patient => new SelectListItem(patient.FullName, patient.PatientId.ToString()))
            .ToList();

        var doctors = await appointments.GetDoctorsForSelectionAsync(actor, cancellationToken);
        model.Doctors = doctors
            .Select(doctor => new SelectListItem(
                $"{doctor.User.FullName} — {doctor.Specialty}",
                doctor.DoctorId.ToString()))
            .ToList();

        if (model.DoctorId > 0)
        {
            var slots = await appointments.GetSlotsForDayAsync(
                model.DoctorId,
                model.Date,
                cancellationToken,
                model.PatientId > 0 ? model.PatientId : null,
                model.AppointmentId > 0 ? model.AppointmentId : null);
            model.Slots = slots
                .Select(slot => new SelectListItem(
                    $"{slot.StartTime:HH:mm} — {slot.Status}",
                    slot.StartTime.ToString("HH:mm:ss"),
                    slot.StartTime == model.StartTime)
                {
                    Disabled = !slot.IsAvailable
                })
                .ToList();
        }

        return model;
    }

    private AppointmentActor CurrentActor()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var role = User.FindFirstValue(ClaimTypes.Role);
        if (!int.TryParse(userId, out var parsedUserId) || !Enum.TryParse<UserRole>(role, out var parsedRole))
            throw new InvalidOperationException("The signed-in account is missing its user ID or role claim.");

        return new AppointmentActor(
            parsedUserId,
            parsedRole,
            User.FindFirstValue(ClaimTypes.Email) ?? string.Empty);
    }
}
