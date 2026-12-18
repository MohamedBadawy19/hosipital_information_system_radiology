using System.Security.Claims;
using HospitalSystem.Data;
using HospitalSystem.Models;
using HospitalSystem.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;

namespace HospitalSystem.Security;

public static class AccountServiceCollectionExtensions
{
    public static IServiceCollection AddAccountServices(this IServiceCollection services)
    {
        services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
            .AddCookie(options =>
            {
                options.LoginPath = "/Account/Login";
                options.AccessDeniedPath = "/Account/AccessDenied";
                options.ExpireTimeSpan = TimeSpan.FromMinutes(30);
                options.SlidingExpiration = true;
                options.Cookie.HttpOnly = true;
                options.Cookie.SameSite = SameSiteMode.Lax;
                options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;

                options.Events.OnValidatePrincipal = async context =>
                {
                    var idText = context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
                    var valid = false;

                    if (int.TryParse(idText, out var userId))
                    {
                        var db = context.HttpContext.RequestServices.GetRequiredService<AppDbContext>();
                        valid = await db.Users.AsNoTracking()
                            .AnyAsync(u => u.UserId == userId && u.IsActive);
                    }

                    if (!valid)
                    {
                        context.RejectPrincipal();
                        await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                    }
                };
            });

        services.AddAuthorization(options =>
        {
            options.AddPolicy(Policies.AdminOnly, p => p.RequireRole(nameof(UserRole.Admin)));
            options.AddPolicy(Policies.StaffOrAdmin, p => p.RequireRole(nameof(UserRole.Staff), nameof(UserRole.Admin)));
            options.AddPolicy(Policies.DoctorOnly, p => p.RequireRole(nameof(UserRole.Doctor)));
            options.AddPolicy(Policies.ClinicalUsers, p => p.RequireRole(
                nameof(UserRole.Staff), nameof(UserRole.Doctor), nameof(UserRole.Admin)));
            options.AddPolicy(Policies.PatientOnly, p => p.RequireRole(nameof(UserRole.Patient)));
        });

        services.AddScoped<IAccountService, AccountService>();
        services.AddScoped<IUserAdminService, UserAdminService>();

        return services;
    }
}