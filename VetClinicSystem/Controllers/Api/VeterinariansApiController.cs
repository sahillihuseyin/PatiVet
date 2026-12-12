using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using VetClinicSystem.Models.DTOs;
using VetClinicSystem.Services;

namespace VetClinicSystem.Controllers.Api;

[ApiController]
[Route("api/veterinarians")]
public class VeterinariansApiController : ControllerBase
{
    private readonly IVeterinarianManagementService _vetService;
    private readonly IAppointmentManagementService _appointmentService;

    public VeterinariansApiController(
        IVeterinarianManagementService vetService,
        IAppointmentManagementService appointmentService)
    {
        _vetService = vetService;
        _appointmentService = appointmentService;
    }

    /// <summary>
    /// Tüm aktif veteriner hekimleri LINQ filtreleme ile DTO olarak listeler.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(List<VeterinarianDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<VeterinarianDto>>> GetAll(
        [FromQuery] int? clinicId = null,
        [FromQuery] string? specialization = null,
        [FromQuery] int? serviceId = null)
    {
        var vets = await _vetService.GetVeterinarianDtosAsync(clinicId, specialization, serviceId);
        return Ok(vets);
    }

    /// <summary>
    /// Belirli bir tarihte, seçilen hizmet için uygun veteriner hekimleri ve boş saat aralıklarını getirir.
    /// </summary>
    [HttpGet("available")]
    [ProducesResponseType(typeof(List<AvailableVeterinarianSlotsDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetAvailable(
        [FromQuery] int serviceId,
        [FromQuery] string date,
        [FromQuery] int? veterinarianId = null)
    {
        if (serviceId <= 0)
            return BadRequest(new { message = "Geçerli bir serviceId parametresi gereklidir." });

        if (!DateOnly.TryParseExact(date, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsedDate))
            return BadRequest(new { message = "Tarih formatı YYYY-MM-DD olmalıdır (örn: 2026-12-03)." });

        var result = await _appointmentService.GetAvailableSlotsAsync(serviceId, parsedDate, veterinarianId);
        if (!result.Success)
            return StatusCode(result.StatusCode, new { message = result.Message });

        return Ok(result.Data);
    }
}
