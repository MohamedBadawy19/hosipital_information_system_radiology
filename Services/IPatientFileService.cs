using HospitalSystem.Models;
using HospitalSystem.Models.ViewModels;

namespace HospitalSystem.Services;

public interface IPatientFileService
{
    Task<bool> CanDoctorAccessPatientAsync(int patientId, int userId);
    Task<IReadOnlyList<PatientFile>> GetForPatientAsync(int patientId, int? doctorUserId = null);
    Task<IReadOnlyList<PatientFile>> GetForScanAsync(int scanRequestId, int? doctorUserId = null);

    /// <summary>Returns null on success, otherwise a message for the user.</summary>
    Task<string?> UploadAsync(FileUploadViewModel model, int userId, int? doctorUserId = null);

    Task<(Stream Content, string ContentType, string OriginalName)?> OpenAsync(int fileId, int userId, int? doctorUserId = null);
}