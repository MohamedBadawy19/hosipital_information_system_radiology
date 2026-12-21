
using HospitalSystem.Models;
using Microsoft.EntityFrameworkCore;

namespace HospitalSystem.Data.Seeding;

public static class DoctorSeeder
{
    private static readonly (
        string Email,
        string Specialty,
        string Bio
    )[] Seeds =
    [
        (
            "dr.salma@example.test",
            "Diagnostic Radiology",
            "Specialist in diagnostic imaging, X-ray, CT and MRI interpretation. Interested in accurate imaging and early disease detection."
        ),
        (
            "dr.karim@example.test",
            "Neuroradiology",
            "Specialist in brain and spinal imaging, with experience in interpreting MRI and CT examinations of the nervous system."
        )
    ];

    public static async Task SeedAsync(AppDbContext dbContext)
    {
        foreach (var seed in Seeds)
        {
            var user = await dbContext.Users
                .FirstOrDefaultAsync(u =>
                    u.Email == seed.Email &&
                    u.RoleId == UserRole.Doctor);

            if (user == null)
                throw new InvalidOperationException(
                    $"Doctor account {seed.Email} was not found. Run UserSeeder first.");

            var alreadyExists = await dbContext.Doctors
                .AnyAsync(d => d.UserId == user.UserId);

            if (alreadyExists)
                continue;

            var doctor = new Doctor
            {
                UserId = user.UserId,
                Specialty = seed.Specialty,
                Bio = seed.Bio,
                CalendarId = null
            };

            dbContext.Doctors.Add(doctor);
        }

        await dbContext.SaveChangesAsync();
    }
}
