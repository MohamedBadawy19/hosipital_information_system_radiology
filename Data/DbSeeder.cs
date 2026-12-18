using HospitalSystem.Models;
using Microsoft.EntityFrameworkCore;
using HospitalSystem.Data.Seeding;
namespace HospitalSystem.Data;

public static class DbSeeder
{
    public static async Task SeedAsync(AppDbContext dbContext)
    {
        await UserSeeder.SeedAsync(dbContext);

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
