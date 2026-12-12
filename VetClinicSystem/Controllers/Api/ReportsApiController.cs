using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetClinicSystem.Data;
using VetClinicSystem.Models.DTOs;
using VetClinicSystem.Services;

namespace VetClinicSystem.Controllers.Api;

[ApiController]
[Route("api/reports")]
[Authorize(Policy = "ApiOrMcpAuth", Roles = $"{RoleNames.Admin},{RoleNames.Veterinarian}")]
public class ReportsApiController : ControllerBase
{
    private readonly IReportService _reportService;

    public ReportsApiController(IReportService reportService)
    {
        _reportService = reportService;
    }

    /// <summary>
    /// Hizmet türüne göre randevu sayısı ve ciro raporu (LINQ GroupBy).
    /// </summary>
    [HttpGet("services")]
    [ProducesResponseType(typeof(ServiceRevenueReportDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetServiceRevenueReport(
        [FromQuery] string? startDate = null,
        [FromQuery] string? endDate = null,
        [FromQuery] int? clinicId = null)
    {
        DateOnly? parsedStart = null;
        DateOnly? parsedEnd = null;

        if (!string.IsNullOrWhiteSpace(startDate))
        {
            if (!DateOnly.TryParseExact(startDate, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var s))
                return BadRequest(new { message = "startDate YYYY-MM-DD formatında olmalıdır." });
            parsedStart = s;
        }

        if (!string.IsNullOrWhiteSpace(endDate))
        {
            if (!DateOnly.TryParseExact(endDate, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var e))
                return BadRequest(new { message = "endDate YYYY-MM-DD formatında olmalıdır." });
            parsedEnd = e;
        }

        if (parsedStart.HasValue && parsedEnd.HasValue && parsedEnd < parsedStart)
            return BadRequest(new { message = "Bitiş tarihi başlangıç tarihinden önce olamaz." });

        var report = await _reportService.GetServiceRevenueReportAsync(parsedStart, parsedEnd, clinicId);
        return Ok(report);
    }

    [HttpGet("summary")]
    [ProducesResponseType(typeof(DashboardSummaryDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<DashboardSummaryDto>> GetSummary()
    {
        var summary = await _reportService.GetDashboardSummaryAsync();
        return Ok(summary);
    }
}
