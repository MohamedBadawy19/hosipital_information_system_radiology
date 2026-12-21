
using HospitalSystem.Data;
using HospitalSystem.Models;
using Microsoft.EntityFrameworkCore;

namespace HospitalSystem.Services;

public class DoctorService : IDoctorService
{
    private readonly AppDbContext _context;

    public DoctorService(AppDbContext context)
    {
        _context = context;
    }

    // Retrieve all doctors with their associated User information
    public async Task<IReadOnlyList<Doctor>> GetAllAsync()
    {
        return await _context.Doctors
            .AsNoTracking()
            .Include(d => d.User)
            .OrderBy(d => d.User.FullName)
            .ToListAsync();
    }

    // Retrieve a doctor by DoctorId
    public async Task<Doctor?> GetByIdAsync(int doctorId)
    {
        return await _context.Doctors
            .AsNoTracking()
            .Include(d => d.User)
            .FirstOrDefaultAsync(d => d.DoctorId == doctorId);
    }

    // Retrieve a doctor by UserId
    public async Task<Doctor?> GetByUserIdAsync(int userId)
    {
        return await _context.Doctors
            .AsNoTracking()
            .Include(d => d.User)
            .FirstOrDefaultAsync(d => d.UserId == userId);
    }

    // Update the doctor's profile
    public async Task<bool> UpdateProfileAsync(
        int doctorId,
        string specialty,
        string? bio)
    {
        if (string.IsNullOrWhiteSpace(specialty))
            throw new ArgumentException(
                "Doctor specialty is required.",
                nameof(specialty));

        var doctor = await _context.Doctors
            .FirstOrDefaultAsync(d => d.DoctorId == doctorId);

        if (doctor == null)
            return false;

        doctor.Specialty = specialty.Trim();

        doctor.Bio = string.IsNullOrWhiteSpace(bio)
            ? null
            : bio.Trim();

        await _context.SaveChangesAsync();

        return true;
    }

    // Retrieve the doctor's calendar ID for Member 3
    public async Task<string?> GetCalendarIdAsync(int doctorId)
    {
        return await _context.Doctors
            .AsNoTracking()
            .Where(d => d.DoctorId == doctorId)
            .Select(d => d.CalendarId)
            .FirstOrDefaultAsync();
    }

    public async Task<bool> UpdateCalendarIdAsync(int doctorId, string? calendarId)
    {
        var doctor = await _context.Doctors.FirstOrDefaultAsync(item => item.DoctorId == doctorId);
        if (doctor is null)
            return false;

        doctor.CalendarId = string.IsNullOrWhiteSpace(calendarId)
            ? null
            : calendarId.Trim();

        await _context.SaveChangesAsync();
        return true;
    }
}
