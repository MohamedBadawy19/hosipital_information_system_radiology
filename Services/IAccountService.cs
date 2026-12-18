using HospitalSystem.Models;
using HospitalSystem.Models.ViewModels;

namespace HospitalSystem.Services;

public interface IAccountService
{
    Task<User?> ValidateCredentialsAsync(string email, string password);
    Task<AccountResult> RegisterPatientAsync(RegisterViewModel model);
}