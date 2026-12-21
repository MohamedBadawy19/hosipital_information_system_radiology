using System.ComponentModel.DataAnnotations;

namespace HospitalSystem.Models.ViewModels;

public class FileUploadViewModel
{
    public int PatientId { get; set; }
    public int? ScanRequestId { get; set; }
    public FileCategory Category { get; set; }

    [Required(ErrorMessage = "Choose a file.")]
    public IFormFile? File { get; set; }
}
