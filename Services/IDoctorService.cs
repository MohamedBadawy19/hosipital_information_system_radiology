
using HospitalSystem.Models;

namespace HospitalSystem.Services;

public interface IDoctorService
{
    Task<IReadOnlyList<Doctor>> GetAllAsync(string? search = null);

    Task<Doctor?> GetByIdAsync(int doctorId);

    Task<Doctor?> GetByUserIdAsync(int userId);

    Task<bool> UpdateProfileAsync(
        int doctorId,
        string specialty,
        string? bio
    );

    Task<string?> GetCalendarIdAsync(int doctorId);
}
