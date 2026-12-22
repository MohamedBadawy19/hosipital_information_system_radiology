
using HospitalSystem.Data;
using HospitalSystem.Models;
using HospitalSystem.ViewModels;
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
    public async Task<DoctorListViewModel> GetAllAsync(
        string? search = null,
        int page = 1,
        int pageSize = 10)
    {
        var allowedPageSizes = new[] { 10, 25, 50, 100 };
        if (!allowedPageSizes.Contains(pageSize))
            pageSize = 10;

        var query = _context.Doctors
            .AsNoTracking()
            .Include(d => d.User)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLowerInvariant();
            query = query.Where(d =>
                d.User.FullName.ToLower().Contains(term)
                || d.User.Email.ToLower().Contains(term)
                || d.Specialty.ToLower().Contains(term));
        }

        var totalCount = await query.CountAsync();
        var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);
        page = Math.Max(1, Math.Min(page, Math.Max(totalPages, 1)));

        var doctors = await query
            .OrderBy(d => d.User.FullName)
            .ThenBy(d => d.DoctorId)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(doctor => new DoctorProfileViewModel
            {
                DoctorId = doctor.DoctorId,
                FullName = doctor.User.FullName,
                Email = doctor.User.Email,
                Specialty = doctor.Specialty,
                Bio = doctor.Bio
            })
            .ToListAsync();

        return new DoctorListViewModel
        {
            Doctors = doctors,
            Search = search,
            CurrentPage = page,
            PageSize = pageSize,
            TotalCount = totalCount
        };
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

}
