using HospitalSystem.Models;
using Microsoft.EntityFrameworkCore;

namespace HospitalSystem.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();

    public DbSet<Patient> Patients => Set<Patient>();

    public DbSet<Doctor> Doctors { get; set; }
    public DbSet<Appointment> Appointments { get; set; }
    public DbSet<Visit> Visits { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>(entity =>
        {
            entity.ToTable("users", table => table.HasCheckConstraint(
                "ck_users_role_id", "role_id IN (1, 2, 3, 4)"));

            entity.HasKey(user => user.UserId);
            entity.Property(user => user.UserId).HasColumnName("user_id").ValueGeneratedOnAdd();
            entity.Property(user => user.RoleId).HasColumnName("role_id").HasConversion<int>().IsRequired();
            entity.Property(user => user.FullName).HasColumnName("full_name").HasMaxLength(100).IsRequired();
            entity.Property(user => user.Email).HasColumnName("email").HasMaxLength(150).IsRequired();
            entity.Property(user => user.PasswordHash).HasColumnName("password_hash").IsRequired();
            entity.Property(user => user.IsActive).HasColumnName("is_active").HasDefaultValue(true).IsRequired();
            entity.Property(user => user.CreatedAt).HasColumnName("created_at")
                .HasColumnType("timestamp without time zone").HasDefaultValueSql("CURRENT_TIMESTAMP").IsRequired();
            entity.HasIndex(user => user.Email).IsUnique().HasDatabaseName("ux_users_email");
        });

        modelBuilder.Entity<Patient>(entity =>
        {
            entity.ToTable("patients");

            entity.HasKey(patient => patient.PatientId);
            entity.Property(patient => patient.PatientId).HasColumnName("patient_id").ValueGeneratedOnAdd();
            entity.Property(patient => patient.CreatedBy).HasColumnName("created_by").IsRequired();
            entity.Property(patient => patient.FullName).HasColumnName("full_name").HasMaxLength(100).IsRequired();
            entity.Property(patient => patient.DateOfBirth).HasColumnName("date_of_birth").HasColumnType("date").IsRequired();
            entity.Property(patient => patient.Phone).HasColumnName("phone").HasMaxLength(20).IsRequired();
            entity.Property(patient => patient.Email).HasColumnName("email").HasMaxLength(150);
            entity.Property(patient => patient.PhotoPath).HasColumnName("photo_path").HasMaxLength(255);
            entity.Property(patient => patient.CreatedAt).HasColumnName("created_at")
                .HasColumnType("timestamp without time zone").HasDefaultValueSql("CURRENT_TIMESTAMP").IsRequired();
            entity.Property(patient => patient.UpdatedAt).HasColumnName("updated_at")
                .HasColumnType("timestamp without time zone");

            entity.HasOne(patient => patient.CreatedByUser)
                .WithMany(user => user.CreatedPatients)
                .HasForeignKey(patient => patient.CreatedBy)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("fk_patients_users_created_by");
        });
        

        //Visit relationships with patient, doctor,appointments:

        modelBuilder.Entity<Visit>()
            .HasOne(v => v.Patient)
            .WithMany()
            .HasForeignKey(v => v.PatientId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Visit>()
            .HasOne(v => v.Doctor)
            .WithMany(d => d.Visits)
            .HasForeignKey(v => v.DoctorId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Visit>()
            .HasOne(v => v.Appointment)
            .WithOne()
            .HasForeignKey<Visit>(v => v.AppointmentId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Visit>()
            .HasIndex(v => v.AppointmentId)
            .IsUnique();
    }




    public override int SaveChanges()
    {
        NormalizeEmails();
        return base.SaveChanges();
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        NormalizeEmails();
        return base.SaveChangesAsync(cancellationToken);
    }

    private void NormalizeEmails()
    {
        foreach (var entry in ChangeTracker.Entries<User>())
        {
            if (entry.State is EntityState.Added or EntityState.Modified)
                entry.Entity.Email = entry.Entity.Email.Trim().ToLowerInvariant();
        }

        foreach (var entry in ChangeTracker.Entries<Patient>())
        {
            if ((entry.State is EntityState.Added or EntityState.Modified) && !string.IsNullOrWhiteSpace(entry.Entity.Email))
                entry.Entity.Email = entry.Entity.Email.Trim().ToLowerInvariant();
        }
    }
}
