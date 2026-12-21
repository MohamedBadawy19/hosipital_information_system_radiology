using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using System.Text.Json;
using HospitalSystem.Models;

namespace HospitalSystem.Services;

/// <summary>Uses a configured Google OAuth access token. Token renewal belongs to the deployment identity provider.</summary>
public sealed class GoogleCalendarService(HttpClient http, IConfiguration configuration, IDoctorService doctors) : ICalendarService
{
    private string? AccessToken => configuration["GoogleCalendar:AccessToken"];
    private string TimeZone => configuration["GoogleCalendar:TimeZone"] ?? "UTC";

    public Task<CalendarSyncResult> CreateAsync(Appointment appointment, CancellationToken token = default) => SendAsync(HttpMethod.Post, appointment, token);
    public Task<CalendarSyncResult> UpdateAsync(Appointment appointment, CancellationToken token = default) => SendAsync(HttpMethod.Put, appointment, token);
    public Task<CalendarSyncResult> DeleteAsync(Appointment appointment, CancellationToken token = default) => SendAsync(HttpMethod.Delete, appointment, token);

    private async Task<CalendarSyncResult> SendAsync(HttpMethod method, Appointment appointment, CancellationToken cancellationToken)
    {
        var calendarId = await doctors.GetCalendarIdAsync(appointment.DoctorId);
        if (string.IsNullOrWhiteSpace(calendarId) || string.IsNullOrWhiteSpace(AccessToken))
            return new(false, appointment.CalendarEventId, false);

        var calendar = Uri.EscapeDataString(calendarId);
        var eventId = appointment.CalendarEventId;
        var url = $"https://www.googleapis.com/calendar/v3/calendars/{calendar}/events" + (string.IsNullOrWhiteSpace(eventId) ? "" : $"/{Uri.EscapeDataString(eventId)}");
        using var request = new HttpRequestMessage(method, url);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", AccessToken);
        if (method != HttpMethod.Delete)
            request.Content = JsonContent.Create(new GoogleEvent
            {
                Summary = $"Radiology appointment - Patient #{appointment.PatientId}",
                Description = appointment.Reason,
                Start = new GoogleDateTime { DateTime = appointment.StartTime.ToString("yyyy-MM-dd'T'HH:mm:ss"), TimeZone = TimeZone },
                End = new GoogleDateTime { DateTime = appointment.EndTime.ToString("yyyy-MM-dd'T'HH:mm:ss"), TimeZone = TimeZone }
            });

        try
        {
            using var response = await http.SendAsync(request, cancellationToken);
            if (method == HttpMethod.Delete && response.StatusCode == System.Net.HttpStatusCode.NotFound)
                return new(true, null, true);
            if (!response.IsSuccessStatusCode)
                return new(false, eventId, true, $"Google Calendar returned {(int)response.StatusCode}.");
            if (method == HttpMethod.Delete)
                return new(true, null, true);
            var saved = await response.Content.ReadFromJsonAsync<GoogleEvent>(cancellationToken: cancellationToken);
            if (string.IsNullOrWhiteSpace(saved?.Id) && string.IsNullOrWhiteSpace(eventId))
                return new(false, null, true, "Google Calendar did not return an event ID.");
            return new(true, saved?.Id ?? eventId, true);
        }
        catch (HttpRequestException ex)
        {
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
