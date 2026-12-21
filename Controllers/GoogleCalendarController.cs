using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Json.Serialization;
using HospitalSystem.Models;
using HospitalSystem.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Mvc;

namespace HospitalSystem.Controllers;

[Authorize(Roles = "Doctor")]
public sealed class GoogleCalendarController(
    IDoctorService doctors,
    IGoogleCalendarCredentialStore credentials,
    IHttpClientFactory clients,
    IConfiguration configuration,
    IDataProtectionProvider protection,
    ILogger<GoogleCalendarController> logger) : Controller
{
    private const string CalendarScope = "https://www.googleapis.com/auth/calendar.events";
    private const string EmailScope = "https://www.googleapis.com/auth/userinfo.email";
    private readonly ITimeLimitedDataProtector _stateProtector = protection
        .CreateProtector("HospitalSystem.GoogleCalendar.OAuthState.v1")
        .ToTimeLimitedDataProtector();

    [HttpGet]
    public async Task<IActionResult> Connect()
    {
        if (!TryGetUserId(out var userId))
            return Forbid();

        var doctor = await doctors.GetByUserIdAsync(userId);
        if (doctor is null)
        {
            TempData["Error"] = "Your account does not have a doctor profile yet.";
            return RedirectToAction("Index", "Appointments");
        }

        var clientId = configuration["GoogleCalendar:ClientId"];
        var redirectUri = configuration["GoogleCalendar:RedirectUri"];
        if (string.IsNullOrWhiteSpace(clientId) || string.IsNullOrWhiteSpace(redirectUri))
        {
            TempData["Error"] = "Google Calendar connection is not configured by the administrator.";
            return RedirectToAction("Details", "Doctor", new { id = doctor.DoctorId });
        }

        var state = _stateProtector.Protect($"{doctor.DoctorId}:{Guid.NewGuid():N}", TimeSpan.FromMinutes(10));
        var query = new Dictionary<string, string?>
        {
            ["client_id"] = clientId,
            ["redirect_uri"] = redirectUri,
            ["response_type"] = "code",
            ["scope"] = $"{CalendarScope} {EmailScope}",
            ["access_type"] = "offline",
            ["prompt"] = "consent",
            ["include_granted_scopes"] = "true",
            ["state"] = state
        };
        var url = Microsoft.AspNetCore.WebUtilities.QueryHelpers.AddQueryString(
            "https://accounts.google.com/o/oauth2/v2/auth", query);
        return Redirect(url);
    }

    [HttpGet]
    public async Task<IActionResult> Callback(string? code, string? state, string? error, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
            return Forbid();

        var doctor = await doctors.GetByUserIdAsync(userId);
        if (doctor is null)
            return Forbid();

        if (!string.IsNullOrWhiteSpace(error))
        {
            TempData["Error"] = "Google Calendar connection was cancelled or denied.";
            return RedirectToAction("Details", "Doctor", new { id = doctor.DoctorId });
        }

        if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(state)
            || !TryReadDoctorId(state, out var stateDoctorId) || stateDoctorId != doctor.DoctorId)
            return BadRequest("Google Calendar authorization state was invalid or expired.");

        var clientId = configuration["GoogleCalendar:ClientId"];
        var clientSecret = configuration["GoogleCalendar:ClientSecret"];
        var redirectUri = configuration["GoogleCalendar:RedirectUri"];
        if (string.IsNullOrWhiteSpace(clientId) || string.IsNullOrWhiteSpace(clientSecret) || string.IsNullOrWhiteSpace(redirectUri))
        {
            TempData["Error"] = "Google Calendar connection is not configured by the administrator.";
            return RedirectToAction("Details", "Doctor", new { id = doctor.DoctorId });
        }

        try
        {
            using var tokenResponse = await clients.CreateClient("GoogleOAuth").PostAsync(
                "https://oauth2.googleapis.com/token",
                new FormUrlEncodedContent(new Dictionary<string, string>
                {
                    ["code"] = code,
                    ["client_id"] = clientId,
                    ["client_secret"] = clientSecret,
                    ["redirect_uri"] = redirectUri,
                    ["grant_type"] = "authorization_code"
                }), cancellationToken);
            if (!tokenResponse.IsSuccessStatusCode)
            {
                logger.LogWarning("Google Calendar authorization-code exchange failed with HTTP {StatusCode}.", (int)tokenResponse.StatusCode);
                TempData["Error"] = "Google did not complete the calendar connection. Please try connecting again.";
                return RedirectToAction("Details", "Doctor", new { id = doctor.DoctorId });
            }

            var token = await tokenResponse.Content.ReadFromJsonAsync<GoogleTokenResponse>(cancellationToken: cancellationToken);
            if (string.IsNullOrWhiteSpace(token?.AccessToken) || string.IsNullOrWhiteSpace(token.RefreshToken))
            {
                TempData["Error"] = "Google did not return a refresh token. Disconnect this app in Google Account permissions, then connect again.";
                return RedirectToAction("Details", "Doctor", new { id = doctor.DoctorId });
            }

            using var profileRequest = new HttpRequestMessage(HttpMethod.Get, "https://www.googleapis.com/oauth2/v2/userinfo");
            profileRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token.AccessToken);
            using var profileResponse = await clients.CreateClient("GoogleOAuth").SendAsync(profileRequest, cancellationToken);
            if (!profileResponse.IsSuccessStatusCode)
            {
                TempData["Error"] = "Google authorization succeeded, but the account email could not be confirmed.";
                return RedirectToAction("Details", "Doctor", new { id = doctor.DoctorId });
            }

            var profile = await profileResponse.Content.ReadFromJsonAsync<GoogleProfile>(cancellationToken: cancellationToken);
            if (string.IsNullOrWhiteSpace(profile?.Email)
                || !await credentials.SaveAsync(doctor.DoctorId, profile.Email, token.RefreshToken, cancellationToken))
            {
                TempData["Error"] = "Google account details could not be saved for this doctor.";
                return RedirectToAction("Details", "Doctor", new { id = doctor.DoctorId });
            }

            TempData["Success"] = $"Google Calendar connected for {profile.Email}.";
            return RedirectToAction("Details", "Doctor", new { id = doctor.DoctorId });
        }
        catch (HttpRequestException exception)
        {
            logger.LogWarning(exception, "Could not complete Google Calendar connection for doctor {DoctorId}.", doctor.DoctorId);
            TempData["Error"] = "Google could not be reached. Please try again.";
            return RedirectToAction("Details", "Doctor", new { id = doctor.DoctorId });
        }
        catch (TaskCanceledException exception) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning(exception, "Google Calendar connection timed out for doctor {DoctorId}.", doctor.DoctorId);
            TempData["Error"] = "Google took too long to respond. Please try again.";
            return RedirectToAction("Details", "Doctor", new { id = doctor.DoctorId });
        }
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Disconnect(CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
            return Forbid();
        var doctor = await doctors.GetByUserIdAsync(userId);
        if (doctor is null)
            return Forbid();

        await credentials.DisconnectAsync(doctor.DoctorId, cancellationToken);
        TempData["Success"] = "Google Calendar disconnected.";
        return RedirectToAction("Details", "Doctor", new { id = doctor.DoctorId });
    }

    private bool TryGetUserId(out int userId) =>
        int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out userId);

    private bool TryReadDoctorId(string state, out int doctorId)
    {
        doctorId = 0;
        try
        {
            var value = _stateProtector.Unprotect(state);
            var separator = value.IndexOf(':');
            return separator > 0 && int.TryParse(value[..separator], out doctorId);
        }
        catch (System.Security.Cryptography.CryptographicException)
        {
            return false;
        }
    }

    private sealed class GoogleTokenResponse
    {
        [JsonPropertyName("access_token")] public string? AccessToken { get; init; }
        [JsonPropertyName("refresh_token")] public string? RefreshToken { get; init; }
    }

    private sealed class GoogleProfile
    {
        [JsonPropertyName("email")] public string? Email { get; init; }
    }

}
