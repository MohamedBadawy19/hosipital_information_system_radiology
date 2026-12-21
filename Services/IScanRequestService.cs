using HospitalSystem.Models;
using HospitalSystem.Security;

namespace HospitalSystem.Services;

public interface IScanRequestService
{
    Task<IReadOnlyList<ScanRequest>> ListAsync(CurrentUser who, CancellationToken token = default);
    Task<IReadOnlyList<Patient>> GetPatientsForSelectionAsync(CurrentUser who, CancellationToken token = default);
    Task<ScanRequest?> FindAsync(int id, CurrentUser who, CancellationToken token = default);
    Task<ScanRequest?> CreateAsync(int patientId, int? visitId, int modality, string bodyPart, string notes, CurrentUser who, CancellationToken token = default);
    Task<bool> ScheduleAsync(int id, DateTime scheduledFor, CurrentUser who, CancellationToken token = default);
    Task<bool> MarkPerformedAsync(int id, CurrentUser who, CancellationToken token = default);
    Task<bool> ReportAsync(int id, string report, CurrentUser who, CancellationToken token = default);
    Task<bool> CancelAsync(int id, CurrentUser who, CancellationToken token = default);
}
