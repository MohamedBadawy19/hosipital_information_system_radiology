using HospitalSystem.Data;
using HospitalSystem.Models;
using HospitalSystem.Models.ViewModels;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace HospitalSystem.Services;

public class ScanRequestService(AppDbContext db, IDoctorService doctors, IAuditService audit)
    : IScanRequestService
{
    private const string Entity = "scan_request";
    private const int PageSize = 25;

    public async Task<ScanRequestListViewModel> GetAllAsync(
        ScanStatus? status = null, int? patientId = null, int page = 1)
    {
        var query = db.ScanRequests.AsNoTracking().AsQueryable();

        if (status.HasValue)
            query = query.Where(s => s.Status == status.Value);
        if (patientId.HasValue)
            query = query.Where(s => s.PatientId == patientId.Value);

        var totalCount = await query.CountAsync();
        var totalPages = (int)Math.Ceiling(totalCount / (double)PageSize);
        page = totalPages == 0 ? 1 : Math.Clamp(page, 1, totalPages);

        var items = await query
            .OrderByDescending(s => s.RequestedAt)
            .ThenByDescending(s => s.ScanRequestId)
            .Skip((page - 1) * PageSize)
            .Take(PageSize)
            .Select(s => new ScanRequestListItemViewModel
            {
                ScanRequestId = s.ScanRequestId,
                PatientName = s.Patient == null ? null : s.Patient.FullName,
                Modality = s.Modality,
                BodyPart = s.BodyPart,
                Status = s.Status,
                RequestedAt = s.RequestedAt
            })
            .ToListAsync();

        return new ScanRequestListViewModel
        {
            Items = items,
            Status = status,
            PatientId = patientId,
            Page = page,
            PageSize = PageSize,
            TotalCount = totalCount
        };

        /*
         * Previous version: loaded every matching row and the full Patient entity,
         * then returned the unbounded result set to the view.
         *
         * var query = db.ScanRequests.AsNoTracking().Include(s => s.Patient).AsQueryable();
         *
         * if (status.HasValue)
         *     query = query.Where(s => s.Status == status.Value);
         * if (patientId.HasValue)
         *     query = query.Where(s => s.PatientId == patientId.Value);
         *
         * return await query.OrderByDescending(s => s.RequestedAt).ToListAsync();
         */
    }

    public async Task<ScanRequest?> GetByIdAsync(int id) =>
        await db.ScanRequests.AsNoTracking()
            .Include(s => s.Patient)
            .Include(s => s.RequestedByDoctor).ThenInclude(d => d!.User)
            .Include(s => s.ReportedByDoctor).ThenInclude(d => d!.User)
            .FirstOrDefaultAsync(s => s.ScanRequestId == id);

    public async Task PopulateListsAsync(ScanRequestFormViewModel model)
    {
        var patients = await db.Patients.AsNoTracking()
            .OrderBy(p => p.FullName)
            .Select(p => new { p.PatientId, p.FullName })
            .ToListAsync();
        model.Patients = patients
            .Select(p => new SelectListItem($"{p.FullName} (#{p.PatientId})", p.PatientId.ToString()))
            .ToList();

        var visits = await db.Visits.AsNoTracking()
            .OrderByDescending(v => v.VisitDate)
            .Select(v => new
            {
                v.VisitId,
                PatientName = v.Patient == null ? null : v.Patient.FullName,
                v.VisitType,
                v.VisitDate
            })
            .ToListAsync();
        model.Visits = visits
            .Select(v => new SelectListItem(
                $"{v.PatientName}: {v.VisitType}, {v.VisitDate:dd MMM yyyy}", v.VisitId.ToString()))
            .ToList();

        /*
         * Previous version: loaded full Patient and Visit entities before creating
         * dropdown options. The projections above fetch only fields used by the form.
         *
         * var patients = await db.Patients.AsNoTracking().OrderBy(p => p.FullName).ToListAsync();
         * model.Patients = patients
         *     .Select(p => new SelectListItem($"{p.FullName} (#{p.PatientId})", p.PatientId.ToString()))
         *     .ToList();
         *
         * var visits = await db.Visits.AsNoTracking()
         *     .Include(v => v.Patient)
         *     .OrderByDescending(v => v.VisitDate)
         *     .ToListAsync();
         * model.Visits = visits
         *     .Select(v => new SelectListItem(
         *         $"{v.Patient?.FullName}: {v.VisitType}, {v.VisitDate:dd MMM yyyy}", v.VisitId.ToString()))
         *     .ToList();
         */
    }

    public async Task<(int Id, string? Error)> CreateAsync(ScanRequestFormViewModel model, int userId)
    {
        var doctor = await doctors.GetByUserIdAsync(userId);
        if (doctor == null)
            return (0, "Your account has no doctor profile yet. Ask an administrator to create one.");

        if (!ScanRequestFormViewModel.Modalities.Contains(model.Modality))
            return (0, "Choose a modality from the list.");

        if (!await db.Patients.AnyAsync(p => p.PatientId == model.PatientId))
            return (0, "The selected patient does not exist.");

        if (model.VisitId.HasValue && !await db.Visits.AnyAsync(v =>
                v.VisitId == model.VisitId.Value && v.PatientId == model.PatientId))
            return (0, "The selected visit belongs to a different patient.");

        var request = new ScanRequest
        {
            PatientId = model.PatientId,
            VisitId = model.VisitId,
            RequestedByDoctorId = doctor.DoctorId,
            Modality = model.Modality,
            BodyPart = model.BodyPart.Trim(),
            ClinicalNotes = model.ClinicalNotes?.Trim(),
            Status = ScanStatus.Requested,
            RequestedAt = DateTime.Now
        };

        db.ScanRequests.Add(request);
        await db.SaveChangesAsync();
        await audit.LogAsync(userId, "create", Entity, request.ScanRequestId);

        return (request.ScanRequestId, null);
    }

    // The status filter inside each update means two users cannot both move the same request.
    public async Task<string?> ScheduleAsync(int id, DateTime scheduledFor, int userId)
    {
        if (scheduledFor <= DateTime.Now)
            return "Choose a date and time in the future.";

        var rows = await db.ScanRequests
            .Where(s => s.ScanRequestId == id &&
                        (s.Status == ScanStatus.Requested || s.Status == ScanStatus.Scheduled))
            .ExecuteUpdateAsync(set => set
                .SetProperty(s => s.Status, ScanStatus.Scheduled)
                .SetProperty(s => s.ScheduledFor, scheduledFor));

        if (rows == 0)
            return "This scan can no longer be scheduled.";

        await audit.LogAsync(userId, "schedule", Entity, id);
        return null;
    }

    public async Task<string?> MarkPerformedAsync(int id, int userId)
    {
        var now = DateTime.Now;
        var rows = await db.ScanRequests
            .Where(s => s.ScanRequestId == id && s.Status == ScanStatus.Scheduled)
            .ExecuteUpdateAsync(set => set
                .SetProperty(s => s.Status, ScanStatus.Performed)
                .SetProperty(s => s.PerformedAt, now)
                .SetProperty(s => s.PerformedBy, userId));

        if (rows == 0)
            return "Only a scheduled scan can be marked as performed.";

        await audit.LogAsync(userId, "perform", Entity, id);
        return null;
    }

    public async Task<string?> ReportAsync(int id, string reportText, int userId)
    {
        var doctor = await doctors.GetByUserIdAsync(userId);
        if (doctor == null)
            return "Your account has no doctor profile yet. Ask an administrator to create one.";

        if (string.IsNullOrWhiteSpace(reportText))
            return "Write the report before saving.";

        var text = reportText.Trim();
        var now = DateTime.Now;
        var rows = await db.ScanRequests
            .Where(s => s.ScanRequestId == id && s.Status == ScanStatus.Performed)
            .ExecuteUpdateAsync(set => set
                .SetProperty(s => s.Status, ScanStatus.Reported)
                .SetProperty(s => s.ReportText, text)
                .SetProperty(s => s.ReportedByDoctorId, doctor.DoctorId)
                .SetProperty(s => s.ReportedAt, now));

        if (rows == 0)
            return "Only a performed scan without a report can be reported.";

        await audit.LogAsync(userId, "report", Entity, id);
        return null;
    }
}
