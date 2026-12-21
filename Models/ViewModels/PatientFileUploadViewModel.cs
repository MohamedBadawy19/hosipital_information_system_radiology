using System.ComponentModel.DataAnnotations;
using HospitalSystem.Models;
using Microsoft.AspNetCore.Http;

namespace HospitalSystem.Models.ViewModels;

public sealed class PatientFileUploadViewModel
{
    public int PatientId { get; set; }
    public int? ScanRequestId { get; set; }
    [EnumDataType(typeof(FileCategory))]
    public FileCategory Category { get; set; }
    [Required]
    public IFormFile? File { get; set; }
}
