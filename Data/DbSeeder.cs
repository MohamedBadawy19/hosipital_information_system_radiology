
using HospitalSystem.Models;
using HospitalSystem.Data.Seeding;
using Microsoft.EntityFrameworkCore;

namespace HospitalSystem.Data;

public static class DbSeeder
{
    public static async Task SeedAsync(AppDbContext dbContext)
    {
        // 1. Create user accounts
        await UserSeeder.SeedAsync(dbContext);

        // 2. Create doctor profiles
        await DoctorSeeder.SeedAsync(dbContext);

        // 3. Seed patients if they don't exist
        if (await dbContext.Patients.AnyAsync())
            return;

        var staff = await dbContext.Users.FirstAsync(
            u => u.Email == "staff@example.test"
        );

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
