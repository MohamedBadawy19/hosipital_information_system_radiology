
using HospitalSystem.Data;
using HospitalSystem.Models;
using Microsoft.EntityFrameworkCore;

namespace HospitalSystem.Services;

public class VisitService : IVisitService
{
    private readonly AppDbContext _context;

    public VisitService(AppDbContext context)
    {
        _context = context;
    }

    // --------------------------------------------------
    // Helper: Get the DoctorId associated with a UserId
    // --------------------------------------------------

    private async Task<int?> GetDoctorIdForUserAsync(int userId)
    {
        return await _context.Doctors
            .Where(d => d.UserId == userId)
            .Select(d => (int?)d.DoctorId)
            .SingleOrDefaultAsync();
    }


    // --------------------------------------------------
    // 1. Get all visits for a patient
    // --------------------------------------------------

    public async Task<IReadOnlyList<Visit>> GetPatientHistoryAsync(
        int patientId)
    {
        return await _context.Visits
            .AsNoTracking()
            .Include(v => v.Doctor)
                .ThenInclude(d => d.User)
            .Include(v => v.Appointment)
            .Where(v => v.PatientId == patientId)
            .OrderByDescending(v => v.VisitDate)
            .ToListAsync();
    }


    // --------------------------------------------------
    // 2. Get a visit by ID
    // --------------------------------------------------

    public async Task<Visit?> GetByIdAsync(int visitId)
    {
        return await _context.Visits
            .Include(v => v.Patient)
            .Include(v => v.Doctor)
                .ThenInclude(d => d.User)
            .Include(v => v.Appointment)
            .FirstOrDefaultAsync(v => v.VisitId == visitId);
    }


    // --------------------------------------------------
    // 3. Create a visit
    // --------------------------------------------------

    public async Task<bool> CreateAsync(Visit visit)
    {
        // Verify that the patient exists.
        bool patientExists = await _context.Patients
            .AnyAsync(p => p.PatientId == visit.PatientId);

        if (!patientExists)
            return false;

        // Verify that the doctor exists.
        bool doctorExists = await _context.Doctors
            .AnyAsync(d => d.DoctorId == visit.DoctorId);

        if (!doctorExists)
            return false;

        // If an appointment was selected, validate it.
        if (visit.AppointmentId.HasValue)
        {
            var appointment = await _context.Appointments
                .FirstOrDefaultAsync(a =>
                    a.AppointmentId == visit.AppointmentId.Value);

            if (appointment == null)
                return false;

            // Appointment must belong to this patient.
            if (appointment.PatientId != visit.PatientId)
                return false;

            // Appointment must belong to this doctor.
            if (appointment.DoctorId != visit.DoctorId)
                return false;

            // Only booked appointments can become visits.
            if (appointment.Status != AppointmentStatus.Booked)
                return false;

            // An appointment can only be associated with one visit.
            bool appointmentAlreadyUsed = await _context.Visits
                .AnyAsync(v =>
                    v.AppointmentId == visit.AppointmentId);

            if (appointmentAlreadyUsed)
                return false;

            // The appointment is now completed.
            appointment.Status = AppointmentStatus.Completed;
        }

        // A null AppointmentId is allowed for walk-in visits.
        visit.VisitDate = DateTime.SpecifyKind(visit.VisitDate, DateTimeKind.Utc);   // add this
        _context.Visits.Add(visit);

        await _context.SaveChangesAsync();

        return true;
    }


    // --------------------------------------------------
    // 4. Update a visit
    // --------------------------------------------------

    public async Task<bool> UpdateAsync(Visit visit)
    {
        var existingVisit = await _context.Visits
            .FirstOrDefaultAsync(v => v.VisitId == visit.VisitId);

        if (existingVisit == null)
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
            var appointment = await _context.Appointments
                .FirstOrDefaultAsync(a =>
                    a.AppointmentId == visit.AppointmentId.Value);

            if (appointment == null)
                return false;

            if (appointment.PatientId != visit.PatientId)
                return false;

            if (appointment.DoctorId != visit.DoctorId)
                return false;

            bool isNewAppointment =
                existingVisit.AppointmentId != visit.AppointmentId;

            if (isNewAppointment)
            {
                if (appointment.Status != AppointmentStatus.Booked)
                    return false;

                bool appointmentAlreadyUsed = await _context.Visits
                    .AnyAsync(v =>
                        v.AppointmentId == visit.AppointmentId &&
                        v.VisitId != visit.VisitId);

                if (appointmentAlreadyUsed)
                    return false;

                appointment.Status = AppointmentStatus.Completed;
            }
        }

