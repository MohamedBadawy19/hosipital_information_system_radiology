
using HospitalSystem.ViewModels;

namespace HospitalSystem.Services;

public interface IDashboardService
{
    Task<DashboardViewModel> GetDashboardAsync();
}
