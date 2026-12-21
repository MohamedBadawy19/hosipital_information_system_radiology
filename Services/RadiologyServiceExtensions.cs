using Microsoft.Extensions.DependencyInjection.Extensions;

namespace HospitalSystem.Services;

public static class RadiologyServiceExtensions
{
    public static IServiceCollection AddRadiologyServices(this IServiceCollection services)
    {
        services.AddScoped<IScanRequestService, ScanRequestService>();
        services.AddScoped<IPatientFileService, PatientFileService>();

        // TEMPORARY: remove when Member 5 registers the real IAuditService.
        services.TryAddScoped<IAuditService, TemporaryAuditService>();

        return services;
    }
}
