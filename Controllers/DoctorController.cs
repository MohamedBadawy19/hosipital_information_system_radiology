
using System.Security.Claims;
using HospitalSystem.Models;
using HospitalSystem.Services;
using HospitalSystem.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HospitalSystem.Controllers;

[Authorize]
public class DoctorController : Controller
{
    private readonly IDoctorService _doctorService;
    private readonly IAppointmentService _appointmentService;

    public DoctorController(
        IDoctorService doctorService,
        IAppointmentService appointmentService)
    {
        _doctorService = doctorService;
        _appointmentService = appointmentService;
    }

    // GET: /Doctor
    [HttpGet]
    public async Task<IActionResult> Index(string? search)
    {
        var doctors = await _doctorService.GetAllAsync(search);

        var viewModels = doctors.Select(doctor =>
            new DoctorProfileViewModel
            {
                DoctorId = doctor.DoctorId,
                FullName = doctor.User.FullName,
                Email = doctor.User.Email,
                Specialty = doctor.Specialty,
                Bio = doctor.Bio
            }).ToList();

        ViewBag.Search = search;
        return View(viewModels);
    }

    // GET: /Doctor/Details/5
    [HttpGet]
    public async Task<IActionResult> Details(int id, CancellationToken cancellationToken)
    {
        var doctor = await _doctorService.GetByIdAsync(id);

        if (doctor == null)
            return NotFound();

        var viewModel = new DoctorProfileViewModel
        {
            DoctorId = doctor.DoctorId,
            FullName = doctor.User.FullName,
            Email = doctor.User.Email,
            Specialty = doctor.Specialty,
            Bio = doctor.Bio
        };

        ViewBag.CanEditProfile = CanEditDoctor(doctor);
        var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var canManageOwnCalendar = false;
        if (User.IsInRole(UserRole.Doctor.ToString())
            && int.TryParse(currentUserId, out var signedInUserId))
        {
            canManageOwnCalendar = doctor.UserId == signedInUserId;
            if (canManageOwnCalendar)
            {
                viewModel.Appointments = await _appointmentService.GetListAsync(
                    new AppointmentActor(
                        signedInUserId,
                        UserRole.Doctor,
                        User.FindFirstValue(ClaimTypes.Email) ?? string.Empty),
                    cancellationToken);
            }
        }

        ViewBag.CanManageOwnCalendar = canManageOwnCalendar;
        ViewBag.GoogleCalendarEmail = doctor.GoogleCalendarEmail;

        return View(viewModel);
    }

    // Check whether the current user can edit this doctor
    private bool CanEditDoctor(Doctor doctor)
    {
        // Admins can edit any doctor's profile
        if (User.IsInRole(UserRole.Admin.ToString()))
            return true;

        // Only doctors can edit doctor profiles otherwise
        if (!User.IsInRole(UserRole.Doctor.ToString()))
            return false;

        // Get the authenticated user's ID
        var userIdClaim = User.FindFirstValue(
            ClaimTypes.NameIdentifier);

        // A doctor can only edit their own profile
        return int.TryParse(userIdClaim, out var currentUserId)
               && doctor.UserId == currentUserId;
    }

    // GET: /Doctor/Edit/5
    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var doctor = await _doctorService.GetByIdAsync(id);

        if (doctor == null)
            return NotFound();

        if (!CanEditDoctor(doctor))
            return Forbid();

        var viewModel = new DoctorProfileEditViewModel
        {
            Specialty = doctor.Specialty,
            Bio = doctor.Bio
        };

        return View(viewModel);
    }

    // POST: /Doctor/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        int id,
        DoctorProfileEditViewModel model)
    {
        var doctor = await _doctorService.GetByIdAsync(id);

        if (doctor == null)
            return NotFound();

        // Recheck authorization on POST
        if (!CanEditDoctor(doctor))
            return Forbid();

        if (!ModelState.IsValid)
            return View(model);

        var updated = await _doctorService.UpdateProfileAsync(
            id,
            model.Specialty,
            model.Bio
        );

        if (!updated)
            return NotFound();

        TempData["Success"] =
            "Doctor profile updated successfully.";

        return RedirectToAction(nameof(Details), new { id });
    }
}
