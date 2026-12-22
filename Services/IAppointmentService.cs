using HospitalSystem.Models;
using HospitalSystem.Models.ViewModels;

namespace HospitalSystem.Services;

public interface IAppointmentService
{
    Task<IReadOnlyList<Appointment>> GetListAsync(AppointmentActor who, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Patient>> GetPatientsForSelectionAsync(AppointmentActor who, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Doctor>> GetDoctorsForSelectionAsync(AppointmentActor who, CancellationToken cancellationToken = default);
    Task<Appointment?> FindAsync(int id, AppointmentActor who, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AppointmentSlotOptionViewModel>> GetSlotsForDayAsync(
        int doctorId,
        DateOnly date,
        CancellationToken cancellationToken = default,
        int? patientId = null,
        int? excludedAppointmentId = null);
    Task<AppointmentResult> BookAsync(int patientId, int doctorId, DateTime start, string reason, AppointmentActor who, CancellationToken cancellationToken = default);
    Task<AppointmentResult> RescheduleAsync(int id, int patientId, int doctorId, DateTime start, string reason, AppointmentActor who, CancellationToken cancellationToken = default);
    Task<AppointmentResult> CancelAsync(int id, AppointmentActor who, CancellationToken cancellationToken = default);
    Task<AppointmentResult> CompleteAsync(int id, AppointmentActor who, CancellationToken cancellationToken = default);
    Task<AppointmentResult> RetrySyncAsync(int id, AppointmentActor who, CancellationToken cancellationToken = default);
}

public sealed record AppointmentActor(int UserId, UserRole Role, string Email);

public sealed record AppointmentResult(Appointment? Appointment, string? Error)
{
    public bool Succeeded => Appointment is not null && Error is null;

    public static AppointmentResult Success(Appointment appointment) => new(appointment, null);
    public static AppointmentResult Failure(string error) => new(null, error);
}
