
using HospitalSystem.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HospitalSystem.Data.Configurations;

public class PatientFileConfiguration : IEntityTypeConfiguration<PatientFile>
{
    public void Configure(EntityTypeBuilder<PatientFile> entity)
    {
        entity.ToTable("patient_files");

        entity.HasKey(f => f.FileId);

        entity.Property(f => f.FileId)
            .HasColumnName("file_id")
            .ValueGeneratedOnAdd();

        entity.Property(f => f.PatientId)
            .HasColumnName("patient_id");

        entity.Property(f => f.ScanRequestId)
            .HasColumnName("scan_request_id");

        entity.Property(f => f.Category)
            .HasColumnName("category")
            .HasConversion<string>()
            .HasMaxLength(20);

        entity.Property(f => f.OriginalName)
            .HasColumnName("original_name")
            .HasMaxLength(255)
            .IsRequired();

        entity.Property(f => f.StoredName)
            .HasColumnName("stored_name")
            .HasMaxLength(100)
            .IsRequired();

        entity.Property(f => f.ContentType)
            .HasColumnName("content_type")
            .HasMaxLength(100)
            .IsRequired();

        entity.Property(f => f.SizeBytes)
            .HasColumnName("size_bytes");

        entity.Property(f => f.UploadedBy)
            .HasColumnName("uploaded_by");

        entity.Property(f => f.UploadedAt)
            .HasColumnName("uploaded_at")
            .HasColumnType("timestamp without time zone");

        entity.HasIndex(f => f.StoredName)
            .IsUnique();

        entity.HasOne(f => f.Patient)
            .WithMany()
            .HasForeignKey(f => f.PatientId)
            .OnDelete(DeleteBehavior.Restrict);

        entity.HasOne(f => f.ScanRequest)
            .WithMany(s => s.Files)
            .HasForeignKey(f => f.ScanRequestId)
            .OnDelete(DeleteBehavior.Restrict);

        entity.HasOne(f => f.UploadedByUser)
            .WithMany()
            .HasForeignKey(f => f.UploadedBy)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
