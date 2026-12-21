using HospitalSystem.Models;
using HospitalSystem.Models.ViewModels;

namespace HospitalSystem.Services;

public interface IUserAdminService
{
    Task<UserListViewModel> GetUsersAsync(string? search, UserRole? role, int page, int pageSize);
    Task<AccountResult> SetActiveAsync(int userId, bool isActive, int actingUserId);
    Task<AccountResult> CreateInternalUserAsync(CreateUserViewModel model, int actingUserId);
}
