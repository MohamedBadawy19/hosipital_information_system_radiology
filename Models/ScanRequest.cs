namespace HospitalSystem.Models;

public class ScanRequest
{
    public int ScanRequestId { get; set; }
    public int PatientId { get; set; }
    public int? VisitId { get; set; }
    public int RequestedByDoctorId { get; set; }

    public string Modality { get; set; } = string.Empty;
    public string BodyPart { get; set; } = string.Empty;
    public string? ClinicalNotes { get; set; }
    public ScanStatus Status { get; set; } = ScanStatus.Requested;

    public DateTime RequestedAt { get; set; }
    public DateTime? ScheduledFor { get; set; }
    public DateTime? PerformedAt { get; set; }
    public int? PerformedBy { get; set; }

    public string? ReportText { get; set; }
    public int? ReportedByDoctorId { get; set; }
    public DateTime? ReportedAt { get; set; }

    public Patient? Patient { get; set; }
    public Visit? Visit { get; set; }
    public Doctor? RequestedByDoctor { get; set; }
    public User? PerformedByUser { get; set; }
    public Doctor? ReportedByDoctor { get; set; }
    public ICollection<PatientFile> Files { get; set; } = new List<PatientFile>();
}
