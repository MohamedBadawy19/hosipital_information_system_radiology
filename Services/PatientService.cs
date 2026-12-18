
using HospitalSystem.Data;
using HospitalSystem.Models;
using HospitalSystem.Models.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace HospitalSystem.Services;

//- PatientService coordinates the operations.
//When creating a patient, the service saves the photo, creates the database record, and deletes the newly saved photo if the database operation fails.
//The controller does not know how these operations are performed.

public class PatientService : IPatientService
{
    private readonly AppDbContext _context;
    private readonly IPhotoStorageService _photos;

    private static readonly int[] PageSizeOptions = [10, 25, 50, 100];

    public PatientService(
        AppDbContext context, //handles database operations
        IPhotoStorageService photos) //handles saving, validating, and deleting image files
    {
        _context = context;
        _photos = photos;
    }

    // 1. Get patients with pagination
    public async Task<PatientsListViewModel> GetPatientsAsync(
        int page = 1, int pageSize = 10)
    {
        if (!PageSizeOptions.Contains(pageSize))
            pageSize = 10;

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

        return new PatientsListViewModel
        {
            Patients = patients,
            CurrentPage = page,
            TotalPages = totalPages,
            PageSize = pageSize
        };
    }

    // 2. Delete patient
    public async Task<bool> DeleteAsync(int id)
    {
        var patient = await _context.Patients.FindAsync(id);

        if (patient == null)
            return false;

        var photoPath = patient.PhotoPath;

        _context.Patients.Remove(patient);
        await _context.SaveChangesAsync();

        _photos.Delete(photoPath);

        return true;
    }

    // 3. Validate uploaded photo
    public async Task<string?> ValidatePhotoAsync(IFormFile? photo)
    {
        if (photo == null || photo.Length == 0)
            return null;

        return await _photos.ValidateAsync(photo);
    }

    // 4. Create patient
    public async Task CreateAsync(
        PatientFormViewModel model, int userId)
    {
        var patient = new Patient
        {
            CreatedBy = userId,
            FullName = model.FullName.Trim(),
            DateOfBirth = model.DateOfBirth!.Value,
            Phone = model.Phone.Trim(),
            Email = string.IsNullOrWhiteSpace(model.Email)
                ? null
                : model.Email.Trim()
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
            _photos.Delete(newPhotoPath);
            throw;
        }
    }

    // 5. Get patient data for editing
    public async Task<PatientFormViewModel?> GetForEditAsync(int id)
    {
        var patient = await _context.Patients.FindAsync(id);

        if (patient == null)
            return null;

        return new PatientFormViewModel
        {
            PatientId = patient.PatientId,
            FullName = patient.FullName,
            DateOfBirth = patient.DateOfBirth,
            Phone = patient.Phone,
            Email = patient.Email,
            ExistingPhotoPath = patient.PhotoPath
        };
    }

    // 6. Update patient
    public async Task<bool> UpdateAsync(PatientFormViewModel model)
    {
        var patient = await _context.Patients.FindAsync(model.PatientId);

        if (patient == null)
            return false;

        patient.FullName = model.FullName.Trim();
        patient.DateOfBirth = model.DateOfBirth!.Value;
        patient.Phone = model.Phone.Trim();
        patient.Email = string.IsNullOrWhiteSpace(model.Email)
            ? null
            : model.Email.Trim();

        patient.UpdatedAt = DateTime.Now;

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

        if (newPhotoPath != null)
            _photos.Delete(oldPhotoPath);

        return true;
    }

}
