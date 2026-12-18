using HospitalSystem.Data;
using HospitalSystem.Models;
using HospitalSystem.Models.ViewModels;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace HospitalSystem.Services;


// The account service handles operations:
// 1. Finding a user using their email.
// 2. Checking whether the account is active.
// 3. Verifying the submitted password against the stored password hash.
// 4. Returning the authentication result.

// The controller depends on IAccountService, not directly on AccountService.
// This means the controller does not need to know how authentication is implemented.

public class AccountService(AppDbContext context) : IAccountService
{
    private readonly PasswordHasher<User> _hasher = new();

    public async Task<User?> ValidateCredentialsAsync(string email, string password)
    {
        var normalized = email.Trim().ToLowerInvariant();
        var user = await context.Users.FirstOrDefaultAsync(u => u.Email == normalized);

        if (user == null)
        {
            // Same work as a real check, so response time doesn't reveal which emails exist.
            _hasher.HashPassword(new User(), password);
            return null;
        }

        if (!user.IsActive)
            return null;

        var result = _hasher.VerifyHashedPassword(user, user.PasswordHash, password);
        if (result == PasswordVerificationResult.Failed)
            return null;

        if (result == PasswordVerificationResult.SuccessRehashNeeded)
        {
            user.PasswordHash = _hasher.HashPassword(user, password);
            await context.SaveChangesAsync();
        }

        return user;
    }

    public async Task<AccountResult> RegisterPatientAsync(RegisterViewModel model)
    {
        var email = model.Email.Trim().ToLowerInvariant();

        if (await context.Users.AnyAsync(u => u.Email == email))
            return AccountResult.Fail("An account with this email address already exists.");

        var user = new User
        {
            RoleId = UserRole.Patient,   // never taken from the form
            FullName = model.FullName.Trim(),
            Email = email,
            IsActive = true
        };
        user.PasswordHash = _hasher.HashPassword(user, model.Password);

        context.Users.Add(user);

        try
        {
            await context.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            // Two people registering the same email at the same moment: the unique index refuses the second.
            return AccountResult.Fail("An account with this email address already exists.");
        }

        // TODO (with Member 2): link this user to a patient record via patients.user_id.
        return AccountResult.Ok();
    }
}