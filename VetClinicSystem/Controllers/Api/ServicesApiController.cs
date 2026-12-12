using Microsoft.AspNetCore.Mvc;
using VetClinicSystem.Models.DTOs;
using VetClinicSystem.Services;

namespace VetClinicSystem.Controllers.Api;

[ApiController]
[Route("api/services")]
public class ServicesApiController : ControllerBase
{
    private readonly IClinicManagementService _clinicService;

    public ServicesApiController(IClinicManagementService clinicService)
    {
        _clinicService = clinicService;
    }

    [HttpGet]
    [ProducesResponseType(typeof(List<ClinicServiceDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<ClinicServiceDto>>> GetAll(
        [FromQuery] int? clinicId = null,
        [FromQuery] string? category = null)
    {
        var services = await _clinicService.GetServiceDtosAsync(clinicId, category);
        return Ok(services);
    }
}
