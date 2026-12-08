
using HospitalSystem.Data;
using HospitalSystem.Models.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using HospitalSystem.Models;
using HospitalSystem.Services;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;


namespace HospitalSystem.Controllers;

[Authorize]
public class PatientsController : Controller
{
    private readonly AppDbContext _context;
    private readonly IPhotoStorageService _photos;
    private static readonly int[] PageSizeOptions = [10, 25, 50, 100];

    public PatientsController(AppDbContext context , IPhotoStorageService photos)
    {
        _context = context;
        _photos = photos;
    }

    [HttpGet]
    public async Task<IActionResult> Index(int page = 1, int pageSize = 10)
    {
        if (!PageSizeOptions.Contains(pageSize))
            pageSize = PageSizeOptions[0];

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
                Phone = p.Phone,
                PhotoPath = p.PhotoPath
            })
            .ToListAsync();

        var model = new PatientsListViewModel
        {
            Patients = patients,
            CurrentPage = page,
            TotalPages = totalPages,
            PageSize = pageSize
        };

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, int page = 1, int pageSize = 10)
    {
        var patient = await _context.Patients.FindAsync(id);

        if (patient != null)
    {
            var photoPath = patient.PhotoPath;

        _context.Patients.Remove(patient);
        await _context.SaveChangesAsync();

        // Remove the image file only after the database row is gone.
        _photos.Delete(photoPath);
    }

        return RedirectToAction(nameof(Index), new { page, pageSize });
}

    [HttpGet]
    public IActionResult Create() => View(new PatientFormViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(PatientFormViewModel model)
    {

        if (model.Photo is { Length: > 0 })
        {
            var photoError = await _photos.ValidateAsync(model.Photo);
            if (photoError != null)
                ModelState.AddModelError(nameof(model.Photo), photoError);
        }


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

        string? newPhotoPath = null;
        if (model.Photo is { Length: > 0 })
        {
            newPhotoPath = await _photos.SaveAsync(model.Photo);
            patient.PhotoPath = newPhotoPath;
        }

        try
        {
            _context.Patients.Add(patient);
            await _context.SaveChangesAsync();
        }
        catch
        {
            _photos.Delete(newPhotoPath); // do not leave an orphan file if the database save fails
            throw;
        }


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
        
        if (model.Photo is { Length: > 0 })
        {
            var photoError = await _photos.ValidateAsync(model.Photo);
            if (photoError != null)
                ModelState.AddModelError(nameof(model.Photo), photoError);
        }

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

        var oldPhotoPath = patient.PhotoPath;
        string? newPhotoPath = null;
        if (model.Photo is { Length: > 0 })
        {
            newPhotoPath = await _photos.SaveAsync(model.Photo);
            patient.PhotoPath = newPhotoPath;
        }

        try
        {
            await _context.SaveChangesAsync();
        }
        catch
        {
            _photos.Delete(newPhotoPath);
            throw;
        }

        // The new photo is safely saved, so the old file can go.
        if (newPhotoPath != null)
            _photos.Delete(oldPhotoPath);

        TempData["Success"] = "Patient updated successfully.";
        return RedirectToAction(nameof(Index));
    }
}
