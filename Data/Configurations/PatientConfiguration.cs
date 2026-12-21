
using HospitalSystem.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HospitalSystem.Data.Configurations;

public sealed class PatientConfiguration : IEntityTypeConfiguration<Patient>
{
    public void Configure(EntityTypeBuilder<Patient> entity)
    {
        entity.ToTable("patients");

        entity.HasKey(patient => patient.PatientId);

        entity.Property(patient => patient.PatientId)
            .HasColumnName("patient_id")
            .ValueGeneratedOnAdd();

        entity.Property(patient => patient.CreatedBy)
            .HasColumnName("created_by")
            .IsRequired();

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

        // User who created the patient record
        entity.HasOne(patient => patient.CreatedByUser)
            .WithMany(user => user.CreatedPatients)
            .HasForeignKey(patient => patient.CreatedBy)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_patients_users_created_by");

        // Patient's own user account
        entity.HasOne(patient => patient.UserAccount)
            .WithOne(user => user.PatientProfile)
            .HasForeignKey<Patient>(patient => patient.UserId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_patients_users_user_id");

        // A user account can belong to at most one patient
        entity.HasIndex(patient => patient.UserId)
            .IsUnique()
            .HasDatabaseName("ux_patients_user_id");
    }
}