namespace HospitalSystem.Services;

public record AccountResult(bool Succeeded, string? Error = null)
{
    public static AccountResult Ok() => new(true);
    public static AccountResult Fail(string error) => new(false, error);
}