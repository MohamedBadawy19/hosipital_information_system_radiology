using HospitalSystem.Models;
using Microsoft.EntityFrameworkCore;

namespace HospitalSystem.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Patient> Patients => Set<Patient>();
    public DbSet<Doctor> Doctors => Set<Doctor>();
    public DbSet<Appointment> Appointments => Set<Appointment>();
    public DbSet<Visit> Visits => Set<Visit>();
    public DbSet<ContactMessage> ContactMessages => Set<ContactMessage>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<ScanRequest> ScanRequests => Set<ScanRequest>();
    public DbSet<PatientFile> PatientFiles => Set<PatientFile>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>(entity =>
        {
            entity.ToTable("users", table => table.HasCheckConstraint("ck_users_role_id", "role_id IN (1, 2, 3, 4)"));
            entity.HasKey(x => x.UserId);
            entity.Property(x => x.UserId).HasColumnName("user_id").ValueGeneratedOnAdd();
            entity.Property(x => x.RoleId).HasColumnName("role_id").HasConversion<int>().IsRequired();
            entity.Property(x => x.FullName).HasColumnName("full_name").HasMaxLength(100).IsRequired();
            entity.Property(x => x.Email).HasColumnName("email").HasMaxLength(150).IsRequired();
            entity.Property(x => x.PasswordHash).HasColumnName("password_hash").IsRequired();
            entity.Property(x => x.IsActive).HasColumnName("is_active").HasDefaultValue(true).IsRequired();
            entity.Property(x => x.CreatedAt).HasColumnName("created_at").HasColumnType("timestamp without time zone").HasDefaultValueSql("CURRENT_TIMESTAMP").IsRequired();
            entity.HasIndex(x => x.Email).IsUnique().HasDatabaseName("ux_users_email");
        });

        modelBuilder.Entity<Patient>(entity =>
        {
            entity.ToTable("patients", table => table.HasCheckConstraint("ck_patients_phone", "phone ~ '^[0-9+() -]{7,20}$'"));
            entity.HasKey(x => x.PatientId);
            entity.Property(x => x.PatientId).HasColumnName("patient_id").ValueGeneratedOnAdd();
            entity.Property(x => x.UserId).HasColumnName("user_id");
            entity.Property(x => x.IsActive).HasColumnName("is_active").HasDefaultValue(true).IsRequired();
            entity.Property(x => x.CreatedBy).HasColumnName("created_by").IsRequired();
            entity.Property(x => x.FullName).HasColumnName("full_name").HasMaxLength(100).IsRequired();
            entity.Property(x => x.DateOfBirth).HasColumnName("date_of_birth").HasColumnType("date").IsRequired();
            entity.Property(x => x.Phone).HasColumnName("phone").HasMaxLength(20).IsRequired();
            entity.Property(x => x.Email).HasColumnName("email").HasMaxLength(150);
            entity.Property(x => x.PhotoPath).HasColumnName("photo_path").HasMaxLength(255);
            entity.Property(x => x.CreatedAt).HasColumnName("created_at").HasColumnType("timestamp without time zone").HasDefaultValueSql("CURRENT_TIMESTAMP").IsRequired();
            entity.Property(x => x.UpdatedAt).HasColumnName("updated_at").HasColumnType("timestamp without time zone");
            entity.HasOne(x => x.CreatedByUser).WithMany(x => x.CreatedPatients).HasForeignKey(x => x.CreatedBy).OnDelete(DeleteBehavior.Restrict).HasConstraintName("fk_patients_users_created_by");
            entity.HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict).HasConstraintName("fk_patients_users_user_id");
            entity.HasIndex(x => x.UserId).IsUnique().HasFilter("user_id IS NOT NULL").HasDatabaseName("ux_patients_user_id");
        });

        modelBuilder.Entity<Doctor>(entity =>
        {
            entity.ToTable("doctors");
            entity.HasKey(x => x.DoctorId);
            entity.Property(x => x.DoctorId).HasColumnName("doctor_id").ValueGeneratedOnAdd();
            entity.Property(x => x.UserId).HasColumnName("user_id").IsRequired();
            entity.Property(x => x.Specialty).HasColumnName("specialty").HasMaxLength(100).IsRequired();
            entity.Property(x => x.Bio).HasColumnName("bio").HasMaxLength(2000);
            entity.Property(x => x.CalendarId).HasColumnName("calendar_id").HasMaxLength(255);
            entity.HasOne(x => x.User).WithOne().HasForeignKey<Doctor>(x => x.UserId).OnDelete(DeleteBehavior.Restrict).HasConstraintName("fk_doctors_users_user_id");
            entity.HasIndex(x => x.UserId).IsUnique().HasDatabaseName("ux_doctors_user_id");
        });

        modelBuilder.Entity<ContactMessage>(entity =>
        {
            entity.ToTable("contact_messages");
            entity.HasKey(x => x.MessageId);
            entity.Property(x => x.MessageId).HasColumnName("message_id").ValueGeneratedOnAdd();
            entity.Property(x => x.Name).HasColumnName("name").HasMaxLength(100).IsRequired();
            entity.Property(x => x.Email).HasColumnName("email").HasMaxLength(150).IsRequired();
            entity.Property(x => x.Subject).HasColumnName("subject").HasMaxLength(200).IsRequired();
            entity.Property(x => x.Message).HasColumnName("message").HasMaxLength(4000).IsRequired();
            entity.Property(x => x.CreatedAt).HasColumnName("created_at").HasColumnType("timestamp without time zone").HasDefaultValueSql("CURRENT_TIMESTAMP").IsRequired();
            entity.Property(x => x.IsRead).HasColumnName("is_read").HasDefaultValue(false).IsRequired();
        });

        modelBuilder.Entity<AuditLog>(entity =>
        {
            entity.ToTable("audit_logs");
            entity.HasKey(x => x.AuditId);
            entity.Property(x => x.AuditId).HasColumnName("audit_id").ValueGeneratedOnAdd();
            entity.Property(x => x.UserId).HasColumnName("user_id");
            entity.Property(x => x.Action).HasColumnName("action").HasMaxLength(100).IsRequired();
            entity.Property(x => x.Entity).HasColumnName("entity").HasMaxLength(100).IsRequired();
            entity.Property(x => x.EntityId).HasColumnName("entity_id");
            entity.Property(x => x.Details).HasColumnName("details").HasMaxLength(1000);
            entity.Property(x => x.CreatedAt).HasColumnName("created_at").HasColumnType("timestamp without time zone").HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.SetNull);
            entity.HasIndex(x => x.CreatedAt);
        });

        modelBuilder.Entity<ScanRequest>(entity =>
        {
            entity.ToTable("scan_requests", table =>
            {
                table.HasCheckConstraint("ck_scan_requests_status", "status IN ('Requested', 'Scheduled', 'Performed', 'Reported', 'Cancelled')");
                table.HasCheckConstraint("ck_scan_requests_modality", "modality IN ('XRay', 'CT', 'MRI', 'Ultrasound', 'Mammography')");
            });
            entity.HasKey(x => x.ScanRequestId);
            entity.Property(x => x.ScanRequestId).HasColumnName("scan_request_id").ValueGeneratedOnAdd();
            entity.Property(x => x.PatientId).HasColumnName("patient_id").IsRequired();
            entity.Property(x => x.VisitId).HasColumnName("visit_id");
            entity.Property(x => x.RequestedByDoctorId).HasColumnName("requested_by_doctor_id").IsRequired();
            entity.Property(x => x.Modality).HasColumnName("modality").HasConversion<string>().HasMaxLength(30).IsRequired();
            entity.Property(x => x.BodyPart).HasColumnName("body_part").HasMaxLength(100).IsRequired();
            entity.Property(x => x.ClinicalNotes).HasColumnName("clinical_notes").HasMaxLength(2000).IsRequired();
            entity.Property(x => x.Status).HasColumnName("status").HasConversion<string>().HasMaxLength(20).IsRequired();
            entity.Property(x => x.RequestedAt).HasColumnName("requested_at").HasColumnType("timestamp without time zone").HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(x => x.ScheduledFor).HasColumnName("scheduled_for").HasColumnType("timestamp without time zone");
            entity.Property(x => x.PerformedAt).HasColumnName("performed_at").HasColumnType("timestamp without time zone");
            entity.Property(x => x.PerformedBy).HasColumnName("performed_by");
            entity.Property(x => x.ReportText).HasColumnName("report_text");
            entity.Property(x => x.ReportedByDoctorId).HasColumnName("reported_by_doctor_id");
            entity.Property(x => x.ReportedAt).HasColumnName("reported_at").HasColumnType("timestamp without time zone");
            entity.HasOne(x => x.Patient).WithMany().HasForeignKey(x => x.PatientId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.Visit).WithMany().HasForeignKey(x => x.VisitId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.RequestedByDoctor).WithMany().HasForeignKey(x => x.RequestedByDoctorId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<User>().WithMany().HasForeignKey(x => x.PerformedBy).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Doctor>().WithMany().HasForeignKey(x => x.ReportedByDoctorId).OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(x => x.PatientId);
            entity.HasIndex(x => x.VisitId);
        });

        modelBuilder.Entity<PatientFile>(entity =>
        {
            entity.ToTable("patient_files", table =>
            {
                table.HasCheckConstraint("ck_patient_files_category", "category IN ('Scan', 'Report', 'Referral')");
                table.HasCheckConstraint("ck_patient_files_size", "size_bytes > 0 AND size_bytes <= 26214400");
            });
            entity.HasKey(x => x.FileId);
            entity.Property(x => x.FileId).HasColumnName("file_id").ValueGeneratedOnAdd();
            entity.Property(x => x.PatientId).HasColumnName("patient_id").IsRequired();
            entity.Property(x => x.ScanRequestId).HasColumnName("scan_request_id");
            entity.Property(x => x.Category).HasColumnName("category").HasConversion<string>().HasMaxLength(20).IsRequired();
            entity.Property(x => x.OriginalName).HasColumnName("original_name").HasMaxLength(255).IsRequired();
            entity.Property(x => x.StoredName).HasColumnName("stored_name").HasMaxLength(80).IsRequired();
            entity.Property(x => x.ContentType).HasColumnName("content_type").HasMaxLength(100).IsRequired();
            entity.Property(x => x.SizeBytes).HasColumnName("size_bytes").IsRequired();
            entity.Property(x => x.UploadedBy).HasColumnName("uploaded_by").IsRequired();
            entity.Property(x => x.UploadedAt).HasColumnName("uploaded_at").HasColumnType("timestamp without time zone").HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.HasOne(x => x.Patient).WithMany().HasForeignKey(x => x.PatientId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.ScanRequest).WithMany().HasForeignKey(x => x.ScanRequestId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<User>().WithMany().HasForeignKey(x => x.UploadedBy).OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(x => x.PatientId);
            entity.HasIndex(x => x.ScanRequestId);
        });

        modelBuilder.Entity<Visit>(entity =>
        {
            entity.ToTable("visits");
            entity.HasKey(x => x.VisitId);
            entity.Property(x => x.VisitId).HasColumnName("visit_id").ValueGeneratedOnAdd();
            entity.Property(x => x.PatientId).HasColumnName("patient_id").IsRequired();
            entity.Property(x => x.DoctorId).HasColumnName("doctor_id").IsRequired();
            entity.Property(x => x.AppointmentId).HasColumnName("appointment_id");
            entity.Property(x => x.VisitDate).HasColumnName("visit_date").HasColumnType("timestamp without time zone").IsRequired();
            entity.Property(x => x.VisitType).HasColumnName("visit_type").HasMaxLength(50).IsRequired();
            entity.Property(x => x.Outcome).HasColumnName("outcome").HasMaxLength(1000);
            entity.Property(x => x.Notes).HasColumnName("notes");
            entity.Property(x => x.CreatedAt).HasColumnName("created_at").HasColumnType("timestamp without time zone").HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.HasOne(x => x.Patient).WithMany(x => x.Visits).HasForeignKey(x => x.PatientId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.Doctor).WithMany(x => x.Visits).HasForeignKey(x => x.DoctorId).OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(x => x.AppointmentId).IsUnique().HasFilter("appointment_id IS NOT NULL");
        });

        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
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
            if (entry.State is EntityState.Added or EntityState.Modified) entry.Entity.Email = entry.Entity.Email.Trim().ToLowerInvariant();
        foreach (var entry in ChangeTracker.Entries<Patient>())
            if ((entry.State is EntityState.Added or EntityState.Modified) && !string.IsNullOrWhiteSpace(entry.Entity.Email)) entry.Entity.Email = entry.Entity.Email.Trim().ToLowerInvariant();
        foreach (var entry in ChangeTracker.Entries<ContactMessage>())
            if (entry.State is EntityState.Added or EntityState.Modified) entry.Entity.Email = entry.Entity.Email.Trim().ToLowerInvariant();
    }
}
