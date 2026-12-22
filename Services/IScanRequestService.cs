using HospitalSystem.Models;
using HospitalSystem.Models.ViewModels;

namespace HospitalSystem.Services;

public interface IScanRequestService
{
    Task<ScanRequestListViewModel> GetAllAsync(
        ScanStatus? status = null, int? patientId = null, int page = 1, int? doctorUserId = null);
    Task<ScanRequest?> GetByIdAsync(int id, int? doctorUserId = null);
    Task PopulateListsAsync(ScanRequestFormViewModel model, int? doctorUserId = null);

    // Each method returns null on success, otherwise a message for the user.
    Task<(int Id, string? Error)> CreateAsync(ScanRequestFormViewModel model, int userId);
    Task<string?> ScheduleAsync(int id, DateTime scheduledFor, int userId);
    Task<string?> MarkPerformedAsync(int id, int userId);
    Task<string?> ReportAsync(int id, string reportText, int userId);
}