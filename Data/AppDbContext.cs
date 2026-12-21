using HospitalSystem.Models;
using HospitalSystem.Data.Configurations;
using Microsoft.EntityFrameworkCore;

namespace HospitalSystem.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();

    public DbSet<Patient> Patients => Set<Patient>();

    public DbSet<Doctor> Doctors => Set<Doctor>();
    public DbSet<Appointment> Appointments { get; set; }
    public DbSet<Visit> Visits { get; set; }

    public DbSet<ContactMessage> ContactMessages => Set<ContactMessage>();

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
    entity.Property(patient => patient.PatientId)
        .HasColumnName("patient_id")
        .ValueGeneratedOnAdd();

    entity.Property(patient => patient.CreatedBy)
        .HasColumnName("created_by")
        .IsRequired();

    // Link to the patient's own account (nullable).
    entity.Property(patient => patient.UserId)
        .HasColumnName("user_id");

    entity.Property(patient => patient.FullName)
        .HasColumnName("full_name")
        .HasMaxLength(100)
        .IsRequired();

    entity.Property(patient => patient.DateOfBirth)
        .HasColumnName("date_of_birth")
        .HasColumnType("date")
        .IsRequired();

    entity.Property(patient => patient.Phone)
        .HasColumnName("phone")
        .HasMaxLength(20)
        .IsRequired();

    entity.Property(patient => patient.Email)
        .HasColumnName("email")
        .HasMaxLength(150);

    entity.Property(patient => patient.PhotoPath)
        .HasColumnName("photo_path")
        .HasMaxLength(255);

    entity.Property(patient => patient.CreatedAt)
        .HasColumnName("created_at")
        .HasColumnType("timestamp without time zone")
        .HasDefaultValueSql("CURRENT_TIMESTAMP")
        .IsRequired();

    entity.Property(patient => patient.UpdatedAt)
        .HasColumnName("updated_at")
        .HasColumnType("timestamp without time zone");

    // Relationship 1: The user who created the patient record.
    entity.HasOne(patient => patient.CreatedByUser)
        .WithMany(user => user.CreatedPatients)
        .HasForeignKey(patient => patient.CreatedBy)
        .OnDelete(DeleteBehavior.Restrict)
        .HasConstraintName("fk_patients_users_created_by");

    // Relationship 2: The user account belonging to the patient.
    entity.HasOne(patient => patient.UserAccount)
        .WithOne(user => user.PatientProfile)
        .HasForeignKey<Patient>(patient => patient.UserId)
        .OnDelete(DeleteBehavior.Restrict)
        .HasConstraintName("fk_patients_users_user_id");

    // Each user account can belong to at most one patient record.
    entity.HasIndex(patient => patient.UserId)
        .IsUnique()
        .HasDatabaseName("ux_patients_user_id");
});
        
        modelBuilder.Entity<Doctor>(entity =>
            {
                entity.ToTable("doctors");

                // Primary key
                entity.HasKey(d => d.DoctorId);

                entity.Property(d => d.DoctorId)
                    .HasColumnName("doctor_id")
                    .ValueGeneratedOnAdd();

                // Foreign key to User
                entity.Property(d => d.UserId)
                    .HasColumnName("user_id")
                    .IsRequired();

                // Doctor information
                entity.Property(d => d.Specialty)
                    .HasColumnName("specialty")
                    .HasMaxLength(100)
                    .IsRequired();

                entity.Property(d => d.Bio)
                    .HasColumnName("bio")
                    .HasMaxLength(2000);

                entity.Property(d => d.CalendarId)
                    .HasColumnName("calendar_id")
                    .HasMaxLength(255);

                // One-to-one relationship: Doctor -> User
                entity.HasOne(d => d.User)
                    .WithOne()
                    .HasForeignKey<Doctor>(d => d.UserId)
                    .OnDelete(DeleteBehavior.Restrict)
                    .HasConstraintName("fk_doctors_users_user_id");

                // Each User can be linked to at most one Doctor
                entity.HasIndex(d => d.UserId)
                    .IsUnique()
                    .HasDatabaseName("ux_doctors_user_id");
            });



            modelBuilder.Entity<ContactMessage>(entity =>
            {
                entity.ToTable("contact_messages");

                // Primary key
                entity.HasKey(m => m.MessageId);

                entity.Property(m => m.MessageId)
                    .HasColumnName("message_id")
                    .ValueGeneratedOnAdd();

                // Visitor information
                entity.Property(m => m.Name)
                    .HasColumnName("name")
                    .HasMaxLength(100)
                    .IsRequired();

                entity.Property(m => m.Email)
                    .HasColumnName("email")
                    .HasMaxLength(150)
                    .IsRequired();

                entity.Property(m => m.Subject)
                    .HasColumnName("subject")
                    .HasMaxLength(200)
                    .IsRequired();

                entity.Property(m => m.Message)
                    .HasColumnName("message")
                    .HasMaxLength(4000)
                    .IsRequired();

                // Submission timestamp
                entity.Property(m => m.CreatedAt)
                    .HasColumnName("created_at")
                    .HasColumnType("timestamp without time zone")
                    .HasDefaultValueSql("CURRENT_TIMESTAMP")
                    .IsRequired();

                // Message read status
                entity.Property(m => m.IsRead)
                    .HasColumnName("is_read")
                    .HasDefaultValue(false)
                    .IsRequired();
            });


        //Visit relationships with patient, doctor,appointments:

        modelBuilder.Entity<Visit>()
            .HasOne(v => v.Patient)
            .WithMany(patient => patient.Visits)
            .HasForeignKey(v => v.PatientId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Visit>()
            .HasOne(v => v.Doctor)
            .WithMany(d => d.Visits)
            .HasForeignKey(v => v.DoctorId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Visit>()
            .HasOne(v => v.Appointment)
            .WithOne(a => a.Visit)
            .HasForeignKey<Visit>(v => v.AppointmentId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Visit>()
            .HasIndex(v => v.AppointmentId)
            .IsUnique();

        modelBuilder.ApplyConfiguration(new AppointmentConfiguration());
    
            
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

        foreach (var entry in ChangeTracker.Entries<ContactMessage>())
        {
            if (entry.State is EntityState.Added or EntityState.Modified)
                entry.Entity.Email = entry.Entity.Email.Trim().ToLowerInvariant();
        }
    }
}
