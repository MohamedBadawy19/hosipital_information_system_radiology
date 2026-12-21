using Microsoft.Extensions.DependencyInjection;

namespace HospitalSystem.Services;

public static class HospitalPortalServiceExtensions
{
    public static IServiceCollection AddHospitalPortalServices(
        this IServiceCollection services)
    {
        services.AddScoped<IDoctorService, DoctorService>();
        services.AddScoped<IAuditService, AuditService>();
        services.AddScoped<IContactService, ContactService>();
        services.AddScoped<IDashboardService, DashboardService>();

        return services;
    }
}