        // Update the existing visit.
        existingVisit.PatientId = visit.PatientId;
        existingVisit.DoctorId = visit.DoctorId;
        existingVisit.AppointmentId = visit.AppointmentId;
        existingVisit.VisitDate = visit.VisitDate;
        existingVisit.VisitDate = DateTime.SpecifyKind(visit.VisitDate, DateTimeKind.Utc);
        existingVisit.Outcome = visit.Outcome;
        existingVisit.Notes = visit.Notes;

        await _context.SaveChangesAsync();

        return true;
    }


    // --------------------------------------------------
    // 5. Delete a visit
    // --------------------------------------------------

    public async Task<bool> DeleteAsync(int visitId)
    {
        var visit = await _context.Visits
            .FirstOrDefaultAsync(v => v.VisitId == visitId);

        if (visit == null)
            return false;

        _context.Visits.Remove(visit);

        await _context.SaveChangesAsync();

        return true;
    }


    // --------------------------------------------------
    // 6. Get patients for dropdown
    // --------------------------------------------------

    public async Task<IReadOnlyList<Patient>> GetPatientsForSelectionAsync()
    {
        return await _context.Patients
            .AsNoTracking()
            .OrderBy(p => p.FullName)
            .ToListAsync();
    }


    // --------------------------------------------------
    // 7. Get doctors for dropdown
    // --------------------------------------------------

    public async Task<IReadOnlyList<Doctor>> GetDoctorsForSelectionAsync()
    {
        return await _context.Doctors
            .AsNoTracking()
            .Include(d => d.User)
            .OrderBy(d => d.User.FullName)
            .ToListAsync();
    }


    // --------------------------------------------------
    // 8. Get booked appointments for Create dropdown
    // --------------------------------------------------

    public async Task<IReadOnlyList<Appointment>>
        GetAppointmentsForSelectionAsync()
    {
        return await _context.Appointments
            .AsNoTracking()
            .Where(a => a.Status == AppointmentStatus.Booked)
            .OrderBy(a => a.StartTime)
            .ToListAsync();
    }


    // --------------------------------------------------
    // 9. Get appointments for Edit dropdown
    // --------------------------------------------------

    public async Task<IReadOnlyList<Appointment>>
        GetAppointmentsForEditAsync(int visitId)
    {
        var existingAppointmentId = await _context.Visits
            .Where(v => v.VisitId == visitId)
            .Select(v => v.AppointmentId)
            .FirstOrDefaultAsync();

        return await _context.Appointments
            .AsNoTracking()
            .Where(a =>
                a.Status == AppointmentStatus.Booked ||
                (existingAppointmentId.HasValue &&
                 a.AppointmentId == existingAppointmentId.Value))
            .OrderBy(a => a.StartTime)
            .ToListAsync();
    }


    // ==================================================
    // DOCTOR-SPECIFIC AUTHORIZATION
    // ==================================================


    // --------------------------------------------------
    // 10. Check whether a doctor can access a patient
    // --------------------------------------------------

    public async Task<bool> CanDoctorAccessPatientAsync(
        int patientId, int userId)
    {
        var doctorId = await GetDoctorIdForUserAsync(userId);

        if (!doctorId.HasValue)
            return false;

        // A doctor can access a patient if:
        // 1. They have previously treated that patient, OR
        // 2. The patient has a non-cancelled appointment with them.

        bool hasPreviousVisit = await _context.Visits
            .AnyAsync(v =>
                v.PatientId == patientId &&
                v.DoctorId == doctorId.Value);

        if (hasPreviousVisit)
            return true;

        return await _context.Appointments
            .AnyAsync(a =>
                a.PatientId == patientId &&
                a.DoctorId == doctorId.Value &&
                a.Status != AppointmentStatus.Cancelled);
    }


    // --------------------------------------------------
    // 11. Get patient visit history for a doctor
    // --------------------------------------------------

    public async Task<IReadOnlyList<Visit>>
        GetPatientHistoryForDoctorAsync(int patientId, int userId)
    {
        bool canAccess = await CanDoctorAccessPatientAsync(
            patientId, userId);

        if (!canAccess)
            return Array.Empty<Visit>();

        // Once authorized to access the patient's record,
        // return the patient's visit history.
        return await GetPatientHistoryAsync(patientId);
    }


    // --------------------------------------------------
    // 12. Get a specific visit for a doctor
    // --------------------------------------------------

    public async Task<Visit?> GetByIdForDoctorAsync(
        int visitId, int userId)
    {
        var doctorId = await GetDoctorIdForUserAsync(userId);

        if (!doctorId.HasValue)
            return null;

        // A doctor can only open their own visits.
        return await _context.Visits
            .Include(v => v.Patient)
            .Include(v => v.Doctor)
                .ThenInclude(d => d.User)
            .Include(v => v.Appointment)
            .FirstOrDefaultAsync(v =>
                v.VisitId == visitId &&
                v.DoctorId == doctorId.Value);
    }


    // --------------------------------------------------
    // 13. Create a visit as a doctor
    // --------------------------------------------------

    public async Task<bool> CreateForDoctorAsync(
        Visit visit, int userId)
    {
        var doctorId = await GetDoctorIdForUserAsync(userId);

        if (!doctorId.HasValue)
            return false;

        bool canAccessPatient = await CanDoctorAccessPatientAsync(
            visit.PatientId, userId);

        if (!canAccessPatient)
            return false;

        // Never trust DoctorId submitted by the browser.
        visit.DoctorId = doctorId.Value;

        // Reuse the general validation logic.
        return await CreateAsync(visit);
    }


    // --------------------------------------------------
    // 14. Update a visit as a doctor
    // --------------------------------------------------

    public async Task<bool> UpdateForDoctorAsync(
        Visit visit, int userId)
    {
        var doctorId = await GetDoctorIdForUserAsync(userId);

        if (!doctorId.HasValue)
            return false;

        var existingVisit = await _context.Visits
            .FirstOrDefaultAsync(v => v.VisitId == visit.VisitId);

        if (existingVisit == null)
            return false;

        // The visit must belong to the logged-in doctor.
        if (existingVisit.DoctorId != doctorId.Value)
            return false;

        // A doctor cannot change the patient or doctor
        // associated with an existing visit.
        visit.PatientId = existingVisit.PatientId;
        visit.DoctorId = existingVisit.DoctorId;

        // Reuse the general update validation.
        return await UpdateAsync(visit);
    }


    // --------------------------------------------------
    // 15. Delete a visit as a doctor
    // --------------------------------------------------

    public async Task<bool> DeleteForDoctorAsync(
        int visitId, int userId)
    {
        var doctorId = await GetDoctorIdForUserAsync(userId);

        if (!doctorId.HasValue)
            return false;

        var visit = await _context.Visits
            .FirstOrDefaultAsync(v =>
                v.VisitId == visitId &&
                v.DoctorId == doctorId.Value);

        if (visit == null)
            return false;

        _context.Visits.Remove(visit);

        await _context.SaveChangesAsync();

        return true;
    }

        public async Task<IReadOnlyList<Patient>>
    GetPatientsForDoctorSelectionAsync(int userId)
{
    var doctorId = await GetDoctorIdForUserAsync(userId);

    if (!doctorId.HasValue)
        return Array.Empty<Patient>();

    return await _context.Patients
        .AsNoTracking()
        .Where(p =>
            _context.Visits.Any(v =>
                v.PatientId == p.PatientId &&
                v.DoctorId == doctorId.Value)
            ||
            _context.Appointments.Any(a =>
                a.PatientId == p.PatientId &&
                a.DoctorId == doctorId.Value &&
                a.Status != AppointmentStatus.Cancelled))
        .OrderBy(p => p.FullName)
        .ToListAsync();
}
}
