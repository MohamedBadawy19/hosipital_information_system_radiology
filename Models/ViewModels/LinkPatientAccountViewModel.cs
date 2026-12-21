using Microsoft.AspNetCore.Mvc.Rendering;
using System.ComponentModel.DataAnnotations;

namespace HospitalSystem.Models.ViewModels;

public class LinkPatientAccountViewModel
{
    [Required]
    public int PatientId { get; set; }

    [Required]
    public int UserId { get; set; }

    public List<SelectListItem> Patients { get; set; } = new();

    public List<SelectListItem> PatientAccounts { get; set; } = new();
}

// This ViewModel lets staff choose:
// - An existing patient record that has no linked account.
// - An existing registered user whose role is Patient and who has no linked patient record.