using HospitalSystem.Models;
using HospitalSystem.Models.ViewModels;
using HospitalSystem.Security;

namespace HospitalSystem.Services;

public interface IAppointmentService
{
    Task<PagedResult<Appointment>> GetListAsync(CurrentUser who, int page = 1, int pageSize = 20, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Patient>> GetPatientsForSelectionAsync(CurrentUser who, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Doctor>> GetDoctorsForSelectionAsync(CurrentUser who, CancellationToken cancellationToken = default);
    Task<Appointment?> FindAsync(int id, CurrentUser who, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<TimeOnly>> GetAvailableSlotsAsync(int doctorId, DateOnly date, CancellationToken cancellationToken = default);
    Task<AppointmentResult> BookAsync(int patientId, int doctorId, DateTime start, string reason, CurrentUser who, CancellationToken cancellationToken = default);
    Task<AppointmentResult> RescheduleAsync(int id, int patientId, int doctorId, DateTime start, string reason, CurrentUser who, CancellationToken cancellationToken = default);
    Task<AppointmentResult> CancelAsync(int id, CurrentUser who, CancellationToken cancellationToken = default);
    Task<AppointmentResult> RetrySyncAsync(int id, CurrentUser who, CancellationToken cancellationToken = default);
    Task<AppointmentResult> MarkCompletedAsync(int id, CurrentUser who, CancellationToken cancellationToken = default);
}

public sealed record AppointmentResult(Appointment? Appointment, string? Error)
{
    public bool Succeeded => Appointment is not null && Error is null;
}
