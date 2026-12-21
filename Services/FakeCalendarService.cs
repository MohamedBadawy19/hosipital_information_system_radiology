using HospitalSystem.Models;

namespace HospitalSystem.Services;

/// <summary>Offline calendar provider used by default. It records the sync path without contacting Google.</summary>
public sealed class FakeCalendarService(ILogger<FakeCalendarService> logger) : ICalendarService
{
    public Task<CalendarSyncResult> CreateAsync(Appointment appointment, CancellationToken cancellationToken = default)
    {
        var id = "fake-" + Guid.NewGuid().ToString("N");
        logger.LogInformation("Fake calendar create for appointment {AppointmentId}, patient #{PatientId}, doctor calendar {CalendarId}", appointment.AppointmentId, appointment.PatientId, appointment.Doctor.CalendarId);
        return Task.FromResult(new CalendarSyncResult(true, id, true));
    }

    public Task<CalendarSyncResult> UpdateAsync(Appointment appointment, CancellationToken cancellationToken = default)
    {
        logger.LogInformation("Fake calendar update for appointment {AppointmentId}, event {EventId}", appointment.AppointmentId, appointment.CalendarEventId);
        return Task.FromResult(new CalendarSyncResult(true, appointment.CalendarEventId, true));
    }

    public Task<CalendarSyncResult> DeleteAsync(Appointment appointment, CancellationToken cancellationToken = default)
    {
        logger.LogInformation("Fake calendar delete for appointment {AppointmentId}, event {EventId}", appointment.AppointmentId, appointment.CalendarEventId);
        return Task.FromResult(new CalendarSyncResult(true, null, true));
    }
}
