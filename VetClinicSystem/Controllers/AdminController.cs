using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetClinicSystem.Data;
using VetClinicSystem.Models.Enums;
using VetClinicSystem.Services;

namespace VetClinicSystem.Controllers;

[Authorize(Roles = $"{RoleNames.Admin},{RoleNames.Veterinarian}")]
public class AdminController : Controller
{
    private readonly IReportService _reportService;
    private readonly IAppointmentManagementService _appointmentService;
    private readonly IClinicManagementService _clinicService;

    public AdminController(
        IReportService reportService,
        IAppointmentManagementService appointmentService,
        IClinicManagementService clinicService)
    {
        _reportService = reportService;
        _appointmentService = appointmentService;
        _clinicService = clinicService;
    }

    [Authorize(Roles = RoleNames.Admin)]
    public async Task<IActionResult> Index()
    {
        var summary = await _reportService.GetDashboardSummaryAsync();
        var pendingAppointments = await _appointmentService.GetAppointmentsForUserAsync(
            userId: string.Empty,
            isAdmin: true,
            isVet: false,
            statusFilter: AppointmentStatus.Pending);

        ViewBag.PendingAppointments = pendingAppointments.Take(8).ToList();
        return View(summary);
    }

    public async Task<IActionResult> Reports()
    {
        ViewBag.Clinics = await _clinicService.GetAllClinicsAsync();
        return View();
    }
}
