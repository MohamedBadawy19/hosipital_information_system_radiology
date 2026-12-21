using HospitalSystem.Data;
using HospitalSystem.Models;
using HospitalSystem.Models.ViewModels;
using HospitalSystem.Security;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace HospitalSystem.Services;

public sealed class AppointmentService(AppDbContext db, ICalendarService calendar, IAuditService audit, IConfiguration settings, ILogger<AppointmentService> logger) : IAppointmentService
{
    public async Task<PagedResult<Appointment>> GetListAsync(CurrentUser who, int page = 1, int pageSize = 20, CancellationToken cancellationToken = default)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);
        var query = db.Appointments.AsNoTracking().Include(x => x.Patient).Include(x => x.Doctor).ThenInclude(x => x.User).AsQueryable();
        if (who.Role == UserRole.Patient) query = query.Where(x => x.Patient.UserId == who.UserId);
        else if (who.Role == UserRole.Doctor) query = query.Where(x => x.Doctor.UserId == who.UserId);
        else if (who.Role is not (UserRole.Staff or UserRole.Admin)) query = query.Where(_ => false);
        var count = await query.CountAsync(cancellationToken);
        var items = await query.OrderByDescending(x => x.StartTime).ThenByDescending(x => x.AppointmentId)
            .Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(cancellationToken);
        return new(items, page, pageSize, count);
    }

    public async Task<IReadOnlyList<Patient>> GetPatientsForSelectionAsync(CurrentUser who, CancellationToken cancellationToken = default)
    {
        var query = db.Patients.AsNoTracking().Where(x => x.IsActive).AsQueryable();
        if (who.Role == UserRole.Patient) query = query.Where(x => x.UserId == who.UserId);
        else if (who.Role == UserRole.Doctor) query = query.Where(x => x.Appointments.Any(a => a.Doctor.UserId == who.UserId) || x.Visits.Any(v => v.Doctor != null && v.Doctor.UserId == who.UserId));
        else if (who.Role is not (UserRole.Staff or UserRole.Admin)) return [];
        return await query.OrderBy(x => x.FullName).ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Doctor>> GetDoctorsForSelectionAsync(CurrentUser who, CancellationToken cancellationToken = default)
    {
        var query = db.Doctors.AsNoTracking().Include(x => x.User).Where(x => x.User.IsActive).AsQueryable();
        if (who.Role == UserRole.Doctor) query = query.Where(x => x.UserId == who.UserId);
        else if (who.Role is not (UserRole.Patient or UserRole.Staff or UserRole.Admin)) return [];
        return await query.OrderBy(x => x.User.FullName).ToListAsync(cancellationToken);
    }

    public async Task<Appointment?> FindAsync(int id, CurrentUser who, CancellationToken cancellationToken = default)
    {
        var item = await db.Appointments.Include(x => x.Patient).Include(x => x.Doctor).ThenInclude(x => x.User)
            .SingleOrDefaultAsync(x => x.AppointmentId == id, cancellationToken);
        return item is not null && CanAccess(item, who) ? item : null;
    }

    public async Task<IReadOnlyList<TimeOnly>> GetAvailableSlotsAsync(int doctorId, DateOnly date, CancellationToken cancellationToken = default)
    {
        var slotMinutes = Math.Clamp(settings.GetValue("Appointments:SlotMinutes", 30), 5, 180);
        var open = settings.GetValue("Appointments:OpenHour", 9);
        var close = settings.GetValue("Appointments:CloseHour", 17);
        var dayStart = date.ToDateTime(TimeOnly.MinValue);
        if (date.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday || !await db.Doctors.AnyAsync(x => x.DoctorId == doctorId, cancellationToken)) return [];
        var occupied = await db.Appointments.Where(x => x.DoctorId == doctorId && x.Status == AppointmentStatus.Booked && x.StartTime.Date == dayStart.Date)
            .Select(x => x.StartTime).ToListAsync(cancellationToken);
        var now = DateTime.Now;
        var slots = new List<TimeOnly>();
        for (var minute = open * 60; minute + slotMinutes <= close * 60; minute += slotMinutes)
        {
            var slot = new TimeOnly(minute / 60, minute % 60);
            var start = date.ToDateTime(slot);
            if (start > now && occupied.All(x => x != start)) slots.Add(slot);
        }
        return slots;
    }

    public async Task<AppointmentResult> BookAsync(int patientId, int doctorId, DateTime start, string reason, CurrentUser who, CancellationToken cancellationToken = default)
    {
        var validation = await ValidateAsync(patientId, doctorId, start, who, null, cancellationToken);
        if (validation is not null) return new(null, validation);
        var appointment = new Appointment
        {
            PatientId = patientId, DoctorId = doctorId, StartTime = start,
            EndTime = start.AddMinutes(settings.GetValue("Appointments:SlotMinutes", 30)), Status = AppointmentStatus.Booked,
            Reason = reason.Trim(), CreatedBy = who.UserId, CreatedAt = DateTime.Now, UpdatedAt = DateTime.Now
        };
        db.Appointments.Add(appointment);
        if (!await SaveWithoutConflictAsync(cancellationToken)) return new(null, "That slot was just taken. Choose another available time.");
        await LoadRelationsAsync(appointment, cancellationToken);
        await SyncAsync(appointment, cancellationToken);
        await audit.RecordAsync(who.UserId, "booked", "appointment", appointment.AppointmentId, cancellationToken: cancellationToken);
        return new(appointment, null);
    }

    public async Task<AppointmentResult> RescheduleAsync(int id, int patientId, int doctorId, DateTime start, string reason, CurrentUser who, CancellationToken cancellationToken = default)
    {
        var appointment = await FindAsync(id, who, cancellationToken);
        if (appointment is null) return new(null, "Appointment not found.");
        if (appointment.Status != AppointmentStatus.Booked || appointment.StartTime <= DateTime.Now) return new(null, "Only future booked appointments can be rescheduled.");
        var validation = await ValidateAsync(patientId, doctorId, start, who, id, cancellationToken);
        if (validation is not null) return new(null, validation);
        appointment.PatientId = patientId; appointment.DoctorId = doctorId; appointment.StartTime = start;
        appointment.EndTime = start.AddMinutes(settings.GetValue("Appointments:SlotMinutes", 30)); appointment.Reason = reason.Trim(); appointment.UpdatedAt = DateTime.Now;
        if (!await SaveWithoutConflictAsync(cancellationToken)) return new(null, "That slot was just taken. Choose another available time.");
        await LoadRelationsAsync(appointment, cancellationToken);
        await SyncAsync(appointment, cancellationToken);
        await audit.RecordAsync(who.UserId, "rescheduled", "appointment", appointment.AppointmentId, cancellationToken: cancellationToken);
        return new(appointment, null);
    }

    public async Task<AppointmentResult> CancelAsync(int id, CurrentUser who, CancellationToken cancellationToken = default)
    {
        var appointment = await FindAsync(id, who, cancellationToken);
        if (appointment is null) return new(null, "Appointment not found.");
        if (appointment.Status != AppointmentStatus.Booked) return new(null, "Only booked appointments can be cancelled.");
        appointment.Status = AppointmentStatus.Cancelled;
        appointment.UpdatedAt = DateTime.Now;
        await db.SaveChangesAsync(cancellationToken);
        await SyncAsync(appointment, cancellationToken);
        await audit.RecordAsync(who.UserId, "cancelled", "appointment", appointment.AppointmentId, cancellationToken: cancellationToken);
        return new(appointment, null);
    }

    public async Task<AppointmentResult> RetrySyncAsync(int id, CurrentUser who, CancellationToken cancellationToken = default)
    {
        if (who.Role is not (UserRole.Staff or UserRole.Admin)) return new(null, "Only staff can retry calendar synchronization.");
        var item = await db.Appointments.Include(x => x.Patient).Include(x => x.Doctor).ThenInclude(x => x.User)
            .SingleOrDefaultAsync(x => x.AppointmentId == id, cancellationToken);
        if (item is null) return new(null, "Appointment not found.");
        await SyncAsync(item, cancellationToken);
        await audit.RecordAsync(who.UserId, "calendar_sync_retried", "appointment", item.AppointmentId, cancellationToken: cancellationToken);
        return new(item, null);
    }

    public async Task<AppointmentResult> MarkCompletedAsync(int id, CurrentUser who, CancellationToken cancellationToken = default)
    {
        var appointment = await FindAsync(id, who, cancellationToken);
        if (appointment is null || who.Role != UserRole.Doctor || appointment.Doctor.UserId != who.UserId) return new(null, "Appointment not found.");
        if (appointment.Status != AppointmentStatus.Booked) return new(null, "Only booked appointments can be completed.");
        appointment.Status = AppointmentStatus.Completed;
        appointment.UpdatedAt = DateTime.Now;
        await db.SaveChangesAsync(cancellationToken);
        await audit.RecordAsync(who.UserId, "completed", "appointment", appointment.AppointmentId, cancellationToken: cancellationToken);
        return new(appointment, null);
    }

    private async Task<string?> ValidateAsync(int patientId, int doctorId, DateTime start, CurrentUser who, int? excludedId, CancellationToken token)
    {
        if (start <= DateTime.Now) return "Choose a future appointment time.";
        var slotMinutes = Math.Clamp(settings.GetValue("Appointments:SlotMinutes", 30), 5, 180);
        var open = settings.GetValue("Appointments:OpenHour", 9);
        var close = settings.GetValue("Appointments:CloseHour", 17);
        if ((start.Hour * 60 + start.Minute - open * 60) % slotMinutes != 0 || start.Second != 0 || start.Hour < open || start.Hour * 60 + start.Minute + slotMinutes > close * 60 || start.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
            return $"Appointments are available Monday to Friday, {open:00}:00 to {close - 1:00}:30, on {slotMinutes}-minute slots.";
        var patient = await db.Patients.SingleOrDefaultAsync(x => x.PatientId == patientId && x.IsActive, token);
        var doctor = await db.Doctors.Include(x => x.User).SingleOrDefaultAsync(x => x.DoctorId == doctorId && x.User.IsActive, token);
        if (patient is null) return "The selected patient is unavailable.";
        if (doctor is null) return "The selected doctor is unavailable.";
        if (who.Role == UserRole.Patient && patient.UserId != who.UserId) return "Patients can only book appointments for themselves.";
        if (who.Role == UserRole.Doctor && doctor.UserId != who.UserId) return "Doctors can only book appointments with themselves.";
        if (who.Role is not (UserRole.Patient or UserRole.Doctor or UserRole.Staff or UserRole.Admin)) return "You are not allowed to book appointments.";
        var end = start.AddMinutes(slotMinutes);
        var conflict = await db.Appointments.AnyAsync(x => x.Status == AppointmentStatus.Booked && x.AppointmentId != excludedId &&
            (x.DoctorId == doctorId || x.PatientId == patientId) && x.StartTime < end && x.EndTime > start, token);
        return conflict ? "The patient or doctor already has an appointment during that time." : null;
    }

    private bool CanAccess(Appointment item, CurrentUser who) => who.Role switch
    {
        UserRole.Admin or UserRole.Staff => true,
        UserRole.Doctor => item.Doctor.UserId == who.UserId,
        UserRole.Patient => item.Patient.UserId == who.UserId,
        _ => false
    };

    private async Task<bool> SaveWithoutConflictAsync(CancellationToken token)
    {
        try { await db.SaveChangesAsync(token); return true; }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        { logger.LogWarning(ex, "Appointment slot uniqueness conflict."); db.ChangeTracker.Clear(); return false; }
    }

    private async Task LoadRelationsAsync(Appointment item, CancellationToken token)
    {
        await db.Entry(item).Reference(x => x.Patient).LoadAsync(token);
        await db.Entry(item).Reference(x => x.Doctor).Query().Include(x => x.User).LoadAsync(token);
    }

    private async Task SyncAsync(Appointment item, CancellationToken token)
    {
        CalendarSyncResult result;
        if (item.Status == AppointmentStatus.Cancelled && string.IsNullOrWhiteSpace(item.CalendarEventId))
            result = new(true, null, true);
        else if (item.Status == AppointmentStatus.Cancelled)
            result = await calendar.DeleteAsync(item, token);
        else if (string.IsNullOrWhiteSpace(item.CalendarEventId))
            result = await calendar.CreateAsync(item, token);
        else
            result = await calendar.UpdateAsync(item, token);
        item.CalendarEventId = result.EventId;
        item.CalendarSyncStatus = !result.Configured ? CalendarSyncStatus.NotConfigured : result.Succeeded ? CalendarSyncStatus.Synced : CalendarSyncStatus.Failed;
        if (!result.Succeeded && result.Configured) logger.LogWarning("Calendar sync failed for appointment {AppointmentId}: {Error}", item.AppointmentId, result.Error);
        item.UpdatedAt = DateTime.Now;
        await db.SaveChangesAsync(token);
    }
}
