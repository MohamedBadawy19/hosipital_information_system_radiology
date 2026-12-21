namespace HospitalSystem.Models;

public enum ScanRequestStatus { Requested = 1, Scheduled = 2, Performed = 3, Reported = 4, Cancelled = 5 }
public enum ScanModality { XRay = 1, CT = 2, MRI = 3, Ultrasound = 4, Mammography = 5 }

public class ScanRequest
{
    public int ScanRequestId { get; set; }
    public int PatientId { get; set; }
    public int? VisitId { get; set; }
    public int RequestedByDoctorId { get; set; }
    public ScanModality Modality { get; set; }
    public string BodyPart { get; set; } = string.Empty;
    public string ClinicalNotes { get; set; } = string.Empty;
    public ScanRequestStatus Status { get; set; } = ScanRequestStatus.Requested;
    public DateTime RequestedAt { get; set; }
    public DateTime? ScheduledFor { get; set; }
    public DateTime? PerformedAt { get; set; }
    public int? PerformedBy { get; set; }
    public string? ReportText { get; set; }
    public int? ReportedByDoctorId { get; set; }
    public DateTime? ReportedAt { get; set; }
    public Patient Patient { get; set; } = null!;
    public Doctor RequestedByDoctor { get; set; } = null!;
    public Visit? Visit { get; set; }
}
