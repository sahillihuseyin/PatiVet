using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetClinicSystem.Data;
using VetClinicSystem.Models.DTOs;
using VetClinicSystem.Services;

namespace VetClinicSystem.Controllers.Api;

[ApiController]
[Route("api/pets")]
[Authorize(Policy = "ApiOrMcpAuth")]
public class PetsApiController : ControllerBase
{
    private readonly IPetAndVaccinationService _petService;

    public PetsApiController(IPetAndVaccinationService petService)
    {
        _petService = petService;
    }

    private string CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;
    private bool IsAdmin => User.IsInRole(RoleNames.Admin);
    private bool IsVet => User.IsInRole(RoleNames.Veterinarian);

    [HttpGet]
    [ProducesResponseType(typeof(List<PetSummaryDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<PetSummaryDto>>> GetMyPets()
    {
        var pets = await _petService.GetPetDtosForUserAsync(CurrentUserId, IsAdmin, IsVet);
        return Ok(pets);
    }

    /// <summary>
    /// Bir evcil hayvanın aşı geçmişini ve yaklaşan aşılarını DTO olarak döner.
    /// IDOR korumalıdır: Üye yalnızca kendi evcil hayvanının aşı geçmişini görebilir.
    /// </summary>
    [HttpGet("{petId:int}/vaccinations")]
    [ProducesResponseType(typeof(PetVaccinationScheduleDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetVaccinations(int petId)
    {
        var result = await _petService.GetVaccinationScheduleByPetIdAsync(petId, CurrentUserId, IsAdmin, IsVet);
        if (!result.Success)
            return StatusCode(result.StatusCode, new { message = result.Message });

        return Ok(result.Data);
    }
}
