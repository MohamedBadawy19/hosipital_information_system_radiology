using HospitalSystem.Data;
using Microsoft.EntityFrameworkCore;
using HospitalSystem.Security;
using HospitalSystem.Services;
using HospitalSystem;
using HospitalSystem.Models;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();
builder.Services.AddDataProtection();


var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
if (string.IsNullOrWhiteSpace(connectionString))
    connectionString = "Host=localhost;Database=hospital_system;Username=postgres";

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(connectionString));


builder.Services.AddScoped<IPatientService, PatientService>();
builder.Services.AddScoped<IPhotoStorageService, PhotoStorageService>();
builder.Services.AddScoped<IVisitService, VisitService>();
builder.Services.AddScoped<IDashboardService, DashboardService>();
builder.Services.AddAppointmentServices(builder.Configuration);
builder.Services.AddScoped<
    IGoogleCalendarCredentialStore,
    GoogleCalendarCredentialStore>();
builder.Services.AddHttpClient();

builder.Services.AddDataProtection();


//  authentication, authorization policies, account services
builder.Services.AddAccountServices();

builder.Services.AddHospitalPortalServices();
builder.Services.AddRadiologyServices();
var app = builder.Build();


app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

if (app.Environment.IsDevelopment())
{
    using var scope = app.Services.CreateScope();
    var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await DbSeeder.SeedAsync(dbContext);
}

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");


app.Run();
