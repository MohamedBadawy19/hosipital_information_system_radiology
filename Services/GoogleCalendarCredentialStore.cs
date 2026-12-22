using HospitalSystem.Data;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;

namespace HospitalSystem.Services;

public sealed record GoogleCalendarCredentials(string RefreshToken, string CalendarId, string AccountEmail);

public interface IGoogleCalendarCredentialStore
{
    Task<GoogleCalendarCredentials?> GetAsync(int doctorId, CancellationToken cancellationToken = default);
    Task<bool> SaveAsync(int doctorId, string accountEmail, string refreshToken, CancellationToken cancellationToken = default);
    Task<bool> DisconnectAsync(int doctorId, CancellationToken cancellationToken = default);
}

public sealed class GoogleCalendarCredentialStore(AppDbContext db, IDataProtectionProvider protection)
    : IGoogleCalendarCredentialStore
{
    private readonly IDataProtector _protector = protection.CreateProtector("HospitalSystem.GoogleCalendar.DoctorRefreshToken.v1");

    public async Task<GoogleCalendarCredentials?> GetAsync(int doctorId, CancellationToken cancellationToken = default)
    {
        var doctor = await db.Doctors.AsNoTracking().SingleOrDefaultAsync(item => item.DoctorId == doctorId, cancellationToken);
        if (doctor is null || string.IsNullOrWhiteSpace(doctor.GoogleRefreshTokenProtected)
            || string.IsNullOrWhiteSpace(doctor.CalendarId) || string.IsNullOrWhiteSpace(doctor.GoogleCalendarEmail))
            return null;

        try
        {
            return new GoogleCalendarCredentials(
                _protector.Unprotect(doctor.GoogleRefreshTokenProtected),
                doctor.CalendarId,
                doctor.GoogleCalendarEmail);
        }
        catch (System.Security.Cryptography.CryptographicException)
        {
            return null;
        }
    }

    public async Task<bool> SaveAsync(int doctorId, string accountEmail, string refreshToken, CancellationToken cancellationToken = default)
    {
        var doctor = await db.Doctors.SingleOrDefaultAsync(item => item.DoctorId == doctorId, cancellationToken);
        if (doctor is null)
            return false;

        doctor.GoogleRefreshTokenProtected = _protector.Protect(refreshToken);
        doctor.GoogleCalendarEmail = accountEmail.Trim().ToLowerInvariant();
        doctor.CalendarId = "primary";
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> DisconnectAsync(int doctorId, CancellationToken cancellationToken = default)
    {
        var doctor = await db.Doctors.SingleOrDefaultAsync(item => item.DoctorId == doctorId, cancellationToken);
        if (doctor is null)
            return false;

        doctor.GoogleRefreshTokenProtected = null;
        doctor.GoogleCalendarEmail = null;
        doctor.CalendarId = null;
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }
}
