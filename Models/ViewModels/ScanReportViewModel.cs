using System.ComponentModel.DataAnnotations;

namespace HospitalSystem.Models.ViewModels;

public class ScanReportViewModel
{
    public int ScanRequestId { get; set; }

    [Required(ErrorMessage = "Write the report before saving."), StringLength(10000)]
    [Display(Name = "Report")]
    public string ReportText { get; set; } = string.Empty;
}
