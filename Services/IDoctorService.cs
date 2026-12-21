
using HospitalSystem.Models;

namespace HospitalSystem.Services;

public interface IDoctorService
{
    Task<IReadOnlyList<Doctor>> GetAllAsync();

    Task<Doctor?> GetByIdAsync(int doctorId);

    Task<Doctor?> GetByUserIdAsync(int userId);

    Task<bool> UpdateProfileAsync(
        int doctorId,
        string specialty,
        string? bio
    );

    Task<bool> UpdateCalendarIdAsync(int doctorId, string? calendarId);

    Task<string?> GetCalendarIdAsync(int doctorId);
}
