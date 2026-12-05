using HospitalSystem.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace HospitalSystem.Data;

public static class DbSeeder
{
    public static async Task SeedAsync(AppDbContext dbContext)
    {
        // Seed only a completely empty Phase 1 database.
        if (await dbContext.Users.AnyAsync() || await dbContext.Patients.AnyAsync())
            return;

        var hasher = new PasswordHasher<User>();

        var staff = new User
        {
            RoleId = UserRole.Staff,
            FullName = "Development Staff",
            Email = "staff@example.test",
            IsActive = true
        };
        staff.PasswordHash = hasher.HashPassword(staff, "Staff123!");

        dbContext.Users.Add(staff);
        await dbContext.SaveChangesAsync();

        dbContext.Patients.AddRange(
            new Patient
            {
                CreatedBy = staff.UserId,
                FullName = "Amina Hassan",
                DateOfBirth = new DateOnly(1988, 4, 12),
                Phone = "+20 100 000 0001",
                Email = "amina@example.test"
            },
            new Patient
            {
                CreatedBy = staff.UserId,
                FullName = "Omar Nabil",
                DateOfBirth = new DateOnly(1975, 9, 3),
                Phone = "+20 100 000 0002"
            },
            new Patient
            {
                CreatedBy = staff.UserId,
                FullName = "Mariam Adel",
                DateOfBirth = new DateOnly(2001, 1, 25),
                Phone = "+20 100 000 0003"
            });

        await dbContext.SaveChangesAsync();
    }
}
