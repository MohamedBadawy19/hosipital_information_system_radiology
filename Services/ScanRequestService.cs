using HospitalSystem.Data;
using HospitalSystem.Models;
using HospitalSystem.Security;
using Microsoft.EntityFrameworkCore;

namespace HospitalSystem.Services;

public sealed class ScanRequestService(AppDbContext db, IAuditService audit) : IScanRequestService
{
    public async Task<IReadOnlyList<Patient>> GetPatientsForSelectionAsync(CurrentUser who, CancellationToken token = default)
    {
        if (who.Role != UserRole.Doctor) return [];
        return await db.Patients.AsNoTracking().Where(x => x.IsActive &&
            (x.Appointments.Any(a => a.Doctor.UserId == who.UserId) || x.Visits.Any(v => v.Doctor != null && v.Doctor.UserId == who.UserId)))
            .OrderBy(x => x.FullName).ToListAsync(token);
    }

    public async Task<IReadOnlyList<ScanRequest>> ListAsync(CurrentUser who, CancellationToken token = default)
    {
        var query = db.ScanRequests.AsNoTracking().Include(x => x.Patient).Include(x => x.RequestedByDoctor).ThenInclude(x => x.User).AsQueryable();
        if (who.Role == UserRole.Patient) query = query.Where(x => x.Patient.UserId == who.UserId);
        else if (who.Role == UserRole.Doctor) query = query.Where(x => x.RequestedByDoctor.UserId == who.UserId);
        else if (who.Role is not (UserRole.Staff or UserRole.Admin)) query = query.Where(_ => false);
        return await query.OrderByDescending(x => x.RequestedAt).ToListAsync(token);
    }

    public async Task<ScanRequest?> FindAsync(int id, CurrentUser who, CancellationToken token = default)
    {
        var item = await db.ScanRequests.Include(x => x.Patient).Include(x => x.RequestedByDoctor).ThenInclude(x => x.User)
            .Include(x => x.Visit).SingleOrDefaultAsync(x => x.ScanRequestId == id, token);
        if (item is null) return null;
        return who.Role switch
        {
            UserRole.Admin or UserRole.Staff => item,
            UserRole.Patient when item.Patient.UserId == who.UserId => item,
            UserRole.Doctor when item.RequestedByDoctor.UserId == who.UserId => item,
            _ => null
        };
    }

    public async Task<ScanRequest?> CreateAsync(int patientId, int? visitId, int modality, string bodyPart, string notes, CurrentUser who, CancellationToken token = default)
    {
        if (who.Role != UserRole.Doctor || !Enum.IsDefined(typeof(ScanModality), modality) || string.IsNullOrWhiteSpace(bodyPart)) return null;
        var doctor = await db.Doctors.SingleOrDefaultAsync(x => x.UserId == who.UserId, token);
        var patientExists = await db.Patients.AnyAsync(x => x.PatientId == patientId && x.IsActive, token);
        if (doctor is null || !patientExists) return null;
        if (visitId.HasValue && !await db.Visits.AnyAsync(x => x.VisitId == visitId && x.PatientId == patientId && x.DoctorId == doctor.DoctorId, token)) return null;
        var item = new ScanRequest { PatientId = patientId, VisitId = visitId, RequestedByDoctorId = doctor.DoctorId,
            Modality = (ScanModality)modality, BodyPart = bodyPart.Trim(), ClinicalNotes = notes.Trim(), RequestedAt = DateTime.Now };
        db.ScanRequests.Add(item);
        await db.SaveChangesAsync(token);
        await audit.RecordAsync(who.UserId, "requested", "scan_request", item.ScanRequestId, cancellationToken: token);
        return item;
    }

    public async Task<bool> ScheduleAsync(int id, DateTime scheduledFor, CurrentUser who, CancellationToken token = default)
    {
        if (who.Role is not (UserRole.Staff or UserRole.Admin) || scheduledFor <= DateTime.Now) return false;
        var item = await db.ScanRequests.FindAsync([id], token);
        if (item is null || item.Status != ScanRequestStatus.Requested) return false;
        item.Status = ScanRequestStatus.Scheduled; item.ScheduledFor = scheduledFor;
        await db.SaveChangesAsync(token);
        await audit.RecordAsync(who.UserId, "scheduled", "scan_request", id, cancellationToken: token);
        return true;
    }

    public async Task<bool> MarkPerformedAsync(int id, CurrentUser who, CancellationToken token = default)
    {
        if (who.Role is not (UserRole.Staff or UserRole.Admin)) return false;
        var item = await db.ScanRequests.FindAsync([id], token);
        if (item is null || item.Status != ScanRequestStatus.Scheduled || !await db.PatientFiles.AnyAsync(x => x.ScanRequestId == id && x.Category == FileCategory.Scan, token)) return false;
        item.Status = ScanRequestStatus.Performed; item.PerformedAt = DateTime.Now; item.PerformedBy = who.UserId;
        await db.SaveChangesAsync(token);
        await audit.RecordAsync(who.UserId, "performed", "scan_request", id, cancellationToken: token);
        return true;
    }

    public async Task<bool> ReportAsync(int id, string report, CurrentUser who, CancellationToken token = default)
    {
        if (who.Role != UserRole.Doctor || string.IsNullOrWhiteSpace(report)) return false;
        var doctor = await db.Doctors.SingleOrDefaultAsync(x => x.UserId == who.UserId, token);
        var item = await db.ScanRequests.FindAsync([id], token);
        if (doctor is null || item is null || item.RequestedByDoctorId != doctor.DoctorId || item.Status is not (ScanRequestStatus.Performed or ScanRequestStatus.Reported)) return false;
        var action = item.Status == ScanRequestStatus.Reported ? "report_amended" : "reported";
        item.Status = ScanRequestStatus.Reported; item.ReportText = report.Trim(); item.ReportedByDoctorId = doctor.DoctorId; item.ReportedAt = DateTime.Now;
        await db.SaveChangesAsync(token);
        await audit.RecordAsync(who.UserId, action, "scan_request", id, cancellationToken: token);
        return true;
    }

    public async Task<bool> CancelAsync(int id, CurrentUser who, CancellationToken token = default)
    {
        if (who.Role is not (UserRole.Doctor or UserRole.Staff or UserRole.Admin)) return false;
        var item = await db.ScanRequests.FindAsync([id], token);
        if (item is null || item.Status is not (ScanRequestStatus.Requested or ScanRequestStatus.Scheduled)) return false;
        if (who.Role == UserRole.Doctor && !await db.Doctors.AnyAsync(x => x.DoctorId == item.RequestedByDoctorId && x.UserId == who.UserId, token)) return false;
        item.Status = ScanRequestStatus.Cancelled;
        await db.SaveChangesAsync(token);
        await audit.RecordAsync(who.UserId, "cancelled", "scan_request", id, cancellationToken: token);
        return true;
    }
}
