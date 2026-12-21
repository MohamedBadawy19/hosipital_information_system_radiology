using HospitalSystem.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HospitalSystem.Data.Configurations;

public sealed class AppointmentConfiguration : IEntityTypeConfiguration<Appointment>
{
    public void Configure(EntityTypeBuilder<Appointment> entity)
    {
        entity.ToTable("appointments", table =>
        {
            table.HasCheckConstraint("ck_appointments_time_range", "end_time > start_time");
            table.HasCheckConstraint("ck_appointments_status", "status IN ('Booked', 'Completed', 'Cancelled')");
            table.HasCheckConstraint("ck_appointments_calendar_sync_status", "calendar_sync_status IN ('Pending', 'Synced', 'Failed', 'NotConfigured')");
        });
        entity.HasKey(x => x.AppointmentId);
        entity.Property(x => x.AppointmentId).HasColumnName("appointment_id").ValueGeneratedOnAdd();
        entity.Property(x => x.PatientId).HasColumnName("patient_id").IsRequired();
        entity.Property(x => x.DoctorId).HasColumnName("doctor_id").IsRequired();
        entity.Property(x => x.StartTime).HasColumnName("start_time").HasColumnType("timestamp without time zone").IsRequired();
        entity.Property(x => x.EndTime).HasColumnName("end_time").HasColumnType("timestamp without time zone").IsRequired();
        entity.Property(x => x.Status).HasColumnName("status").HasConversion<string>().HasMaxLength(20).IsRequired();
        entity.Property(x => x.Reason).HasColumnName("reason").HasMaxLength(500).IsRequired();
        entity.Property(x => x.CreatedBy).HasColumnName("created_by").IsRequired();
        entity.Property(x => x.CreatedAt).HasColumnName("created_at").HasColumnType("timestamp without time zone").HasDefaultValueSql("CURRENT_TIMESTAMP");
        entity.Property(x => x.UpdatedAt).HasColumnName("updated_at").HasColumnType("timestamp without time zone").HasDefaultValueSql("CURRENT_TIMESTAMP");
        entity.Property(x => x.CalendarEventId).HasColumnName("calendar_event_id").HasMaxLength(255);
        entity.Property(x => x.CalendarSyncStatus).HasColumnName("calendar_sync_status").HasConversion<string>().HasMaxLength(20);
        entity.HasIndex(x => new { x.DoctorId, x.StartTime }).IsUnique().HasFilter("status = 'Booked'").HasDatabaseName("ux_appointments_doctor_start_active");
        entity.HasIndex(x => new { x.PatientId, x.StartTime }).IsUnique().HasFilter("status = 'Booked'").HasDatabaseName("ux_appointments_patient_start_active");
        entity.HasOne(x => x.Patient).WithMany(x => x.Appointments).HasForeignKey(x => x.PatientId).OnDelete(DeleteBehavior.Restrict);
        entity.HasOne(x => x.Doctor).WithMany(x => x.Appointments).HasForeignKey(x => x.DoctorId).OnDelete(DeleteBehavior.Restrict);
        entity.HasOne(x => x.CreatedByUser).WithMany().HasForeignKey(x => x.CreatedBy).OnDelete(DeleteBehavior.Restrict);
        entity.HasMany(x => x.Visits).WithOne(x => x.Appointment).HasForeignKey(x => x.AppointmentId).OnDelete(DeleteBehavior.Restrict);
    }
}
