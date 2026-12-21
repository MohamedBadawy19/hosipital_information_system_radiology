using HospitalSystem.Models.ViewModels;

namespace HospitalSystem.Services;

public interface IDashboardService
{
    Task<DashboardViewModel> GetAsync(CancellationToken cancellationToken = default);
}
