using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetClinicSystem.Data;
using VetClinicSystem.Models.DTOs;
using VetClinicSystem.Services;

namespace VetClinicSystem.Controllers.Api;

[ApiController]
[Route("api/appointments")]
[Authorize(Policy = "ApiOrMcpAuth")]
public class AppointmentsApiController : ControllerBase
{
    private readonly IAppointmentManagementService _appointmentService;

    public AppointmentsApiController(IAppointmentManagementService appointmentService)
    {
        _appointmentService = appointmentService;
    }

    private string CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;
    private bool IsAdmin => User.IsInRole(RoleNames.Admin);
    private bool IsVet => User.IsInRole(RoleNames.Veterinarian);

    [HttpGet]
    [ProducesResponseType(typeof(List<AppointmentDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<AppointmentDto>>> GetMyAppointments()
    {
        var appointments = await _appointmentService.GetAppointmentDtosForUserAsync(CurrentUserId, IsAdmin, IsVet);
        return Ok(appointments);
    }

    [HttpPost]
    [ProducesResponseType(typeof(AppointmentDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create([FromBody] CreateAppointmentRequestDto request)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var result = await _appointmentService.CreateAppointmentAsync(request, CurrentUserId, IsAdmin);
        if (!result.Success)
            return StatusCode(result.StatusCode, new { message = result.Message });

        return CreatedAtAction(nameof(GetMyAppointments), new { id = result.Data!.Id }, result.Data);
    }
}
