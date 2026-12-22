
using HospitalSystem.Models;
using HospitalSystem.ViewModels;

namespace HospitalSystem.Services;

public interface IDoctorService
{
    Task<DoctorListViewModel> GetAllAsync(
        string? search = null,
        int page = 1,
        int pageSize = 10);

    Task<Doctor?> GetByIdAsync(int doctorId);

    Task<Doctor?> GetByUserIdAsync(int userId);

    Task<bool> UpdateProfileAsync(
        int doctorId,
        string specialty,
        string? bio
    );

    Task<string?> GetCalendarIdAsync(int doctorId);
}
