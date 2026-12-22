using HospitalSystem.Data;
using HospitalSystem.Models;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace HospitalSystem.Services;

public class VisitService(AppDbContext context) : IVisitService
{
    private Task<int?> GetDoctorIdAsync(int userId) =>
        context.Doctors
            .Where(d => d.UserId == userId)
            .Select(d => (int?)d.DoctorId)
            .SingleOrDefaultAsync();

    // A doctor sees only their own rows; Staff/Admin (null) see everything.
    private IQueryable<Visit> VisitsFor(int? doctorUserId) =>
        context.Visits
            .Include(v => v.Patient)
            .Include(v => v.Doctor!).ThenInclude(d => d.User)
            .Include(v => v.Appointment)
            .Where(v => doctorUserId == null || v.Doctor!.UserId == doctorUserId);

    public async Task<IReadOnlyList<Visit>> GetPatientHistoryAsync(int patientId) =>
        await VisitsFor(null)
            .AsNoTracking()
            .Where(v => v.PatientId == patientId)
            .OrderByDescending(v => v.VisitDate)
            .ToListAsync();

    public async Task<IReadOnlyList<Visit>> GetPatientHistoryForDoctorAsync(int patientId, int userId) =>
        await CanDoctorAccessPatientAsync(patientId, userId)
            ? await GetPatientHistoryAsync(patientId)
            : [];

    public async Task<bool> CanDoctorAccessPatientAsync(int patientId, int userId)
    {
        var doctorId = await GetDoctorIdAsync(userId);
        if (doctorId is null)
            return false;

        return await context.Visits.AnyAsync(v => v.PatientId == patientId && v.DoctorId == doctorId)
            || await context.Appointments.AnyAsync(a => a.PatientId == patientId
                && a.DoctorId == doctorId
                && a.Status != AppointmentStatus.Cancelled);
    }

    public Task<Visit?> GetByIdAsync(int visitId, int? doctorUserId) =>
        VisitsFor(doctorUserId).FirstOrDefaultAsync(v => v.VisitId == visitId);

    // Only an appointment that can be turned into a visit right now.
    public Task<Appointment?> GetAppointmentForVisitAsync(int appointmentId, int? doctorUserId)
    {
        var tomorrow = DateTime.Today.AddDays(1);
        return context.Appointments
            .Include(a => a.Patient)
            .Include(a => a.Doctor).ThenInclude(d => d.User)
            .FirstOrDefaultAsync(a => a.AppointmentId == appointmentId
                && a.Status == AppointmentStatus.Booked
                && a.StartTime < tomorrow
                && a.Visit == null
                && (doctorUserId == null || a.Doctor.UserId == doctorUserId));
    }

    public async Task<IReadOnlyList<Patient>> GetPatientsForSelectionAsync(int? doctorUserId)
    {
        var query = context.Patients.AsNoTracking();

        if (doctorUserId is int userId)
        {
            var doctorId = await GetDoctorIdAsync(userId);
            if (doctorId is null)
                return [];

            query = query.Where(p =>
                context.Visits.Any(v => v.PatientId == p.PatientId && v.DoctorId == doctorId)
                || context.Appointments.Any(a => a.PatientId == p.PatientId
                    && a.DoctorId == doctorId
                    && a.Status != AppointmentStatus.Cancelled));
        }

        return await query.OrderBy(p => p.FullName).ToListAsync();
    }

    public async Task<IReadOnlyList<Doctor>> GetDoctorsForSelectionAsync() =>
        await context.Doctors
            .AsNoTracking()
            .Include(d => d.User)
            .Where(d => d.User.IsActive)
            .OrderBy(d => d.User.FullName)
            .ToListAsync();

    public async Task<string?> CreateAsync(Visit visit, int? doctorUserId)
    {
        var error = ValidateDetails(visit);
        if (error is not null)
            return error;

        if (visit.AppointmentId is int appointmentId)
        {
            var appointment = await GetAppointmentForVisitAsync(appointmentId, doctorUserId);
            if (appointment is null)
                return "This appointment cannot be recorded. It may be in the future, cancelled, already recorded, or not yours.";
            if (visit.VisitDate.Date != appointment.StartTime.Date)
                return "The visit date must be the same day as the appointment.";

            // The appointment decides these; browser values are ignored.
            visit.PatientId = appointment.PatientId;
            visit.DoctorId = appointment.DoctorId;
            appointment.Status = AppointmentStatus.Completed;
            appointment.UpdatedAt = DateTime.Now;
        }
        else
        {
            // Walk-in
            if (doctorUserId is int userId)
            {
                var doctorId = await GetDoctorIdAsync(userId);
                if (doctorId is null || !await CanDoctorAccessPatientAsync(visit.PatientId, userId))
                    return "You cannot record a visit for this patient.";
                visit.DoctorId = doctorId.Value;
            }

            if (!await context.Patients.AnyAsync(p => p.PatientId == visit.PatientId))
                return "Select a patient.";
            if (!await context.Doctors.AnyAsync(d => d.DoctorId == visit.DoctorId && d.User.IsActive))
                return "Select a doctor.";

            var day = visit.VisitDate.Date;
            var nextDay = day.AddDays(1);
            if (await context.Appointments.AnyAsync(a => a.PatientId == visit.PatientId
                    && a.DoctorId == visit.DoctorId
                    && a.Status == AppointmentStatus.Booked
                    && a.StartTime >= day && a.StartTime < nextDay))
                return "This patient has a booked appointment with this doctor that day. Record the visit from the appointment.";
        }

        visit.CreatedAt = DateTime.Now;
        context.Visits.Add(visit);
        return await SaveAsync("This appointment already has a visit.");
    }

    // Patient, doctor and appointment are fixed once a visit exists.
    public async Task<string?> UpdateAsync(Visit visit, int? doctorUserId)
    {
        var existing = await GetByIdAsync(visit.VisitId, doctorUserId);
        if (existing is null)
            return "Visit not found.";

        var error = ValidateDetails(visit);
        if (error is not null)
            return error;
        if (existing.Appointment is not null && visit.VisitDate.Date != existing.Appointment.StartTime.Date)
            return "The visit date must be the same day as the appointment.";

        existing.VisitDate = visit.VisitDate;
        existing.VisitType = visit.VisitType;
        existing.Outcome = visit.Outcome;
        existing.Notes = visit.Notes;
        return await SaveAsync("The visit could not be updated.");
    }

    // Deleting a visit reopens its appointment.
    public async Task<string?> DeleteAsync(int visitId, int? doctorUserId)
    {
        var visit = await GetByIdAsync(visitId, doctorUserId);
        if (visit is null)
            return "Visit not found.";

        if (visit.Appointment is { Status: AppointmentStatus.Completed } appointment)
        {
            appointment.Status = AppointmentStatus.Booked;
            appointment.UpdatedAt = DateTime.Now;
        }

        context.Visits.Remove(visit);
        return await SaveAsync("The appointment cannot be reopened because its time slot has been booked again.");
    }

    private static string? ValidateDetails(Visit visit) =>
        visit.VisitDate > DateTime.Now.AddMinutes(5)
            ? "The visit date cannot be in the future."
            : null;

    private async Task<string?> SaveAsync(string conflictMessage)
    {
        try
        {
            await context.SaveChangesAsync();
            return null;
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException
            { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            context.ChangeTracker.Clear();
            return conflictMessage;
        }
    }
}
