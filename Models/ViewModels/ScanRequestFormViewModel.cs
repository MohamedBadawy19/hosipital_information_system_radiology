using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace HospitalSystem.Models.ViewModels;

public class ScanRequestFormViewModel
{
    public static readonly string[] Modalities = ["X-Ray", "CT", "MRI", "Ultrasound", "Mammography"];

    [Range(1, int.MaxValue, ErrorMessage = "Choose a patient.")]
    [Display(Name = "Patient")]
    public int PatientId { get; set; }

    [Display(Name = "Related visit (optional)")]
    public int? VisitId { get; set; }

    [Required(ErrorMessage = "Choose a modality."), StringLength(30)]
    public string Modality { get; set; } = string.Empty;

    [Required(ErrorMessage = "Enter the body part."), StringLength(100)]
    [Display(Name = "Body part")]
    public string BodyPart { get; set; } = string.Empty;

    [StringLength(2000)]
    [Display(Name = "Clinical notes")]
    public string? ClinicalNotes { get; set; }

    public List<SelectListItem> Patients { get; set; } = [];
    public List<SelectListItem> Visits { get; set; } = [];
}
