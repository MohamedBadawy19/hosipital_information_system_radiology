
using HospitalSystem.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HospitalSystem.Data.Configurations;

public sealed class DoctorConfiguration : IEntityTypeConfiguration<Doctor>
{
    public void Configure(EntityTypeBuilder<Doctor> entity)
    {
        entity.ToTable("doctors");

        entity.HasKey(d => d.DoctorId);

        entity.Property(d => d.DoctorId)
            .HasColumnName("doctor_id")
            .ValueGeneratedOnAdd();

        entity.Property(d => d.UserId)
            .HasColumnName("user_id")
            .IsRequired();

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

        entity.Property(d => d.GoogleRefreshTokenProtected)
            .HasColumnName("google_refresh_token_protected")
            .HasColumnType("text");

        entity.Property(d => d.GoogleCalendarEmail)
            .HasColumnName("google_calendar_email")
            .HasMaxLength(255);

        // One-to-one relationship between Doctor and User
        entity.HasOne(d => d.User)
            .WithOne()
            .HasForeignKey<Doctor>(d => d.UserId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_doctors_users_user_id");

        // Each user can be linked to at most one doctor
        entity.HasIndex(d => d.UserId)
            .IsUnique()
            .HasDatabaseName("ux_doctors_user_id");
    }
}
