using Microsoft.Extensions.DependencyInjection;

namespace HospitalSystem.Services;

public static class HospitalPortalServiceExtensions
{
    public static IServiceCollection AddHospitalPortalServices(
        this IServiceCollection services)
    {
        services.AddScoped<IDoctorService, DoctorService>();
        services.AddScoped<IContactMessageService, ContactMessageService>();

        return services;
    }
}