using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace HospitalSystem.Services;

public interface IGoogleCalendarAccessTokenProvider
{
    Task<GoogleCalendarTokenResult> GetAccessTokenAsync(CancellationToken cancellationToken = default);
}

public sealed record GoogleCalendarTokenResult(bool Configured, string? AccessToken, string? Error = null);

/// <summary>
/// Exchanges the configured long-lived refresh token for short-lived access tokens and
/// keeps the current access token in memory until shortly before it expires.
/// </summary>
public sealed class GoogleCalendarAccessTokenProvider(
    IHttpClientFactory clients,
    IConfiguration configuration,
    ILogger<GoogleCalendarAccessTokenProvider> logger) : IGoogleCalendarAccessTokenProvider
{
    private readonly SemaphoreSlim _refreshLock = new(1, 1);
    private string? _accessToken;
    private DateTimeOffset _expiresAt;

    public async Task<GoogleCalendarTokenResult> GetAccessTokenAsync(
        CancellationToken cancellationToken = default)
    {
        var clientId = configuration["GoogleCalendar:ClientId"];
        var clientSecret = configuration["GoogleCalendar:ClientSecret"];
        var refreshToken = configuration["GoogleCalendar:RefreshToken"];
        if (string.IsNullOrWhiteSpace(clientId)
            || string.IsNullOrWhiteSpace(clientSecret)
            || string.IsNullOrWhiteSpace(refreshToken))
        {
            return new(false, null, "Google OAuth client credentials and refresh token are not configured.");
        }

        if (HasUsableToken())
            return new(true, _accessToken);

        await _refreshLock.WaitAsync(cancellationToken);
        try
        {
            if (HasUsableToken())
                return new(true, _accessToken);

            using var response = await clients.CreateClient("GoogleOAuth").PostAsync(
                "https://oauth2.googleapis.com/token",
                new FormUrlEncodedContent(new Dictionary<string, string>
                {
                    ["client_id"] = clientId,
                    ["client_secret"] = clientSecret,
                    ["refresh_token"] = refreshToken,
                    ["grant_type"] = "refresh_token"
                }),
                cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning("Google OAuth token refresh failed with HTTP {StatusCode}.", (int)response.StatusCode);
                return new(true, null, $"Google OAuth token refresh returned HTTP {(int)response.StatusCode}.");
            }

            var token = await response.Content.ReadFromJsonAsync<TokenResponse>(cancellationToken: cancellationToken);
            if (string.IsNullOrWhiteSpace(token?.AccessToken) || token.ExpiresIn <= 0)
                return new(true, null, "Google OAuth returned an invalid access-token response.");

            _accessToken = token.AccessToken;
            _expiresAt = DateTimeOffset.UtcNow.AddSeconds(Math.Max(30, token.ExpiresIn - 60));
            return new(true, _accessToken);
        }
        catch (HttpRequestException exception)
        {
            logger.LogWarning(exception, "Could not reach Google's OAuth token endpoint.");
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
        finally
        {
            _refreshLock.Release();
        }
    }

    private bool HasUsableToken() =>
        !string.IsNullOrWhiteSpace(_accessToken) && DateTimeOffset.UtcNow < _expiresAt;

    private sealed class TokenResponse
    {
        [JsonPropertyName("access_token")]
        public string? AccessToken { get; init; }

        [JsonPropertyName("expires_in")]
        public int ExpiresIn { get; init; }
    }
}
