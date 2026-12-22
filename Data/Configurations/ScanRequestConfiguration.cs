
using HospitalSystem.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HospitalSystem.Data.Configurations;

public class ScanRequestConfiguration : IEntityTypeConfiguration<ScanRequest>
{
    public void Configure(EntityTypeBuilder<ScanRequest> entity)
    {
        entity.ToTable("scan_requests", table => table.HasCheckConstraint(
            "ck_scan_requests_status",
            "status IN ('Requested','Scheduled','Performed','Reported')"));

        entity.HasKey(s => s.ScanRequestId);

        entity.Property(s => s.ScanRequestId)
            .HasColumnName("scan_request_id")
            .ValueGeneratedOnAdd();

        entity.Property(s => s.PatientId)
            .HasColumnName("patient_id");

        entity.Property(s => s.VisitId)
            .HasColumnName("visit_id");

        entity.Property(s => s.RequestedByDoctorId)
            .HasColumnName("requested_by_doctor_id");

        entity.Property(s => s.Modality)
            .HasColumnName("modality")
            .HasMaxLength(30)
            .IsRequired();

        entity.Property(s => s.BodyPart)
            .HasColumnName("body_part")
            .HasMaxLength(100)
            .IsRequired();

        entity.Property(s => s.ClinicalNotes)
            .HasColumnName("clinical_notes")
            .HasMaxLength(2000);

        entity.Property(s => s.Status)
            .HasColumnName("status")
            .HasConversion<string>()
            .HasMaxLength(20);

        entity.Property(s => s.RequestedAt)
            .HasColumnName("requested_at")
            .HasColumnType("timestamp without time zone");

        entity.Property(s => s.ScheduledFor)
            .HasColumnName("scheduled_for")
            .HasColumnType("timestamp without time zone");

        entity.Property(s => s.PerformedAt)
            .HasColumnName("performed_at")
            .HasColumnType("timestamp without time zone");

        entity.Property(s => s.PerformedBy)
            .HasColumnName("performed_by");

        entity.Property(s => s.ReportText)
            .HasColumnName("report_text")
            .HasMaxLength(10000);

        entity.Property(s => s.ReportedByDoctorId)
            .HasColumnName("reported_by_doctor_id");

        entity.Property(s => s.ReportedAt)
            .HasColumnName("reported_at")
            .HasColumnType("timestamp without time zone");

        entity.HasOne(s => s.Patient)
            .WithMany()
            .HasForeignKey(s => s.PatientId)
            .OnDelete(DeleteBehavior.Restrict);

        entity.HasOne(s => s.Visit)
            .WithMany()
            .HasForeignKey(s => s.VisitId)
            .OnDelete(DeleteBehavior.SetNull);

        entity.HasOne(s => s.RequestedByDoctor)
            .WithMany()
            .HasForeignKey(s => s.RequestedByDoctorId)
            .OnDelete(DeleteBehavior.Restrict);

        entity.HasOne(s => s.PerformedByUser)
            .WithMany()
            .HasForeignKey(s => s.PerformedBy)
            .OnDelete(DeleteBehavior.Restrict);

        entity.HasOne(s => s.ReportedByDoctor)
            .WithMany()
            .HasForeignKey(s => s.ReportedByDoctorId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
