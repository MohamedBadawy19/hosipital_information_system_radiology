using HospitalSystem.Models;
using HospitalSystem.Models.ViewModels;

namespace HospitalSystem.Services;

public interface IPatientFileService
{
    Task<IReadOnlyList<PatientFile>> GetForPatientAsync(int patientId);
    Task<IReadOnlyList<PatientFile>> GetForScanAsync(int scanRequestId);

    /// <summary>Returns null on success, otherwise a message for the user.</summary>
    Task<string?> UploadAsync(FileUploadViewModel model, int userId);

    Task<(Stream Content, string ContentType, string OriginalName)?> OpenAsync(int fileId, int userId);
}
