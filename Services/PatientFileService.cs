using HospitalSystem.Data;
using HospitalSystem.Models;
using HospitalSystem.Models.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace HospitalSystem.Services;

public class PatientFileService(AppDbContext db, IWebHostEnvironment env, IAuditService audit)
    : IPatientFileService
{
    public const long MaxSizeBytes = 20 * 1024 * 1024; // 20 MB

    private static readonly Dictionary<string, string> ContentTypes = new()
    {
        [".pdf"] = "application/pdf",
        [".jpg"] = "image/jpeg",
        [".jpeg"] = "image/jpeg",
        [".png"] = "image/png",
        [".dcm"] = "application/dicom"
    };

    // Outside wwwroot, so files can only be reached through the authorized download action.
    private string Folder => Path.Combine(env.ContentRootPath, "App_Data", "radiology");

    private Task<int?> GetDoctorIdAsync(int userId) =>
        db.Doctors.AsNoTracking()
            .Where(d => d.UserId == userId)
            .Select(d => (int?)d.DoctorId)
            .FirstOrDefaultAsync();

    public async Task<bool> CanDoctorAccessPatientAsync(int patientId, int userId)
    {
        var doctorId = await GetDoctorIdAsync(userId);
        if (doctorId is null)
            return false;

        return await db.Visits.AnyAsync(v => v.PatientId == patientId && v.DoctorId == doctorId.Value)
            || await db.Appointments.AnyAsync(a =>
                a.PatientId == patientId &&
                a.DoctorId == doctorId.Value &&
                a.Status != AppointmentStatus.Cancelled)
            || await db.ScanRequests.AnyAsync(s =>
                s.PatientId == patientId &&
                s.RequestedByDoctorId == doctorId.Value);
    }

    public async Task<IReadOnlyList<PatientFile>> GetForPatientAsync(int patientId, int? doctorUserId = null)
    {
        if (doctorUserId is int docUserId && !await CanDoctorAccessPatientAsync(patientId, docUserId))
            return [];

        return await db.PatientFiles.AsNoTracking()
            .Where(f => f.PatientId == patientId)
            .OrderByDescending(f => f.UploadedAt)
            .ToListAsync();
    }

    public async Task<IReadOnlyList<PatientFile>> GetForScanAsync(int scanRequestId, int? doctorUserId = null)
    {
        if (doctorUserId is int docUserId)
        {
            var scanPatientId = await db.ScanRequests.AsNoTracking()
                .Where(s => s.ScanRequestId == scanRequestId)
                .Select(s => (int?)s.PatientId)
                .FirstOrDefaultAsync();
            if (scanPatientId is null || !await CanDoctorAccessPatientAsync(scanPatientId.Value, docUserId))
                return [];
        }

        return await db.PatientFiles.AsNoTracking()
            .Where(f => f.ScanRequestId == scanRequestId)
            .OrderByDescending(f => f.UploadedAt)
            .ToListAsync();
    }

    public async Task<string?> UploadAsync(FileUploadViewModel model, int userId, int? doctorUserId = null)
    {
        var file = model.File;
        if (file == null || file.Length == 0)
            return "Choose a file that is not empty.";
        if (file.Length > MaxSizeBytes)
            return "The file is too large. The maximum size is 20 MB.";
        if (!Enum.IsDefined(model.Category))
            return "Choose a file category.";

        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!ContentTypes.TryGetValue(extension, out var contentType))
            return "Only PDF, JPG, PNG and DICOM (.dcm) files are allowed.";
        if (!await HasValidSignatureAsync(file, extension))
            return "The file content does not match its type.";

        if (!await db.Patients.AnyAsync(p => p.PatientId == model.PatientId))
            return "The patient does not exist.";
        if (doctorUserId is int docUserId && !await CanDoctorAccessPatientAsync(model.PatientId, docUserId))
            return "You can only upload files for patients assigned to you.";
        if (model.ScanRequestId.HasValue && !await db.ScanRequests.AnyAsync(s =>
                s.ScanRequestId == model.ScanRequestId.Value && s.PatientId == model.PatientId))
            return "The scan request belongs to a different patient.";

        // Keep only the name part, and trim it to fit the column.
        var originalName = Path.GetFileName(file.FileName);
        if (originalName.Length > 255)
            originalName = originalName[^255..];

        Directory.CreateDirectory(Folder);
        var storedName = $"{Guid.NewGuid():N}{extension}";
        var path = Path.Combine(Folder, storedName);

        var record = new PatientFile
        {
            PatientId = model.PatientId,
            ScanRequestId = model.ScanRequestId,
            Category = model.Category,
            OriginalName = originalName,
            StoredName = storedName,
            ContentType = contentType,
            SizeBytes = file.Length,
            UploadedBy = userId,
            UploadedAt = DateTime.Now
        };

        try
        {
            await using (var stream = new FileStream(path, FileMode.CreateNew))
                await file.CopyToAsync(stream);

            db.PatientFiles.Add(record);
            await db.SaveChangesAsync();
        }
        catch
        {
            File.Delete(path); // no orphan files
            throw;
        }

        await audit.LogAsync(userId, "upload", "patient_file", record.FileId);
        return null;
    }

    public async Task<(Stream Content, string ContentType, string OriginalName)?> OpenAsync(int fileId, int userId, int? doctorUserId = null)
    {
        var record = await db.PatientFiles.AsNoTracking().FirstOrDefaultAsync(f => f.FileId == fileId);
        if (record == null)
            return null;
        if (doctorUserId is int docUserId && !await CanDoctorAccessPatientAsync(record.PatientId, docUserId))
            return null;

        var path = Path.Combine(Folder, Path.GetFileName(record.StoredName));
        if (!File.Exists(path))
            return null;

        await audit.LogAsync(userId, "download", "patient_file", fileId);
        return (File.OpenRead(path), record.ContentType, record.OriginalName);
    }

    private static async Task<bool> HasValidSignatureAsync(IFormFile file, string extension)
    {
        // DICOM files have "DICM" after a 128-byte preamble.
        var header = new byte[132];
        await using var stream = file.OpenReadStream();
        var read = await stream.ReadAtLeastAsync(header, header.Length, throwOnEndOfStream: false);
        var start = header.AsSpan(0, read);

        return extension switch
        {
            ".pdf" => start.StartsWith("%PDF-"u8),
            ".jpg" or ".jpeg" => start.StartsWith(new byte[] { 0xFF, 0xD8, 0xFF }),
            ".png" => start.StartsWith(new byte[] { 0x89, 0x50, 0x4E, 0x47 }),
            ".dcm" => read == 132 && start[128..].SequenceEqual("DICM"u8),
            _ => false
        };
    }
}
