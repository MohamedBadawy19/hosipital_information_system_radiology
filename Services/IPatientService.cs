
using HospitalSystem.Models.ViewModels;
using HospitalSystem.Models;


namespace HospitalSystem.Services;

public interface IPatientService
{
    Task<PatientsListViewModel> GetPatientsAsync(
        int page = 1, int pageSize = 10, string? search = null);

    Task<string?> DeleteAsync(int id);

    Task<string?> ValidatePhotoAsync(
        IFormFile? photo);

    Task CreateAsync(
        PatientFormViewModel model, int userId);

    Task<PatientFormViewModel?> GetForEditAsync(int id);

    Task<bool> UpdateAsync(PatientFormViewModel model);
    Task<Patient?> GetWithVisitHistoryAsync(int patientId);

    Task<IReadOnlyList<Patient>> GetUnlinkedPatientsAsync();

    Task<IReadOnlyList<User>> GetUnlinkedPatientAccountsAsync();

    Task<bool> LinkAccountAsync(int patientId, int userId);

    Task<Patient?> GetWithVisitHistoryForUserAsync(int userId);

    Task<PatientsListViewModel> GetPatientsForDoctorAsync(
    int userId,
    int page = 1,
    int pageSize = 10,
    string? search = null);

    Task<Patient?> GetWithVisitHistoryForDoctorAsync(
        int patientId,
        int userId);


}
