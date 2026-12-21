namespace HospitalSystem.Models;

public class PatientFile
{
    public int FileId { get; set; }
    public int PatientId { get; set; }
    public int? ScanRequestId { get; set; }
    public FileCategory Category { get; set; }

    public string OriginalName { get; set; } = string.Empty; // display only
    public string StoredName { get; set; } = string.Empty;   // random name on disk
    public string ContentType { get; set; } = string.Empty;
    public long SizeBytes { get; set; }

    public int UploadedBy { get; set; }
    public DateTime UploadedAt { get; set; }

    public Patient? Patient { get; set; }
    public ScanRequest? ScanRequest { get; set; }
    public User? UploadedByUser { get; set; }
}
