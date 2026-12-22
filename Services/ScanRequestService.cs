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

    private Task<int?> GetDoctorIdAsync(int userId) =>
        db.Doctors.AsNoTracking()
            .Where(d => d.UserId == userId)
            .Select(d => (int?)d.DoctorId)
            .FirstOrDefaultAsync();

    private IQueryable<Patient> AssignedPatientsFor(int doctorId) =>
        db.Patients.AsNoTracking()
            .Where(p =>
                p.Visits.Any(v => v.DoctorId == doctorId) ||
                db.Appointments.Any(a =>
                    a.PatientId == p.PatientId &&
                    a.DoctorId == doctorId &&
                    a.Status != AppointmentStatus.Cancelled));

    private Task<bool> CanDoctorAccessPatientAsync(int patientId, int doctorId) =>
        AssignedPatientsFor(doctorId).AnyAsync(p => p.PatientId == patientId);

    public async Task<ScanRequestListViewModel> GetAllAsync(
        ScanStatus? status = null, int? patientId = null, int page = 1, int? doctorUserId = null)
    {
        var query = db.ScanRequests.AsNoTracking().AsQueryable();

        if (doctorUserId is int docUserId)
        {
            var doctorId = await GetDoctorIdAsync(docUserId);
            if (doctorId is null)
            {
                return new ScanRequestListViewModel
                {
                    Items = [],
                    Status = status,
                    PatientId = patientId,
                    Page = 1,
                    PageSize = PageSize,
                    TotalCount = 0
                };
            }

            query = query.Where(s =>
                s.RequestedByDoctorId == doctorId.Value ||
                s.Patient!.Visits.Any(v => v.DoctorId == doctorId.Value) ||
                db.Appointments.Any(a =>
                    a.PatientId == s.PatientId &&
                    a.DoctorId == doctorId.Value &&
                    a.Status != AppointmentStatus.Cancelled));
        }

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

    public async Task<ScanRequest?> GetByIdAsync(int id, int? doctorUserId = null)
    {
        var query = db.ScanRequests.AsNoTracking()
            .Include(s => s.Patient)
            .Include(s => s.RequestedByDoctor).ThenInclude(d => d!.User)
            .Include(s => s.ReportedByDoctor).ThenInclude(d => d!.User)
            .Where(s => s.ScanRequestId == id);

        if (doctorUserId is int docUserId)
        {
            var doctorId = await GetDoctorIdAsync(docUserId);
            if (doctorId is null)
                return null;

            query = query.Where(s =>
                s.RequestedByDoctorId == doctorId.Value ||
                s.Patient!.Visits.Any(v => v.DoctorId == doctorId.Value) ||
                db.Appointments.Any(a =>
                    a.PatientId == s.PatientId &&
                    a.DoctorId == doctorId.Value &&
                    a.Status != AppointmentStatus.Cancelled));
        }

        return await query.FirstOrDefaultAsync();
    }

    public async Task PopulateListsAsync(ScanRequestFormViewModel model, int? doctorUserId = null)
    {
        IQueryable<Patient> patientsQuery = db.Patients.AsNoTracking();
        IQueryable<Visit> visitsQuery = db.Visits.AsNoTracking();

        if (doctorUserId is int docUserId)
        {
            var doctorId = await GetDoctorIdAsync(docUserId);
            if (doctorId is null)
            {
                model.Patients = [];
                model.Visits = [];
                return;
            }

            patientsQuery = AssignedPatientsFor(doctorId.Value);
            visitsQuery = visitsQuery.Where(v =>
                v.DoctorId == doctorId.Value ||
                v.Patient!.Visits.Any(pv => pv.DoctorId == doctorId.Value) ||
                db.Appointments.Any(a =>
                    a.PatientId == v.PatientId &&
                    a.DoctorId == doctorId.Value &&
                    a.Status != AppointmentStatus.Cancelled));
        }

        var patients = await patientsQuery
            .OrderBy(p => p.FullName)
            .Select(p => new { p.PatientId, p.FullName })
            .ToListAsync();
        model.Patients = patients
            .Select(p => new SelectListItem($"{p.FullName} (#{p.PatientId})", p.PatientId.ToString()))
            .ToList();

        var visits = await visitsQuery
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

        if (!await CanDoctorAccessPatientAsync(model.PatientId, doctor.DoctorId))
            return (0, "You can only request scans for patients assigned to you.");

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
            .Where(s => s.ScanRequestId == id && s.Status == ScanStatus.Performed &&
                        (s.RequestedByDoctorId == doctor.DoctorId ||
                         s.Patient!.Visits.Any(v => v.DoctorId == doctor.DoctorId) ||
                         db.Appointments.Any(a =>
                             a.PatientId == s.PatientId &&
                             a.DoctorId == doctor.DoctorId &&
                             a.Status != AppointmentStatus.Cancelled)))
            .ExecuteUpdateAsync(set => set
                .SetProperty(s => s.Status, ScanStatus.Reported)
                .SetProperty(s => s.ReportText, text)
                .SetProperty(s => s.ReportedByDoctorId, doctor.DoctorId)
                .SetProperty(s => s.ReportedAt, now));

        if (rows == 0)
            return "Only a performed scan without a report for one of your patients can be reported.";

        await audit.LogAsync(userId, "report", Entity, id);
        return null;
    }
}
