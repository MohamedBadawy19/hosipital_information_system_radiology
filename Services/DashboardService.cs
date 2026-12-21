
using HospitalSystem.Data;
using HospitalSystem.Models;
using HospitalSystem.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace HospitalSystem.Services;

public class DashboardService : IDashboardService
{
    private readonly AppDbContext _context;

    public DashboardService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<DashboardViewModel> GetDashboardAsync()
    {
        // 1. Retrieve appointment counts grouped by status
        var appointmentGroups = await _context.Appointments
            .AsNoTracking()
            .GroupBy(a => a.Status)
            .Select(g => new
            {
                Status = g.Key,
                Count = g.Count()
            })
            .ToListAsync();

        // Convert grouped results into a dictionary
        var appointmentCounts = appointmentGroups
            .ToDictionary(x => x.Status, x => x.Count);

        // Include all defined statuses, even those with zero appointments
        var appointmentsByStatus = Enum
            .GetValues<AppointmentStatus>()
            .Select(status => new AppointmentStatusCountViewModel
            {
                Status = status,
                Count = appointmentCounts.GetValueOrDefault(status, 0)
            })
            .ToList();

        // 2. Retrieve visit counts grouped by year and month
        var visitsByMonth = await _context.Visits
            .AsNoTracking()
            .GroupBy(v => new
            {
                Year = v.VisitDate.Year,
                Month = v.VisitDate.Month
            })
            .Select(g => new MonthlyVisitCountViewModel
            {
                Year = g.Key.Year,
                Month = g.Key.Month,
                Count = g.Count()
            })
            .OrderBy(v => v.Year)
            .ThenBy(v => v.Month)
            .ToListAsync();

        // 3. Create the dashboard ViewModel
        return new DashboardViewModel
        {
            AppointmentsByStatus = appointmentsByStatus,
            CompletedVisitsByMonth = visitsByMonth
        };
    }
}
