using HospitalSystem.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace HospitalSystem.Data.Seeding;

public static class UserSeeder
{
    public const string StaffEmail = "staff@example.test";

    // Development-only credentials. Never use these outside a local database.
    private static readonly (UserRole Role, string Name, string Email, string Password)[] Seeds =
    [
        (UserRole.Admin,   "Development Admin",   "admin@example.test",    "Admin123!"),
        (UserRole.Staff,   "Development Staff",   StaffEmail,              "Staff123!"),
        (UserRole.Doctor,  "Dr. Salma Farouk",    "dr.salma@example.test", "Doctor123!"),
        (UserRole.Doctor,  "Dr. Karim Mansour",   "dr.karim@example.test", "Doctor123!"),
        (UserRole.Patient, "Development Patient", "patient@example.test",  "Patient123!")
    ];

    public static async Task SeedAsync(AppDbContext dbContext)
    {
        var hasher = new PasswordHasher<User>();

        foreach (var seed in Seeds)
        {
            if (await dbContext.Users.AnyAsync(u => u.Email == seed.Email))
                continue;

            var user = new User
            {
                RoleId = seed.Role,
                FullName = seed.Name,
                Email = seed.Email,
                IsActive = true
            };
            user.PasswordHash = hasher.HashPassword(user, seed.Password);
            dbContext.Users.Add(user);
        }

        await dbContext.SaveChangesAsync();
    }
}