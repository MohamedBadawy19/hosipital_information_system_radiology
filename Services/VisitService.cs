
using HospitalSystem.Data;
using HospitalSystem.Models;
using HospitalSystem.Models.ViewModels;
using Microsoft.EntityFrameworkCore;
using HospitalSystem.Security;

namespace HospitalSystem.Services;

public class VisitService : IVisitService
{
    private readonly AppDbContext _context;
    private readonly IAppointmentService _appointments;
    private readonly IAuditService _audit;

    public VisitService(AppDbContext context, IAppointmentService appointments, IAuditService audit)
    {
        _context = context;
        _appointments = appointments;
        _audit = audit;
    }

    // Retrieve all visits belonging to a patient.
    public async Task<IReadOnlyList<Visit>> GetPatientHistoryAsync(int patientId, CurrentUser who)
    {
        IQueryable<Visit> query = _context.Visits
            .AsNoTracking()
            .Where(v => v.PatientId == patientId)
            .Include(v => v.Doctor)
                .ThenInclude(d => d!.User)
            .Include(v => v.Appointment)
            .OrderByDescending(v => v.VisitDate);
        if (who.Role == UserRole.Patient && !await _context.Patients.AnyAsync(x => x.PatientId == patientId && x.UserId == who.UserId)) return [];
        if (who.Role == UserRole.Doctor) query = query.Where(x => x.Doctor!.UserId == who.UserId);
        else if (who.Role is not (UserRole.Patient or UserRole.Staff or UserRole.Admin)) return [];
        return await query.ToListAsync();
    }

    // Retrieve one visit by its ID.
    public async Task<Visit?> GetByIdAsync(int visitId, CurrentUser who)
    {
        var visit = await _context.Visits
            .AsNoTracking()
            .Include(v => v.Patient)
            .Include(v => v.Doctor)
                .ThenInclude(d => d!.User)
            .Include(v => v.Appointment)
            .FirstOrDefaultAsync(v => v.VisitId == visitId);
        if (visit is null) return null;
        return who.Role switch
        {
            UserRole.Admin or UserRole.Staff => visit,
            UserRole.Doctor when visit.Doctor?.UserId == who.UserId => visit,
            UserRole.Patient when visit.Patient?.UserId == who.UserId => visit,
            _ => null
        };
    }

    // Create a new visit.
    public async Task<bool> CreateAsync(Visit visit, CurrentUser who)
    {
        if (who.Role != UserRole.Doctor) return false;
        var doctor = await _context.Doctors.SingleOrDefaultAsync(x => x.UserId == who.UserId);
        if (doctor is null) return false;
        visit.DoctorId = doctor.DoctorId;
        // Make sure the patient exists.
        bool patientExists = await _context.Patients
            .AnyAsync(p => p.PatientId == visit.PatientId);

        if (!patientExists)
            return false;

        // Make sure the doctor exists.
        bool doctorExists = await _context.Doctors
            .AnyAsync(d => d.DoctorId == visit.DoctorId);

        if (!doctorExists)
            return false;

        // If an appointment was specified, make sure it exists
        // and has not already been linked to another visit.
        if (visit.AppointmentId.HasValue)
        {
            var appointment = await _context.Appointments.SingleOrDefaultAsync(a => a.AppointmentId == visit.AppointmentId.Value);

            if (appointment is null || appointment.Status != AppointmentStatus.Booked || appointment.PatientId != visit.PatientId || appointment.DoctorId != doctor.DoctorId)
                return false;

            bool appointmentAlreadyUsed = await _context.Visits
                .AnyAsync(v => v.AppointmentId == visit.AppointmentId);

            if (appointmentAlreadyUsed) // This checks that an appointment has not already been associated with another visit.
                                        // Because the relationship between Visit and Appointment is one-to-one.
                return false; 
        }

        _context.Visits.Add(visit);

        await _context.SaveChangesAsync();

        if (visit.AppointmentId.HasValue)
        {
            var completed = await _appointments.MarkCompletedAsync(visit.AppointmentId.Value, who);
            if (!completed.Succeeded) return false;
        }
        await _audit.RecordAsync(who.UserId, "created", "visit", visit.VisitId);

        return true;
    }

    // Update an existing visit.
    public async Task<bool> UpdateAsync(Visit visit, CurrentUser who)
    {
        if (who.Role != UserRole.Doctor) return false;
        var existingVisit = await _context.Visits
            .FirstOrDefaultAsync(v => v.VisitId == visit.VisitId);

        if (existingVisit == null || !await _context.Doctors.AnyAsync(x => x.DoctorId == existingVisit.DoctorId && x.UserId == who.UserId))
            return false;
        if (existingVisit.PatientId != visit.PatientId || existingVisit.DoctorId != visit.DoctorId || existingVisit.AppointmentId != visit.AppointmentId)
            return false;

        bool patientExists = await _context.Patients
            .AnyAsync(p => p.PatientId == visit.PatientId);

        if (!patientExists)
            return false;

        bool doctorExists = await _context.Doctors
            .AnyAsync(d => d.DoctorId == visit.DoctorId);

        if (!doctorExists)
            return false;

        if (visit.AppointmentId.HasValue)
        {
            bool appointmentExists = await _context.Appointments
                .AnyAsync(a => a.AppointmentId == visit.AppointmentId.Value);

            if (!appointmentExists)
                return false;

            bool appointmentAlreadyUsed = await _context.Visits
                .AnyAsync(v =>
                    v.AppointmentId == visit.AppointmentId &&
                    v.VisitId != visit.VisitId);

            if (appointmentAlreadyUsed)
                return false;
        }

        // Update the actual properties instead of attaching
        // the incoming object and replacing the tracked entity.
        existingVisit.PatientId = visit.PatientId;
        existingVisit.DoctorId = visit.DoctorId;
        existingVisit.AppointmentId = visit.AppointmentId;
        existingVisit.VisitDate = visit.VisitDate;
        existingVisit.VisitType = visit.VisitType;
        existingVisit.Outcome = visit.Outcome;
        existingVisit.Notes = visit.Notes;

        await _context.SaveChangesAsync();
        await _audit.RecordAsync(who.UserId, "updated", "visit", visit.VisitId);

        return true;
    }

    // Delete a visit.
    public async Task<bool> DeleteAsync(int visitId, CurrentUser who)
    {
        if (who.Role != UserRole.Doctor) return false;
        var visit = await _context.Visits
            .FirstOrDefaultAsync(v => v.VisitId == visitId);

        if (visit == null || !await _context.Doctors.AnyAsync(x => x.DoctorId == visit.DoctorId && x.UserId == who.UserId))
            return false;

        _context.Visits.Remove(visit);

        await _context.SaveChangesAsync();
        await _audit.RecordAsync(who.UserId, "deleted", "visit", visit.VisitId);

        return true;
    }


    public async Task<IReadOnlyList<Patient>> GetPatientsForSelectionAsync()
{
    return await _context.Patients
        .AsNoTracking()
        .OrderBy(p => p.FullName)
        .ToListAsync();
}

public async Task<IReadOnlyList<Doctor>> GetDoctorsForSelectionAsync()
{
    return await _context.Doctors
        .AsNoTracking()
        .Include(d => d.User)
        .OrderBy(d => d.User!.FullName)
        .ToListAsync();
}

public async Task<IReadOnlyList<Appointment>> GetAppointmentsForSelectionAsync()
{
    return await _context.Appointments
        .AsNoTracking()
        .OrderBy(a => a.AppointmentId)
        .ToListAsync();
}
}
