using System.Security.Claims;
using HospitalSystem.Models;
using HospitalSystem.Models.ViewModels;
using HospitalSystem.Services;
using HospitalSystem.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace HospitalSystem.Controllers;

[Authorize]
public sealed class AppointmentsController(IAppointmentService appointments) : Controller
{
    [HttpGet] public async Task<IActionResult> Index(int page = 1, CancellationToken token = default) => View(await appointments.GetListAsync(Current(), page, cancellationToken: token));

    [HttpGet]
    public async Task<IActionResult> AvailableSlots(int doctorId, DateOnly date, CancellationToken token) =>
        Json(await appointments.GetAvailableSlotsAsync(doctorId, date, token));
    [HttpGet] public async Task<IActionResult> Create(int? patientId, int? doctorId, DateOnly? date, CancellationToken token = default) =>
        View("Form", await BuildFormAsync(new AppointmentFormViewModel { PatientId = patientId ?? 0, DoctorId = doctorId ?? 0,
            Date = date ?? DateOnly.FromDateTime(DateTime.Today.AddDays(1)) }, token));

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(AppointmentFormViewModel model, CancellationToken token)
    {
        if (!ModelState.IsValid) return View("Form", await BuildFormAsync(model, token));
        var result = await appointments.BookAsync(model.PatientId, model.DoctorId, model.Date.ToDateTime(model.StartTime), model.Reason, Current(), token);
        if (!result.Succeeded) { ModelState.AddModelError(string.Empty, result.Error!); return View("Form", await BuildFormAsync(model, token)); }
        TempData["Success"] = "Appointment booked."; return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Reschedule(int id, CancellationToken token)
    {
        var item = await appointments.FindAsync(id, Current(), token);
        if (item is null) return NotFound();
        if (item.Status != AppointmentStatus.Booked) return BadRequest("Only booked appointments can be rescheduled.");
        var model = new AppointmentFormViewModel { AppointmentId = id, PatientId = item.PatientId, DoctorId = item.DoctorId,
            Date = DateOnly.FromDateTime(item.StartTime), StartTime = TimeOnly.FromDateTime(item.StartTime), Reason = item.Reason };
        return View("Form", await BuildFormAsync(model, token));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Reschedule(AppointmentFormViewModel model, CancellationToken token)
    {
        if (!ModelState.IsValid) return View("Form", await BuildFormAsync(model, token));
        var result = await appointments.RescheduleAsync(model.AppointmentId, model.PatientId, model.DoctorId, model.Date.ToDateTime(model.StartTime), model.Reason, Current(), token);
        if (!result.Succeeded) { ModelState.AddModelError(string.Empty, result.Error!); return View("Form", await BuildFormAsync(model, token)); }
        TempData["Success"] = "Appointment rescheduled."; return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id, CancellationToken token)
    {
        var result = await appointments.CancelAsync(id, Current(), token);
        if (!result.Succeeded) TempData["Error"] = result.Error; else TempData["Success"] = "Appointment cancelled.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> RetrySync(int id, CancellationToken token)
    {
        var result = await appointments.RetrySyncAsync(id, Current(), token);
        TempData[result.Succeeded ? "Success" : "Error"] = result.Succeeded ? "Calendar sync retried." : result.Error;
        return RedirectToAction(nameof(Index));
    }

    private async Task<AppointmentFormViewModel> BuildFormAsync(AppointmentFormViewModel model, CancellationToken token)
    {
        var who = Current();
        var patients = await appointments.GetPatientsForSelectionAsync(who, token);
        model.Patients = patients.Select(x => new Microsoft.AspNetCore.Mvc.Rendering.SelectListItem(x.FullName, x.PatientId.ToString())).ToList();
        var doctors = await appointments.GetDoctorsForSelectionAsync(who, token);
        model.Doctors = doctors.Select(x => new Microsoft.AspNetCore.Mvc.Rendering.SelectListItem(x.User.FullName + " — " + x.Specialty, x.DoctorId.ToString())).ToList();
        if (model.DoctorId > 0)
        {
            var available = await appointments.GetAvailableSlotsAsync(model.DoctorId, model.Date, token);
            model.Slots = available.Select(x => new SelectListItem(x.ToString("HH:mm"), x.ToString("HH:mm:ss"))).ToList();
        }
        return model;
    }

    private CurrentUser Current() => new(int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!), Enum.Parse<UserRole>(User.FindFirstValue(ClaimTypes.Role)!));
}
