using HospitalSystem.Data;
using HospitalSystem.Models;
using HospitalSystem.Security;
using Microsoft.EntityFrameworkCore;

namespace HospitalSystem.Services;

public sealed class PatientFileService(AppDbContext db, IFileStorageService storage, IAuditService audit) : IPatientFileService
{
    public async Task<(PatientFile? File, string? Error)> UploadAsync(int patientId, int? scanRequestId, FileCategory category, IFormFile? file, CurrentUser who, CancellationToken cancellationToken = default)
    {
        if (who.Role is not (UserRole.Staff or UserRole.Admin)) return (null, "Only staff can upload patient files.");
        if (!Enum.IsDefined(category)) return (null, "Choose a valid file category.");
        if (file is null) return (null, "Choose a file.");
        if (!await db.Patients.AnyAsync(x => x.PatientId == patientId && x.IsActive, cancellationToken)) return (null, "Patient not found.");
        if (scanRequestId.HasValue && !await db.ScanRequests.AnyAsync(x => x.ScanRequestId == scanRequestId && x.PatientId == patientId, cancellationToken)) return (null, "Scan request not found for this patient.");

        string? storedName = null;
        try
        {
            var saved = await storage.SaveAsync(file, cancellationToken);
            storedName = saved.StoredName;
            var row = new PatientFile
            {
                PatientId = patientId, ScanRequestId = scanRequestId, Category = category,
                OriginalName = Path.GetFileName(file.FileName), StoredName = saved.StoredName,
                ContentType = saved.ContentType, SizeBytes = file.Length, UploadedBy = who.UserId, UploadedAt = DateTime.Now
            };
            db.PatientFiles.Add(row);
            await db.SaveChangesAsync(cancellationToken);
            await audit.RecordAsync(who.UserId, "uploaded", "patient_file", row.FileId, cancellationToken: cancellationToken);
            return (row, null);
        }
        catch (InvalidDataException ex)
        {
            if (storedName is not null) storage.Delete(storedName);
            return (null, ex.Message);
        }
        catch
        {
            if (storedName is not null) storage.Delete(storedName);
            throw;
        }
    }

    public async Task<PatientFile?> FindForDownloadAsync(int fileId, CurrentUser who, CancellationToken cancellationToken = default)
    {
        var file = await db.PatientFiles.AsNoTracking().Include(x => x.Patient).Include(x => x.ScanRequest)
            .Include(x => x.ScanRequest!).ThenInclude(x => x!.RequestedByDoctor)
            .SingleOrDefaultAsync(x => x.FileId == fileId, cancellationToken);
        if (file is null) return null;
        var allowed = who.Role switch
        {
            UserRole.Admin or UserRole.Staff => true,
            UserRole.Doctor => file.ScanRequest?.RequestedByDoctor.UserId == who.UserId,
            UserRole.Patient => file.Patient.UserId == who.UserId && (file.ScanRequestId is null || file.ScanRequest?.Status == ScanRequestStatus.Reported),
            _ => false
        };
        if (!allowed) return null;
        var path = storage.GetPath(file.StoredName);
        if (!File.Exists(path)) return null;
        await audit.RecordAsync(who.UserId, "downloaded", "patient_file", fileId, cancellationToken: cancellationToken);
        return file;
    }
}
