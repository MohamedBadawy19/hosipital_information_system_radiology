
using HospitalSystem.Models.ViewModels;
using HospitalSystem.Security;

namespace HospitalSystem.Services;

public interface IPatientService
{
    Task<PatientsListViewModel> GetPatientsAsync(
        int page = 1, int pageSize = 10, CurrentUser? who = null);

    Task<bool> DeleteAsync(int id);

    Task<string?> ValidatePhotoAsync(
        IFormFile? photo);

    Task CreateAsync(
        PatientFormViewModel model, int userId);

    Task<PatientFormViewModel?> GetForEditAsync(int id);

    Task<bool> UpdateAsync(PatientFormViewModel model);

    Task<PatientProfileViewModel?> GetProfileAsync(int patientId, CurrentUser who);
    Task<PatientProfileViewModel?> GetMyProfileAsync(CurrentUser who);


}
