namespace HospitalSystem.Services;

public static class AppointmentServiceCollectionExtensions
{
    public static IServiceCollection AddAppointmentServices(this IServiceCollection services, IConfiguration configuration)
    {
        if (string.Equals(configuration["Calendar:Provider"], "Google", StringComparison.OrdinalIgnoreCase))
        {
            services.AddHttpClient("GoogleOAuth", client => client.Timeout = TimeSpan.FromSeconds(10));
            services.AddScoped<IGoogleCalendarCredentialStore, GoogleCalendarCredentialStore>();
            services.AddScoped<IGoogleCalendarAccessTokenProvider, GoogleCalendarAccessTokenProvider>();
            services.AddHttpClient<ICalendarService, GoogleCalendarService>(client => client.Timeout = TimeSpan.FromSeconds(5));
        }
        else
            services.AddSingleton<ICalendarService, FakeCalendarService>();

        services.AddScoped<IAppointmentService, AppointmentService>();
        return services;
    }
}
