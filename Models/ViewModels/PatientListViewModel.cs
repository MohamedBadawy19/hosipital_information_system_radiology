
namespace HospitalSystem.Models.ViewModels;

//This represents the entire page. contains the list of patients and the pagination information.
public class PatientsListViewModel
{
    public List<PatientViewModel> Patients { get; set; } = new();

    public int CurrentPage { get; set; }

    public int TotalPages { get; set; }

    public int PageSize { get; set; }

    public string? Search { get; set; }
}
