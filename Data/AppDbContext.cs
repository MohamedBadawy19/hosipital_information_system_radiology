
using HospitalSystem.Models;
using Microsoft.EntityFrameworkCore;

namespace HospitalSystem.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options)
    : DbContext(options)
{
    public DbSet<User> Users => Set<User>();

    public DbSet<Patient> Patients => Set<Patient>();

    public DbSet<Doctor> Doctors => Set<Doctor>();

    public DbSet<Appointment> Appointments => Set<Appointment>();

    public DbSet<Visit> Visits => Set<Visit>();

    public DbSet<ScanRequest> ScanRequests => Set<ScanRequest>();
    public DbSet<PatientFile> PatientFiles => Set<PatientFile>();

    public DbSet<ContactMessage> ContactMessages => Set<ContactMessage>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {

        modelBuilder.ApplyConfigurationsFromAssembly(
            typeof(AppDbContext).Assembly);

        base.OnModelCreating(modelBuilder);
    }

    public override int SaveChanges()
    {
        NormalizeEmails();

        return base.SaveChanges();
    }

    public override Task<int> SaveChangesAsync(
        CancellationToken cancellationToken = default)
    {
        NormalizeEmails();

        return base.SaveChangesAsync(cancellationToken);
    }

    private void NormalizeEmails()
    {
        foreach (var entry in ChangeTracker.Entries<User>())
        {
            if (entry.State is EntityState.Added or EntityState.Modified)
            {
                entry.Entity.Email =
                    entry.Entity.Email.Trim().ToLowerInvariant();
            }
        }

        foreach (var entry in ChangeTracker.Entries<Patient>())
        {
            if ((entry.State is EntityState.Added or EntityState.Modified)
                && !string.IsNullOrWhiteSpace(entry.Entity.Email))
            {
                entry.Entity.Email =
                    entry.Entity.Email.Trim().ToLowerInvariant();
            }
        }

        foreach (var entry in ChangeTracker.Entries<ContactMessage>())
        {
            if (entry.State is EntityState.Added or EntityState.Modified)
            {
                entry.Entity.Email =
                    entry.Entity.Email.Trim().ToLowerInvariant();
            }
        }
    }
}