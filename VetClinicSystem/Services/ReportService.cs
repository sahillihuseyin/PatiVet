using Microsoft.EntityFrameworkCore;
using VetClinicSystem.Data;
using VetClinicSystem.Models.DTOs;
using VetClinicSystem.Models.Enums;

namespace VetClinicSystem.Services;

public interface IReportService
{
    Task<ServiceRevenueReportDto> GetServiceRevenueReportAsync(DateOnly? startDate = null, DateOnly? endDate = null, int? clinicId = null);
    Task<DashboardSummaryDto> GetDashboardSummaryAsync();
}

public class ReportService : IReportService
{
    private readonly ApplicationDbContext _context;

    public ReportService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<ServiceRevenueReportDto> GetServiceRevenueReportAsync(DateOnly? startDate = null, DateOnly? endDate = null, int? clinicId = null)
    {
        var query = _context.Appointments
            .Include(a => a.ClinicService).ThenInclude(s => s!.Clinic)
            .AsQueryable();

        if (startDate.HasValue)
            query = query.Where(a => a.AppointmentDate >= startDate.Value);

        if (endDate.HasValue)
            query = query.Where(a => a.AppointmentDate <= endDate.Value);

        if (clinicId.HasValue)
            query = query.Where(a => a.ClinicService != null && a.ClinicService.ClinicId == clinicId.Value);

        var rawItems = await query
            .GroupBy(a => new
            {
                a.ClinicServiceId,
                ServiceName = a.ClinicService!.Name,
                a.ClinicService.Category,
                ClinicName = a.ClinicService.Clinic!.Name
            })
            .Select(g => new
            {
                ServiceId = g.Key.ClinicServiceId,
                g.Key.ServiceName,
                g.Key.Category,
                g.Key.ClinicName,
                TotalAppointments = g.Count(),
                CompletedAppointments = g.Sum(x => x.Status == AppointmentStatus.Completed ? 1 : 0),
                ApprovedAppointments = g.Sum(x => x.Status == AppointmentStatus.Approved ? 1 : 0),
                PendingAppointments = g.Sum(x => x.Status == AppointmentStatus.Pending ? 1 : 0),
                ConfirmedRevenue = g.Sum(x => x.Status == AppointmentStatus.Completed || x.Status == AppointmentStatus.Approved ? x.Price : 0m),
                TotalScheduledRevenue = g.Sum(x => x.Status != AppointmentStatus.Rejected && x.Status != AppointmentStatus.Cancelled ? x.Price : 0m)
            })
            .OrderByDescending(i => i.ConfirmedRevenue)
            .ThenByDescending(i => i.TotalAppointments)
            .ToListAsync();

        var items = rawItems.Select(i => new ServiceRevenueReportItemDto(
            i.ServiceId,
            i.ServiceName,
            i.Category,
            i.ClinicName,
            i.TotalAppointments,
            i.CompletedAppointments,
            i.ApprovedAppointments,
            i.PendingAppointments,
            i.ConfirmedRevenue,
            i.TotalScheduledRevenue)).ToList();

        return new ServiceRevenueReportDto(
            startDate,
            endDate,
            items.Sum(i => i.TotalAppointments),
            items.Sum(i => i.ConfirmedRevenue),
            items);
    }

    public async Task<DashboardSummaryDto> GetDashboardSummaryAsync()
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        var in30Days = today.AddDays(30);

        var clinicCount = await _context.Clinics.CountAsync(c => c.IsActive);
        var serviceCount = await _context.ClinicServices.CountAsync(s => s.IsActive);
        var vetCount = await _context.Veterinarians.CountAsync(v => v.IsActive);
        var petCount = await _context.Pets.CountAsync();
        var totalAppointments = await _context.Appointments.CountAsync();
        var pendingAppointments = await _context.Appointments.CountAsync(a => a.Status == AppointmentStatus.Pending);
        var approvedAppointments = await _context.Appointments.CountAsync(a => a.Status == AppointmentStatus.Approved);
        var completedAppointments = await _context.Appointments.CountAsync(a => a.Status == AppointmentStatus.Completed);
        var totalRevenue = await _context.Appointments
            .Where(a => a.Status == AppointmentStatus.Completed || a.Status == AppointmentStatus.Approved)
            .SumAsync(a => (decimal?)a.Price) ?? 0m;
        var upcomingVaccinations = await _context.VaccinationRecords
            .CountAsync(v => v.NextDueDate != null && v.NextDueDate >= today && v.NextDueDate <= in30Days);

        return new DashboardSummaryDto(
            clinicCount,
            serviceCount,
            vetCount,
            petCount,
            totalAppointments,
            pendingAppointments,
            approvedAppointments,
            completedAppointments,
            totalRevenue,
            upcomingVaccinations);
    }
}
