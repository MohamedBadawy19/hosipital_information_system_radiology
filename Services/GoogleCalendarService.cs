using System.Text.Json;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using HospitalSystem.Models;

namespace HospitalSystem.Services;

/// <summary>Creates, updates, and deletes appointment events in a doctor's configured Google calendar.</summary>
public sealed class GoogleCalendarService(
    HttpClient http,
    IConfiguration configuration,
    IDoctorService doctors,
    IGoogleCalendarAccessTokenProvider tokens,
    ILogger<GoogleCalendarService> logger) : ICalendarService
{
    private string TimeZone => configuration["GoogleCalendar:TimeZone"] ?? "UTC";

    public Task<CalendarSyncResult> CreateAsync(Appointment appointment, CancellationToken cancellationToken = default) =>
        SendAsync(HttpMethod.Post, appointment, cancellationToken);

    public Task<CalendarSyncResult> UpdateAsync(Appointment appointment, CancellationToken cancellationToken = default) =>
        SendAsync(HttpMethod.Put, appointment, cancellationToken);

    public Task<CalendarSyncResult> DeleteAsync(Appointment appointment, CancellationToken cancellationToken = default) =>
        SendAsync(HttpMethod.Delete, appointment, cancellationToken);

    private async Task<CalendarSyncResult> SendAsync(
        HttpMethod method,
        Appointment appointment,
        CancellationToken cancellationToken)
    {
        var calendarId = await doctors.GetCalendarIdAsync(appointment.DoctorId);
        if (string.IsNullOrWhiteSpace(calendarId))
            return new(false, appointment.CalendarEventId, false, "This doctor has no Google Calendar ID configured.");

        var token = await tokens.GetAccessTokenAsync(appointment.DoctorId, cancellationToken);
        if (!token.Configured)
            return new(false, appointment.CalendarEventId, false, token.Error);
        if (string.IsNullOrWhiteSpace(token.AccessToken))
            return new(false, appointment.CalendarEventId, true, token.Error ?? "Google OAuth did not provide an access token.");

        var calendar = Uri.EscapeDataString(calendarId);
        var eventId = appointment.CalendarEventId;
        var requestMethod = method == HttpMethod.Put && string.IsNullOrWhiteSpace(eventId)
            ? HttpMethod.Post
            : method;
        var url = $"https://www.googleapis.com/calendar/v3/calendars/{calendar}/events";
        if (requestMethod != HttpMethod.Post && !string.IsNullOrWhiteSpace(eventId))
            url += $"/{Uri.EscapeDataString(eventId)}";

        using var request = new HttpRequestMessage(requestMethod, url);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token.AccessToken);
        if (requestMethod != HttpMethod.Delete)
        {
            var patientName = string.IsNullOrWhiteSpace(appointment.Patient?.FullName)
                ? $"Patient #{appointment.PatientId}"
                : appointment.Patient.FullName.Trim();
            var doctorName = string.IsNullOrWhiteSpace(appointment.Doctor?.User?.FullName)
                ? $"Doctor #{appointment.DoctorId}"
                : appointment.Doctor.User.FullName.Trim();
            var doctorDisplayName = doctorName.StartsWith("Dr.", StringComparison.OrdinalIgnoreCase)
                || doctorName.StartsWith("Dr ", StringComparison.OrdinalIgnoreCase)
                || doctorName.StartsWith("Doctor ", StringComparison.OrdinalIgnoreCase)
                ? doctorName
                : $"Dr. {doctorName}";
            var specialty = appointment.Doctor?.Specialty?.Trim();
            var description = $"Appointment: #{appointment.AppointmentId}{Environment.NewLine}" +
                $"Patient: {patientName}{Environment.NewLine}" +
                $"Doctor: {doctorDisplayName}{Environment.NewLine}" +
                (string.IsNullOrWhiteSpace(specialty) ? string.Empty : $"Specialty: {specialty}{Environment.NewLine}") +
                (string.IsNullOrWhiteSpace(appointment.Reason) ? string.Empty : $"Reason: {appointment.Reason.Trim()}");

            request.Content = JsonContent.Create(new GoogleEvent
            {
                Summary = $"Radiology appointment: {patientName} — {doctorDisplayName}",
                Description = description,
                Start = new GoogleDateTime { DateTime = appointment.StartTime.ToString("yyyy-MM-dd'T'HH:mm:ss"), TimeZone = TimeZone },
                End = new GoogleDateTime { DateTime = appointment.EndTime.ToString("yyyy-MM-dd'T'HH:mm:ss"), TimeZone = TimeZone }
            });
        }

        try
        {
            using var response = await http.SendAsync(request, cancellationToken);
            if (requestMethod == HttpMethod.Delete && response.StatusCode == System.Net.HttpStatusCode.NotFound)
                return new(true, null, true);
            if (requestMethod == HttpMethod.Put && response.StatusCode == System.Net.HttpStatusCode.NotFound)
                return await SendAsync(HttpMethod.Post, appointment, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning(
                    "Google Calendar {Operation} failed for appointment {AppointmentId} with HTTP {StatusCode}.",
                    method.Method,
                    appointment.AppointmentId,
                    (int)response.StatusCode);
                return new(false, eventId, true, $"Google Calendar returned {(int)response.StatusCode}.");
            }
            if (requestMethod == HttpMethod.Delete)
                return new(true, null, true);
            var saved = await response.Content.ReadFromJsonAsync<GoogleEvent>(cancellationToken: cancellationToken);
            if (string.IsNullOrWhiteSpace(saved?.Id) && string.IsNullOrWhiteSpace(eventId))
                return new(false, null, true, "Google Calendar did not return an event ID.");
            return new(true, saved?.Id ?? eventId, true);
        }
        catch (HttpRequestException ex)
        {
            logger.LogWarning(ex, "Google Calendar request failed for appointment {AppointmentId}.", appointment.AppointmentId);
            return new(false, eventId, true, ex.Message);
        }
        catch (TaskCanceledException ex) when (!cancellationToken.IsCancellationRequested)
        {
            return new(false, eventId, true, "Google Calendar request timed out: " + ex.Message);
        }
        catch (JsonException ex)
        {
            return new(false, eventId, true, "Google Calendar returned an unreadable event: " + ex.Message);
        }
    }

    private sealed class GoogleEvent
    {
        [JsonPropertyName("id")] public string? Id { get; set; }
        [JsonPropertyName("summary")] public string? Summary { get; set; }
        [JsonPropertyName("description")] public string? Description { get; set; }
        [JsonPropertyName("start")] public GoogleDateTime? Start { get; set; }
        [JsonPropertyName("end")] public GoogleDateTime? End { get; set; }
    }
    private sealed class GoogleDateTime
    {
        [JsonPropertyName("dateTime")] public string? DateTime { get; set; }
        [JsonPropertyName("timeZone")] public string? TimeZone { get; set; }
    }
}
