
using HospitalSystem.Models;

namespace HospitalSystem.ViewModels;

public class DashboardViewModel
{
    // Appointment statistics
    public List<AppointmentStatusCountViewModel>
        AppointmentsByStatus { get; set; } = new();

    // Completed visits grouped by month
    public List<MonthlyVisitCountViewModel>
        CompletedVisitsByMonth { get; set; } = new();

    public int TotalAppointments =>
        AppointmentsByStatus.Sum(x => x.Count);

    public int TotalCompletedVisits =>
        CompletedVisitsByMonth.Sum(x => x.Count);
}

public class AppointmentStatusCountViewModel
{
    public AppointmentStatus Status { get; set; }

    public int Count { get; set; }

    public string StatusLabel => Status switch
    {
        AppointmentStatus.Booked => "Booked",
        AppointmentStatus.Completed => "Completed",
        AppointmentStatus.Cancelled => "Cancelled",
        _ => Status.ToString()
    };
}

public class MonthlyVisitCountViewModel
{
    public int Year { get; set; }

    public int Month { get; set; }

    public int Count { get; set; }

    public string MonthLabel =>
        new DateTime(Year, Month, 1).ToString("MMM yyyy");
}
