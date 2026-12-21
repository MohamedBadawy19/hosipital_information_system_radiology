namespace HospitalSystem.Models;

public enum FileCategory { Scan = 1, Report = 2, Referral = 3 }

public class PatientFile
{
    public int FileId { get; set; }
    public int PatientId { get; set; }
    public int? ScanRequestId { get; set; }
    public FileCategory Category { get; set; }
    public string OriginalName { get; set; } = string.Empty;
    public string StoredName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long SizeBytes { get; set; }
    public int UploadedBy { get; set; }
    public DateTime UploadedAt { get; set; }
    public Patient Patient { get; set; } = null!;
    public ScanRequest? ScanRequest { get; set; }
}
