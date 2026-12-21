using HospitalSystem.Data;
using Microsoft.EntityFrameworkCore;
using HospitalSystem.Security;
using HospitalSystem.Services;
using HospitalSystem;
using HospitalSystem.Models;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();
builder.Services.AddHealthChecks().AddCheck<DatabaseHealthCheck>("database");


var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
if (string.IsNullOrWhiteSpace(connectionString))
    connectionString = "Host=localhost;Database=hospital_system;Username=postgres";

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(connectionString));


builder.Services.AddScoped<IPatientService, PatientService>();
builder.Services.AddScoped<IPhotoStorageService, PhotoStorageService>();
builder.Services.AddScoped<IVisitService, VisitService>();
if (builder.Configuration["Calendar:Provider"] == "Google")
    builder.Services.AddHttpClient<ICalendarService, GoogleCalendarService>(client => client.Timeout = TimeSpan.FromSeconds(5));
else
    builder.Services.AddSingleton<ICalendarService, FakeCalendarService>();
builder.Services.AddScoped<IAppointmentService, AppointmentService>();
builder.Services.AddScoped<IScanRequestService, ScanRequestService>();
builder.Services.AddScoped<IFileStorageService, FileStorageService>();
builder.Services.AddScoped<IPatientFileService, PatientFileService>();



//  authentication, authorization policies, account services
builder.Services.AddAccountServices();

builder.Services.AddHospitalPortalServices();
var app = builder.Build();

app.UseExceptionHandler("/Home/Error");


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
app.MapHealthChecks("/health");


app.Run();
