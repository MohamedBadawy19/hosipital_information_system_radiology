using HospitalSystem.Models;
using Microsoft.EntityFrameworkCore;
using HospitalSystem.Data.Seeding;
namespace HospitalSystem.Data;

public static class DbSeeder
{
    public static async Task SeedAsync(AppDbContext dbContext)
    {
        await UserSeeder.SeedAsync(dbContext);

        var doctors = await dbContext.Doctors.ToListAsync();
        foreach (var (email, specialty, calendarId) in new[]
        {
            ("dr.salma@example.test", "Radiology", "primary"),
            ("dr.karim@example.test", "Diagnostic Imaging", "secondary")
        })
        {
            var doctorUser = await dbContext.Users.SingleAsync(x => x.Email == email);
            if (doctors.All(x => x.UserId != doctorUser.UserId))
                dbContext.Doctors.Add(new Doctor { UserId = doctorUser.UserId, Specialty = specialty, CalendarId = calendarId });
        }
        await dbContext.SaveChangesAsync();

        var staff = await dbContext.Users.FirstAsync(
            u => u.Email == "staff@example.test"
        );

        var patientUser = await dbContext.Users.SingleAsync(x => x.Email == "patient@example.test");
        var patients = await dbContext.Patients.OrderBy(x => x.PatientId).ToListAsync();
        if (patients.Count == 0)
        {
            patients.AddRange(
                new Patient { CreatedBy = staff.UserId, FullName = "Amina Hassan", DateOfBirth = new DateOnly(1988, 4, 12), Phone = "+20 100 000 0001", Email = "amina@example.test" },
                new Patient { CreatedBy = staff.UserId, FullName = "Omar Nabil", DateOfBirth = new DateOnly(1975, 9, 3), Phone = "+20 100 000 0002" },
                new Patient { CreatedBy = staff.UserId, FullName = "Mariam Adel", DateOfBirth = new DateOnly(2001, 1, 25), Phone = "+20 100 000 0003" });
            dbContext.Patients.AddRange(patients);
            await dbContext.SaveChangesAsync();
        }
        var firstPatient = patients.First();
        firstPatient.UserId ??= patientUser.UserId;
        while (patients.Count < 25)
        {
            var number = patients.Count + 1;
            var patient = new Patient
            {
                CreatedBy = staff.UserId,
                FullName = $"Sample Patient {number:00}",
                DateOfBirth = new DateOnly(1970 + number % 35, 1 + number % 12, 1 + number % 27),
                Phone = $"+20 100 000 {number:0000}"
            };
            patients.Add(patient);
            dbContext.Patients.Add(patient);
        }
        await dbContext.SaveChangesAsync();

        if (!await dbContext.Appointments.AnyAsync())
        {
            var doctorIds = await dbContext.Doctors.OrderBy(x => x.DoctorId).Select(x => x.DoctorId).ToListAsync();
            var futureDay = DateTime.Today.AddDays(1);
            while (futureDay.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday) futureDay = futureDay.AddDays(1);
            dbContext.Appointments.AddRange(
                new Appointment { PatientId = patients[0].PatientId, DoctorId = doctorIds[0], StartTime = futureDay.AddHours(9), EndTime = futureDay.AddHours(9.5), Status = AppointmentStatus.Booked, Reason = "Development sample", CreatedBy = staff.UserId, CreatedAt = DateTime.Now, UpdatedAt = DateTime.Now, CalendarSyncStatus = CalendarSyncStatus.NotConfigured },
                new Appointment { PatientId = patients[1].PatientId, DoctorId = doctorIds[1], StartTime = futureDay.AddDays(-7).AddHours(10), EndTime = futureDay.AddDays(-7).AddHours(10.5), Status = AppointmentStatus.Completed, Reason = "Development sample", CreatedBy = staff.UserId, CreatedAt = DateTime.Now, UpdatedAt = DateTime.Now, CalendarSyncStatus = CalendarSyncStatus.NotConfigured },
                new Appointment { PatientId = patients[2].PatientId, DoctorId = doctorIds[0], StartTime = futureDay.AddHours(11), EndTime = futureDay.AddHours(11.5), Status = AppointmentStatus.Cancelled, Reason = "Development sample", CreatedBy = staff.UserId, CreatedAt = DateTime.Now, UpdatedAt = DateTime.Now, CalendarSyncStatus = CalendarSyncStatus.NotConfigured });
            await dbContext.SaveChangesAsync();
        }

        if (!await dbContext.Visits.AnyAsync())
        {
            var completed = await dbContext.Appointments.SingleAsync(x => x.Status == AppointmentStatus.Completed);
            dbContext.Visits.Add(new Visit { PatientId = completed.PatientId, DoctorId = completed.DoctorId, AppointmentId = completed.AppointmentId,
                VisitDate = completed.StartTime, VisitType = "Imaging consultation", Outcome = "Development sample visit", Notes = "Seeded for local learning." });
            await dbContext.SaveChangesAsync();
        }

        if (!await dbContext.ScanRequests.AnyAsync())
        {
            var visit = await dbContext.Visits.FirstAsync();
            var doctor = await dbContext.Doctors.FirstAsync(x => x.DoctorId == visit.DoctorId);
            dbContext.ScanRequests.AddRange(
                new ScanRequest { PatientId = visit.PatientId, VisitId = visit.VisitId, RequestedByDoctorId = doctor.DoctorId, Modality = ScanModality.MRI, BodyPart = "Head", ClinicalNotes = "Sample requested scan", Status = ScanRequestStatus.Requested },
                new ScanRequest { PatientId = visit.PatientId, VisitId = visit.VisitId, RequestedByDoctorId = doctor.DoctorId, Modality = ScanModality.CT, BodyPart = "Chest", ClinicalNotes = "Sample scheduled scan", Status = ScanRequestStatus.Scheduled, ScheduledFor = DateTime.Now.AddDays(2) },
                new ScanRequest { PatientId = visit.PatientId, VisitId = visit.VisitId, RequestedByDoctorId = doctor.DoctorId, Modality = ScanModality.XRay, BodyPart = "Wrist", ClinicalNotes = "Sample reported scan", Status = ScanRequestStatus.Reported, PerformedAt = DateTime.Now.AddDays(-1), PerformedBy = staff.UserId, ReportText = "No acute finding (development sample).", ReportedByDoctorId = doctor.DoctorId, ReportedAt = DateTime.Now });
            await dbContext.SaveChangesAsync();
        }
    }
}
