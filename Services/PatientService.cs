
using HospitalSystem.Data;
using HospitalSystem.Models;
using HospitalSystem.Models.ViewModels;
using Microsoft.EntityFrameworkCore;
using Npgsql;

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
        int page = 1, int pageSize = 10, string? search = null)
    {
        if (!PageSizeOptions.Contains(pageSize))
            pageSize = 10;

        var query = _context.Patients.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLowerInvariant();
            query = query.Where(patient =>
                patient.FullName.ToLower().Contains(term)
                || (patient.Email != null && patient.Email.ToLower().Contains(term))
                || patient.Phone.ToLower().Contains(term));
        }

        var totalPatients = await query.CountAsync();

        var totalPages = (int)Math.Ceiling(
            totalPatients / (double)pageSize);

        if (page < 1)
            page = 1;

        if (page > totalPages && totalPages > 0)
            page = totalPages;

        var patients = await query
            .OrderBy(patient => patient.PatientId)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(patient => new PatientViewModel
            {
                PatientId = patient.PatientId,
                FullName = patient.FullName,
                DateOfBirth = patient.DateOfBirth,
                Phone = patient.Phone,
                PhotoPath = patient.PhotoPath
            })
            .ToListAsync();

        return new PatientsListViewModel
        {
            Patients = patients,
            CurrentPage = page,
            TotalPages = totalPages,
            PageSize = pageSize,
            Search = search
        };
    }

    // 2. Delete patient
    public async Task<string?> DeleteAsync(int id)
    {
        var patient = await _context.Patients.FindAsync(id);

        if (patient == null)
            return "Patient not found.";

        var hasRelatedRecords =
            await _context.Appointments.AnyAsync(a => a.PatientId == id)
            || await _context.Visits.AnyAsync(v => v.PatientId == id)
            || await _context.ScanRequests.AnyAsync(s => s.PatientId == id)
            || await _context.PatientFiles.AnyAsync(f => f.PatientId == id);

        if (hasRelatedRecords)
            return "This patient cannot be deleted because they have existing appointments, visits, scan requests, or files.";

        var photoPath = patient.PhotoPath;

        _context.Patients.Remove(patient);
        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException
            { SqlState: PostgresErrorCodes.ForeignKeyViolation })
        {
            _context.ChangeTracker.Clear();
            return "This patient cannot be deleted because they have existing appointments, visits, scan requests, or files.";
        }

        _photos.Delete(photoPath);

        return null;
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
                : model.Email.Trim(),
             UserId = null, //this means the patient exists in the hospital system but has not yet linked an online account.
            CreatedAt = DateTime.SpecifyKind(DateTime.UtcNow, DateTimeKind.Unspecified)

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

        patient.UpdatedAt =  DateTime.SpecifyKind(DateTime.UtcNow, DateTimeKind.Unspecified);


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


    //The following query loads:
    // - Patient details.
    // - All visits belonging to that patient.
    // - The doctor associated with each visit, including their user account.
    // - The appointment associated with each visit, if one exists.
        public async Task<Patient?> GetWithVisitHistoryAsync(int patientId)
    {
        return await _context.Patients
            .AsNoTracking() //read-only profile page
            .Include(p => p.Visits)
                .ThenInclude(v => v.Doctor)
                    .ThenInclude(d => d!.User)
            .Include(p => p.Visits)
                .ThenInclude(v => v.Appointment)
            .FirstOrDefaultAsync(p => p.PatientId == patientId);
    }

    // Get patient records without linked accounts
    public async Task<IReadOnlyList<Patient>> GetUnlinkedPatientsAsync()
    {
        return await _context.Patients
            .AsNoTracking()
            .Where(p => p.UserId == null)
            .OrderBy(p => p.FullName)
            .ToListAsync();
    }

    // Get registered Patient accounts that are not linked
    public async Task<IReadOnlyList<User>> GetUnlinkedPatientAccountsAsync()
    {
        return await _context.Users
            .AsNoTracking()
            .Where(u =>
                u.RoleId == UserRole.Patient &&
                u.IsActive &&
                !_context.Patients.Any(p => p.UserId == u.UserId))
            .OrderBy(u => u.FullName)
            .ToListAsync();
    }

    // Link the selected account to the patient record
    public async Task<bool> LinkAccountAsync(int patientId, int userId)
    {
        var patient = await _context.Patients
            .FirstOrDefaultAsync(p => p.PatientId == patientId);

        if (patient == null || patient.UserId != null)
            return false;

        var user = await _context.Users
            .FirstOrDefaultAsync(u => u.UserId == userId);

        if (user == null ||
            user.RoleId != UserRole.Patient ||
            !user.IsActive)
        {
            return false;
        }

        // Do not allow an account to be linked to another patient record.
        var alreadyLinked = await _context.Patients
            .AnyAsync(p => p.UserId == userId);

        if (alreadyLinked)
            return false;
            
        patient.UserId = user.UserId;
        if (string.IsNullOrWhiteSpace(patient.Email))
            patient.Email = user.Email;

        try
        {
            await _context.SaveChangesAsync();
            return true;
        }
        catch (DbUpdateException)
        {
            // The unique index also protects against simultaneous linking attempts.
            return false;
        }
    }

    // Retrieve a patient's own history using their login ID
    // This method is important for authorization. 
    // The patient does not choose their patient ID. 
    // We derive their patient record from the authenticated account ID.
    public async Task<Patient?> GetWithVisitHistoryForUserAsync(int userId)
    {
        return await _context.Patients
            .AsNoTracking()
            .Include(p => p.Visits)
                .ThenInclude(v => v.Doctor)
                    .ThenInclude(d => d!.User)
            .Include(p => p.Visits)
                .ThenInclude(v => v.Appointment)
            .FirstOrDefaultAsync(p => p.UserId == userId); 
            // Instead of searching by PatientId, we're searching by the 
            // UserId belonging to the currently authenticated account.
            // And UserId itself must be retrieved from the authenticated user's identity,
            // not from a URL, form, or query parameter supplied by the patient, and the patient can not change it
    }


        public async Task<PatientsListViewModel> GetPatientsForDoctorAsync(
        int userId,
        int page = 1,
        int pageSize = 10,
        string? search = null)
    {
        // Resolve the doctor using the authenticated user's ID.
        var doctorId = await _context.Doctors
            .Where(d => d.UserId == userId)
            .Select(d => (int?)d.DoctorId)
            .FirstOrDefaultAsync();

        if (doctorId == null)
            return new PatientsListViewModel();

        // Include patients with either a visit or an appointment
        // belonging to this doctor.
        var query = _context.Patients
            .AsNoTracking()
            .Where(p =>
            p.Visits.Any(v => v.DoctorId == doctorId.Value) ||
            _context.Appointments.Any(a =>
                a.PatientId == p.PatientId &&
                a.DoctorId == doctorId.Value &&
                a.Status != AppointmentStatus.Cancelled));

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLowerInvariant();
            query = query.Where(patient =>
                patient.FullName.ToLower().Contains(term)
                || (patient.Email != null && patient.Email.ToLower().Contains(term))
                || patient.Phone.ToLower().Contains(term));
        }

        // Use the same pagination rules as your existing method.
        var allowedPageSizes = new[] { 10, 25, 50, 100 };

        if (!allowedPageSizes.Contains(pageSize))
            pageSize = 10;

        var totalPatients = await query.CountAsync();

        var totalPages = (int)Math.Ceiling(
            totalPatients / (double)pageSize);

        page = Math.Max(1, Math.Min(page, Math.Max(totalPages, 1)));

        var patients = await query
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
            PageSize = pageSize,
            Search = search
        };
    }

    public async Task<Patient?> GetWithVisitHistoryForDoctorAsync(
    int patientId,
    int userId)
{
    var doctorId = await _context.Doctors
        .Where(d => d.UserId == userId)
        .Select(d => (int?)d.DoctorId)
        .FirstOrDefaultAsync();

    if (doctorId == null)
        return null;

    return await _context.Patients
        .AsNoTracking()
        .Where(p =>
            p.PatientId == patientId &&
            (
                p.Visits.Any(v => v.DoctorId == doctorId.Value) ||
                _context.Appointments.Any(a =>
                    a.PatientId == p.PatientId &&
                    a.DoctorId == doctorId.Value &&
                    a.Status != AppointmentStatus.Cancelled)
            ))
        .Include(p => p.Visits)
            .ThenInclude(v => v.Doctor)
                .ThenInclude(d => d!.User)
        .Include(p => p.Visits)
            .ThenInclude(v => v.Appointment)
        .FirstOrDefaultAsync();
}
}
