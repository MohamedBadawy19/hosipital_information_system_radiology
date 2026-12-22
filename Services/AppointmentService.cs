using HospitalSystem.Data;
using HospitalSystem.Models;
using HospitalSystem.Models.ViewModels;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace HospitalSystem.Services;

public sealed class AppointmentService(
    AppDbContext db,
    ICalendarService calendar,
    IConfiguration configuration,
    ILogger<AppointmentService> logger) : IAppointmentService
{
    private int SlotMinutes => Math.Clamp(configuration.GetValue("Appointments:SlotMinutes", 30), 5, 180);
    private int OpenHour => Math.Clamp(configuration.GetValue("Appointments:OpenHour", 9), 0, 23);
    private int CloseHour => Math.Clamp(configuration.GetValue("Appointments:CloseHour", 17), 1, 24);

    public async Task<IReadOnlyList<Appointment>> GetListAsync(
        AppointmentActor actor,
        CancellationToken cancellationToken = default)
    {
        if (actor.Role == UserRole.Patient)
            await ResolvePatientForAccountAsync(actor, cancellationToken);

        var query = db.Appointments
            .AsNoTracking()
            .Include(appointment => appointment.Patient)
            .Include(appointment => appointment.Doctor)
                .ThenInclude(doctor => doctor.User)
            .AsQueryable();

        query = actor.Role switch
        {
            UserRole.Patient => query.Where(appointment => appointment.Patient.UserId == actor.UserId),
            UserRole.Doctor => query.Where(appointment => appointment.Doctor.UserId == actor.UserId),
            UserRole.Staff or UserRole.Admin => query,
            _ => query.Where(_ => false)
        };

        return await query
            .OrderByDescending(appointment => appointment.StartTime)
            .ThenByDescending(appointment => appointment.AppointmentId)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Patient>> GetPatientsForSelectionAsync(
        AppointmentActor actor,
        CancellationToken cancellationToken = default)
    {
        if (actor.Role == UserRole.Patient)
        {
            var ownPatient = await ResolvePatientForAccountAsync(actor, cancellationToken);
            return ownPatient is null ? [] : [ownPatient];
        }

        var query = db.Patients.AsNoTracking().AsQueryable();

        query = actor.Role switch
        {
            UserRole.Staff or UserRole.Admin => query,
            _ => query.Where(_ => false)
        };

        return await query.OrderBy(patient => patient.FullName).ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Doctor>> GetDoctorsForSelectionAsync(
        AppointmentActor actor,
        CancellationToken cancellationToken = default)
    {
        var query = db.Doctors
            .AsNoTracking()
            .Include(doctor => doctor.User)
            .Where(doctor => doctor.User.IsActive);

        if (actor.Role == UserRole.Doctor)
            query = query.Where(doctor => doctor.UserId == actor.UserId);
        else if (actor.Role is not (UserRole.Patient or UserRole.Staff or UserRole.Admin))
            return [];

        return await query.OrderBy(doctor => doctor.User.FullName).ToListAsync(cancellationToken);
    }

    public async Task<Appointment?> FindAsync(
        int id,
        AppointmentActor actor,
        CancellationToken cancellationToken = default)
    {
        if (actor.Role == UserRole.Patient)
            await ResolvePatientForAccountAsync(actor, cancellationToken);

        var appointment = await db.Appointments
            .Include(item => item.Patient)
            .Include(item => item.Doctor)
                .ThenInclude(doctor => doctor.User)
            .SingleOrDefaultAsync(item => item.AppointmentId == id, cancellationToken);

        return appointment is not null && CanAccess(appointment, actor) ? appointment : null;
    }

    public async Task<IReadOnlyList<AppointmentSlotOptionViewModel>> GetSlotsForDayAsync(
        int doctorId,
        DateOnly date,
        CancellationToken cancellationToken = default,
        int? patientId = null,
        int? excludedAppointmentId = null)
    {
        if (CloseHour <= OpenHour || date.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
            return [];

        var doctorIsActive = await db.Doctors.AnyAsync(
            doctor => doctor.DoctorId == doctorId && doctor.User.IsActive,
            cancellationToken);
        if (!doctorIsActive)
            return [];

        var dayStart = date.ToDateTime(TimeOnly.MinValue);
        var occupiedSlots = await db.Appointments
            .Where(appointment => (appointment.DoctorId == doctorId
                || (patientId.HasValue && appointment.PatientId == patientId.Value))
                && appointment.Status == AppointmentStatus.Booked
                && (!excludedAppointmentId.HasValue || appointment.AppointmentId != excludedAppointmentId.Value)
                && appointment.StartTime >= dayStart
                && appointment.StartTime < dayStart.AddDays(1))
            .Select(appointment => new OccupiedAppointmentSlot(appointment.StartTime, appointment.EndTime))
            .ToListAsync(cancellationToken);

        var slots = new List<AppointmentSlotOptionViewModel>();
        var now = DateTime.Now;
        for (var minute = OpenHour * 60; minute + SlotMinutes <= CloseHour * 60; minute += SlotMinutes)
        {
            var slot = new TimeOnly(minute / 60, minute % 60);
            var start = date.ToDateTime(slot);
            var end = start.AddMinutes(SlotMinutes);
            var isReserved = occupiedSlots.Any(occupied => occupied.StartTime < end && occupied.EndTime > start);
            var isPast = start <= now;
            var status = isPast ? "Past" : isReserved ? "Reserved" : "Available";
            slots.Add(new AppointmentSlotOptionViewModel(slot, !isPast && !isReserved, status));
        }

        return slots;
    }

    private sealed record OccupiedAppointmentSlot(DateTime StartTime, DateTime EndTime);

    public async Task<AppointmentResult> BookAsync(
        int patientId,
        int doctorId,
        DateTime start,
        string reason,
        AppointmentActor actor,
        CancellationToken cancellationToken = default)
    {
        if (actor.Role == UserRole.Doctor)
            return AppointmentResult.Failure("Doctors cannot book appointments. Patients, staff, or administrators can create bookings.");

        var validationError = await ValidateBookingAsync(
            patientId, doctorId, start, reason, actor, excludedAppointmentId: null, cancellationToken);
        if (validationError is not null)
            return AppointmentResult.Failure(validationError);

        var now = DateTime.Now;
        var appointment = new Appointment
        {
            PatientId = patientId,
            DoctorId = doctorId,
            StartTime = start,
            EndTime = start.AddMinutes(SlotMinutes),
            Status = AppointmentStatus.Booked,
            Reason = reason.Trim(),
            CreatedBy = actor.UserId,
            CreatedAt = now,
            UpdatedAt = now
        };

        db.Appointments.Add(appointment);
        if (!await SaveWithoutSlotConflictAsync(cancellationToken))
            return AppointmentResult.Failure("That slot was just taken. Choose another available time.");

        await LoadRelationsAsync(appointment, cancellationToken);
        await SynchronizeCalendarAsync(appointment, cancellationToken);
        return AppointmentResult.Success(appointment);
    }

    public async Task<AppointmentResult> RescheduleAsync(
        int id,
        int patientId,
        int doctorId,
        DateTime start,
        string reason,
        AppointmentActor actor,
        CancellationToken cancellationToken = default)
    {
        var appointment = await FindAsync(id, actor, cancellationToken);
        if (appointment is null)
            return AppointmentResult.Failure("Appointment not found.");
        if (appointment.Status != AppointmentStatus.Booked || appointment.StartTime <= DateTime.Now)
            return AppointmentResult.Failure("Only future booked appointments can be rescheduled.");

        var validationError = await ValidateBookingAsync(
            patientId, doctorId, start, reason, actor, appointment.AppointmentId, cancellationToken);
        if (validationError is not null)
            return AppointmentResult.Failure(validationError);

        appointment.PatientId = patientId;
        appointment.DoctorId = doctorId;
        appointment.StartTime = start;
        appointment.EndTime = start.AddMinutes(SlotMinutes);
        appointment.Reason = reason.Trim();
        appointment.UpdatedAt = DateTime.Now;

        if (!await SaveWithoutSlotConflictAsync(cancellationToken))
            return AppointmentResult.Failure("That slot was just taken. Choose another available time.");

        await LoadRelationsAsync(appointment, cancellationToken);
        await SynchronizeCalendarAsync(appointment, cancellationToken);
        return AppointmentResult.Success(appointment);
    }

    public async Task<AppointmentResult> CancelAsync(
        int id,
        AppointmentActor actor,
        CancellationToken cancellationToken = default)
    {
        var appointment = await FindAsync(id, actor, cancellationToken);
        if (appointment is null)
            return AppointmentResult.Failure("Appointment not found.");
        if (appointment.Status != AppointmentStatus.Booked)
            return AppointmentResult.Failure("Only booked appointments can be cancelled.");

        appointment.Status = AppointmentStatus.Cancelled;
        appointment.UpdatedAt = DateTime.Now;
        await db.SaveChangesAsync(cancellationToken);
        await SynchronizeCalendarAsync(appointment, cancellationToken);
        return AppointmentResult.Success(appointment);
    }

    public async Task<AppointmentResult> RetrySyncAsync(
        int id,
        AppointmentActor actor,
        CancellationToken cancellationToken = default)
    {
        if (actor.Role is not (UserRole.Staff or UserRole.Admin))
            return AppointmentResult.Failure("Only staff can retry calendar synchronization.");

        var appointment = await db.Appointments
            .Include(item => item.Patient)
            .Include(item => item.Doctor)
                .ThenInclude(doctor => doctor.User)
            .SingleOrDefaultAsync(item => item.AppointmentId == id, cancellationToken);
        if (appointment is null)
            return AppointmentResult.Failure("Appointment not found.");

        await SynchronizeCalendarAsync(appointment, cancellationToken);
        return AppointmentResult.Success(appointment);
    }

    public async Task<AppointmentResult> CompleteAsync(
        int id,
        AppointmentActor actor,
        CancellationToken cancellationToken = default)
    {
        if (actor.Role is not (UserRole.Admin or UserRole.Doctor))
            return AppointmentResult.Failure("Only an administrator or doctor can complete an appointment.");

        var appointment = await db.Appointments
            .Include(item => item.Doctor)
            .SingleOrDefaultAsync(item => item.AppointmentId == id, cancellationToken);
        if (appointment is null)
            return AppointmentResult.Failure("Appointment not found.");
        if (actor.Role == UserRole.Doctor && appointment.Doctor.UserId != actor.UserId)
            return AppointmentResult.Failure("Doctors can complete only their own appointments.");
        if (appointment.Status != AppointmentStatus.Booked)
            return AppointmentResult.Failure("Only booked appointments can be completed.");
        if (appointment.StartTime > DateTime.Now)
            return AppointmentResult.Failure("An appointment can be completed after its scheduled time.");
        if (!await db.Visits.AnyAsync(visit => visit.AppointmentId == id, cancellationToken))
            return AppointmentResult.Failure("This appointment is not linked to a visit yet.");

        appointment.Status = AppointmentStatus.Completed;
        appointment.UpdatedAt = DateTime.Now;
        await db.SaveChangesAsync(cancellationToken);
        return AppointmentResult.Success(appointment);
    }

    private async Task<string?> ValidateBookingAsync(
        int patientId,
        int doctorId,
        DateTime start,
        string reason,
        AppointmentActor actor,
        int? excludedAppointmentId,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(reason) || reason.Length > 500)
            return "Enter an appointment reason using 500 characters or fewer.";
        if (start <= DateTime.Now)
            return "Choose a future appointment time.";

        var minutesAfterOpening = start.Hour * 60 + start.Minute - OpenHour * 60;
        var slotIsAligned = minutesAfterOpening >= 0 && minutesAfterOpening % SlotMinutes == 0;
        var slotFitsWorkingHours = start.Hour * 60 + start.Minute + SlotMinutes <= CloseHour * 60;
        var isWeekend = start.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday;
        var hasWholeMinutePrecision = start.Ticks % TimeSpan.TicksPerMinute == 0;

        if (CloseHour <= OpenHour || !hasWholeMinutePrecision || !slotIsAligned || !slotFitsWorkingHours || isWeekend)
        {
            return $"Appointments are available Monday to Friday between {OpenHour:00}:00 and {CloseHour:00}:00, " +
                   $"on {SlotMinutes}-minute slots.";
        }

        var patient = await db.Patients
            .SingleOrDefaultAsync(item => item.PatientId == patientId, cancellationToken);
        if (patient is null)
            return "The selected patient is unavailable.";

        var doctor = await db.Doctors
            .Include(item => item.User)
            .SingleOrDefaultAsync(item => item.DoctorId == doctorId && item.User.IsActive, cancellationToken);
        if (doctor is null)
            return "The selected doctor is unavailable.";

        if (actor.Role == UserRole.Patient && patient.UserId != actor.UserId)
            return "Patients can only book appointments for themselves.";
        if (actor.Role is not (UserRole.Patient or UserRole.Staff or UserRole.Admin))
            return "You are not allowed to book appointments.";

        var end = start.AddMinutes(SlotMinutes);
        var hasOverlap = await db.Appointments.AnyAsync(item =>
            item.Status == AppointmentStatus.Booked
            && item.AppointmentId != excludedAppointmentId
            && (item.DoctorId == doctorId || item.PatientId == patientId)
            && item.StartTime < end
            && item.EndTime > start,
            cancellationToken);

        return hasOverlap
            ? "The patient or doctor already has an appointment during that time."
            : null;
    }

    private static bool CanAccess(Appointment appointment, AppointmentActor actor) => actor.Role switch
    {
        UserRole.Admin or UserRole.Staff => true,
        UserRole.Doctor => appointment.Doctor.UserId == actor.UserId,
        UserRole.Patient => appointment.Patient.UserId == actor.UserId,
        _ => false
    };

    private async Task<Patient?> ResolvePatientForAccountAsync(
        AppointmentActor actor,
        CancellationToken cancellationToken)
    {
        var linkedPatient = await db.Patients.SingleOrDefaultAsync(
            patient => patient.UserId == actor.UserId,
            cancellationToken);
        if (linkedPatient is not null)
            return linkedPatient;

        var email = actor.Email.Trim().ToLowerInvariant();
        if (string.IsNullOrWhiteSpace(email))
            return null;

        // Link only when this email identifies exactly one unlinked patient record.
        // Ambiguous matches remain for staff to resolve through Patients > Link Account.
        var matches = await db.Patients
            .Where(patient => patient.UserId == null
                && patient.Email != null
                && patient.Email.ToLower() == email)
            .Take(2)
            .ToListAsync(cancellationToken);
        if (matches.Count != 1)
            return null;

        var patientToLink = matches[0];
        patientToLink.UserId = actor.UserId;
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            return patientToLink;
        }
        catch (DbUpdateException exception) when (IsPatientAccountLinkConflict(exception))
        {
            db.Entry(patientToLink).State = EntityState.Detached;
            return await db.Patients.SingleOrDefaultAsync(
                patient => patient.UserId == actor.UserId,
                cancellationToken);
        }
    }

    private static bool IsPatientAccountLinkConflict(DbUpdateException exception) =>
        exception.InnerException is PostgresException postgresException
        && postgresException.SqlState == PostgresErrorCodes.UniqueViolation
        && postgresException.ConstraintName == "ux_patients_user_id";

    private async Task<bool> SaveWithoutSlotConflictAsync(CancellationToken cancellationToken)
    {
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException exception) when (IsAppointmentSlotConflict(exception))
        {
            logger.LogInformation(exception, "Appointment slot was claimed by another request.");
            db.ChangeTracker.Clear();
            return false;
        }
    }

    private static bool IsAppointmentSlotConflict(DbUpdateException exception)
    {
        if (exception.InnerException is not PostgresException postgresException
            || postgresException.SqlState != PostgresErrorCodes.UniqueViolation)
        {
            return false;
        }

        return postgresException.ConstraintName is
            "ux_appointments_doctor_start_active" or "ux_appointments_patient_start_active";
    }

    private async Task LoadRelationsAsync(Appointment appointment, CancellationToken cancellationToken)
    {
        appointment.Patient = await db.Patients
            .SingleAsync(patient => patient.PatientId == appointment.PatientId, cancellationToken);
        appointment.Doctor = await db.Doctors
            .Include(doctor => doctor.User)
            .SingleAsync(doctor => doctor.DoctorId == appointment.DoctorId, cancellationToken);
    }

    private async Task SynchronizeCalendarAsync(Appointment appointment, CancellationToken cancellationToken)
    {
        CalendarSyncResult result;
        if (appointment.Status == AppointmentStatus.Cancelled)
        {
            result = string.IsNullOrWhiteSpace(appointment.CalendarEventId)
                ? new CalendarSyncResult(true, null, Configured: true)
                : await calendar.DeleteAsync(appointment, cancellationToken);
        }
        else if (string.IsNullOrWhiteSpace(appointment.CalendarEventId))
        {
            result = await calendar.CreateAsync(appointment, cancellationToken);
        }
        else
        {
            result = await calendar.UpdateAsync(appointment, cancellationToken);
        }

        appointment.CalendarEventId = result.EventId;
        appointment.CalendarSyncStatus = !result.Configured
            ? CalendarSyncStatus.NotConfigured
            : result.Succeeded
                ? CalendarSyncStatus.Synced
                : CalendarSyncStatus.Failed;
        appointment.UpdatedAt = DateTime.Now;

        if (!result.Succeeded && result.Configured)
        {
            logger.LogWarning(
                "Calendar sync failed for appointment {AppointmentId}: {Error}",
                appointment.AppointmentId,
                result.Error);
        }

        await db.SaveChangesAsync(cancellationToken);
    }
}
