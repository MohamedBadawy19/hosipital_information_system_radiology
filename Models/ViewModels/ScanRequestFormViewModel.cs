using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace HospitalSystem.Models.ViewModels;

public sealed class ScanRequestFormViewModel
{
    [Range(1, int.MaxValue)] public int PatientId { get; set; }
    public int? VisitId { get; set; }
    [Range(1, 5)] public int Modality { get; set; }
    [Required, StringLength(100)] public string BodyPart { get; set; } = string.Empty;
    [Required, StringLength(2000)] public string ClinicalNotes { get; set; } = string.Empty;
    public IReadOnlyList<SelectListItem> Patients { get; set; } = [];
}
