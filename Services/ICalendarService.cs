using HospitalSystem.Models;

namespace HospitalSystem.Services;

public interface ICalendarService
{
    Task<CalendarSyncResult> CreateAsync(Appointment appointment, CancellationToken cancellationToken = default);
    Task<CalendarSyncResult> UpdateAsync(Appointment appointment, CancellationToken cancellationToken = default);
    Task<CalendarSyncResult> DeleteAsync(Appointment appointment, CancellationToken cancellationToken = default);
}

public sealed record CalendarSyncResult(bool Succeeded, string? EventId, bool Configured, string? Error = null);
