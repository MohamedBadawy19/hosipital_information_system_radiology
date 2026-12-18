namespace HospitalSystem.Services;

// Represents the result of an authentication operation.

// An account operation might return:
// - Success: the credentials are correct.
// - Failure: the email or password is incorrect.
// - Inactive account: the account exists but has been disabled.
// Instead of returning only true or false, a result object provides more information about what happened.

public record AccountResult(bool Succeeded, string? Error = null)
{
    public static AccountResult Ok() => new(true);
    public static AccountResult Fail(string error) => new(false, error);
}