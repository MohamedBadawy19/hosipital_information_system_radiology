
using HospitalSystem.Data;
using HospitalSystem.Models;
using HospitalSystem.Models.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace HospitalSystem.Services;

public class VisitService : IVisitService
{
    private readonly AppDbContext _context;

    public VisitService(AppDbContext context)
    {
        _context = context;
    }

    // Retrieve all visits belonging to a patient.
    public async Task<IReadOnlyList<Visit>> GetPatientHistoryAsync(int patientId)
    {
        return await _context.Visits
            .AsNoTracking()
            .Where(v => v.PatientId == patientId)
            .Include(v => v.Doctor)
                .ThenInclude(d => d!.User)
            .Include(v => v.Appointment)
            .OrderByDescending(v => v.VisitDate)
            .ToListAsync();
    }

    // Retrieve one visit by its ID.
    public async Task<Visit?> GetByIdAsync(int visitId)
    {
        return await _context.Visits
            .AsNoTracking()
            .Include(v => v.Patient)
            .Include(v => v.Doctor)
                .ThenInclude(d => d!.User)
            .Include(v => v.Appointment)
            .FirstOrDefaultAsync(v => v.VisitId == visitId);
    }

// Create a new visit.
public async Task<bool> CreateAsync(Visit visit)
{
    // 1. Make sure the patient exists.
    bool patientExists = await _context.Patients
        .AnyAsync(p => p.PatientId == visit.PatientId);

    if (!patientExists)
        return false;

    // 2. Make sure the doctor exists.
    bool doctorExists = await _context.Doctors
        .AnyAsync(d => d.DoctorId == visit.DoctorId);

    if (!doctorExists)
        return false;

    // 3. If an appointment was specified, validate it.
    if (visit.AppointmentId.HasValue)
    {
        // Retrieve the actual appointment from the database.
        var appointment = await _context.Appointments
            .FirstOrDefaultAsync(a =>
                a.AppointmentId == visit.AppointmentId.Value);

        // Make sure the appointment exists.
        if (appointment == null)
            return false;

        // Make sure the appointment belongs to the selected patient.
        if (appointment.PatientId != visit.PatientId)
            return false;

        // Make sure the appointment belongs to the selected doctor.
        if (appointment.DoctorId != visit.DoctorId)
            return false;

        // Only booked appointments can be used to create a new visit.
        if (appointment.Status != AppointmentStatus.Booked)
            return false;

        // Make sure this appointment has not already been linked to another visit.
        bool appointmentAlreadyUsed = await _context.Visits
            .AnyAsync(v => v.AppointmentId == visit.AppointmentId);

        if (appointmentAlreadyUsed)
            return false;

        // The appointment is now considered completed
        // because a visit has been recorded for it.
        appointment.Status = AppointmentStatus.Completed;
    }

    // 4. Add the new visit to the database.
    _context.Visits.Add(visit);

    // 5. Save the visit and appointment status change together.
    await _context.SaveChangesAsync();

    return true;
}

    // Update an existing visit.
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

        return true;
    }

    // Delete a visit.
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