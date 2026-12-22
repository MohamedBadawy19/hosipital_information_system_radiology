using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace HospitalSystem.Services;

public interface IGoogleCalendarAccessTokenProvider
{
    Task<GoogleCalendarTokenResult> GetAccessTokenAsync(int doctorId, CancellationToken cancellationToken = default);
}

public sealed record GoogleCalendarTokenResult(bool Configured, string? AccessToken, string? Error = null);

/// <summary>
/// Exchanges the configured long-lived refresh token for short-lived access tokens and
/// keeps the current access token in memory until shortly before it expires.
/// </summary>
public sealed class GoogleCalendarAccessTokenProvider(
    IHttpClientFactory clients,
    IConfiguration configuration,
    IGoogleCalendarCredentialStore credentials,
    ILogger<GoogleCalendarAccessTokenProvider> logger) : IGoogleCalendarAccessTokenProvider
{
    public async Task<GoogleCalendarTokenResult> GetAccessTokenAsync(
        int doctorId,
        CancellationToken cancellationToken = default)
    {
        var clientId = configuration["GoogleCalendar:ClientId"];
        var clientSecret = configuration["GoogleCalendar:ClientSecret"];
        if (string.IsNullOrWhiteSpace(clientId) || string.IsNullOrWhiteSpace(clientSecret))
        {
            return new(false, null, "Google OAuth client credentials are not configured.");
        }

        var doctorCredentials = await credentials.GetAsync(doctorId, cancellationToken);
        if (doctorCredentials is null)
            return new(false, null, "This doctor has not connected a Google Calendar.");

        try
        {
            using var response = await clients.CreateClient("GoogleOAuth").PostAsync(
                "https://oauth2.googleapis.com/token",
                new FormUrlEncodedContent(new Dictionary<string, string>
                {
                    ["client_id"] = clientId,
                    ["client_secret"] = clientSecret,
                    ["refresh_token"] = doctorCredentials.RefreshToken,
                    ["grant_type"] = "refresh_token"
                }),
                cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning("Google OAuth token refresh failed for doctor {DoctorId} with HTTP {StatusCode}.", doctorId, (int)response.StatusCode);
                return new(true, null, $"Google OAuth token refresh returned HTTP {(int)response.StatusCode}.");
            }

            var token = await response.Content.ReadFromJsonAsync<TokenResponse>(cancellationToken: cancellationToken);
            if (string.IsNullOrWhiteSpace(token?.AccessToken) || token.ExpiresIn <= 0)
                return new(true, null, "Google OAuth returned an invalid access-token response.");

            return new(true, token.AccessToken);
        }
        catch (HttpRequestException exception)
        {
            logger.LogWarning(exception, "Could not reach Google's OAuth token endpoint for doctor {DoctorId}.", doctorId);
            return new(true, null, "Could not reach Google's OAuth token endpoint.");
        }
        catch (JsonException exception)
        {
            logger.LogWarning(exception, "Google OAuth returned an unreadable token response.");
            return new(true, null, "Google OAuth returned an unreadable token response.");
        }
        catch (TaskCanceledException exception) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning(exception, "Google OAuth token refresh timed out.");
            return new(true, null, "Google OAuth token refresh timed out.");
        }
    }

    private sealed class TokenResponse
    {
        [JsonPropertyName("access_token")]
        public string? AccessToken { get; init; }

        [JsonPropertyName("expires_in")]
        public int ExpiresIn { get; init; }
    }
}
