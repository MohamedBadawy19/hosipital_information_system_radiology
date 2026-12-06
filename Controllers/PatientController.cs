
using HospitalSystem.Data;
using HospitalSystem.Models.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using HospitalSystem.Models;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;


namespace HospitalSystem.Controllers;

[Authorize]
public class PatientsController : Controller
{
    private readonly AppDbContext _context;

    public PatientsController(AppDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<IActionResult> Index(int page = 1)
    {
        const int pageSize = 10;

        var totalPatients = await _context.Patients.CountAsync();

        var totalPages = (int)Math.Ceiling(
            totalPatients / (double)pageSize);

        if (page < 1)
            page = 1;

        if (page > totalPages && totalPages > 0)
            page = totalPages;

        var patients = await _context.Patients
            .OrderBy(p => p.PatientId)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(p => new PatientViewModel
            {
                PatientId = p.PatientId,
                FullName = p.FullName,
                DateOfBirth = p.DateOfBirth,
                Phone = p.Phone
            })
            .ToListAsync();

        var model = new PatientsListViewModel
        {
            Patients = patients,
            CurrentPage = page,
            TotalPages = totalPages
        };

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, int page = 1)
    {
        var patient = await _context.Patients.FindAsync(id);

        if (patient != null)
        {
            _context.Patients.Remove(patient);
            await _context.SaveChangesAsync();
        }

        return RedirectToAction(nameof(Index), new { page });
    }

    [HttpGet]
    public IActionResult Create() => View(new PatientFormViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(PatientFormViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        var patient = new Patient
        {
            CreatedBy = userId,
            FullName = model.FullName.Trim(),
            DateOfBirth = model.DateOfBirth!.Value,
            Phone = model.Phone.Trim(),
            Email = string.IsNullOrWhiteSpace(model.Email) ? null : model.Email.Trim()
        };

        // TODO (after Badway pushes PhotoStorageService):
        // if (model.Photo != null) patient.PhotoPath = await _photos.SaveAsync(model.Photo);

        _context.Patients.Add(patient);
        await _context.SaveChangesAsync();

        TempData["Success"] = "Patient registered successfully.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var patient = await _context.Patients.FindAsync(id);
        if (patient == null)
            return NotFound();

        return View(new PatientFormViewModel
        {
            PatientId = patient.PatientId,
            FullName = patient.FullName,
            DateOfBirth = patient.DateOfBirth,
            Phone = patient.Phone,
            Email = patient.Email,
            ExistingPhotoPath = patient.PhotoPath
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(PatientFormViewModel model)
    {
        var patient = await _context.Patients.FindAsync(model.PatientId);
        if (patient == null)
            return NotFound();

        if (!ModelState.IsValid)
        {
            model.ExistingPhotoPath = patient.PhotoPath;
            return View(model);
        }

        patient.FullName = model.FullName.Trim();
        patient.DateOfBirth = model.DateOfBirth!.Value;
        patient.Phone = model.Phone.Trim();
        patient.Email = string.IsNullOrWhiteSpace(model.Email) ? null : model.Email.Trim();
        patient.UpdatedAt = DateTime.Now; // Npgsql rejects Kind=Utc for "timestamp without time zone"

        // TODO (Badway service): replace the photo and delete the old file.

        await _context.SaveChangesAsync();

        TempData["Success"] = "Patient updated successfully.";
        return RedirectToAction(nameof(Index));
    }
}
