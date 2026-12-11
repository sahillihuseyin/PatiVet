using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using VetClinicSystem.Data;
using VetClinicSystem.Models.Entities;
using VetClinicSystem.Services;

namespace VetClinicSystem.Controllers;

[Authorize]
public class VaccinationsController : Controller
{
    private readonly IPetAndVaccinationService _petService;
    private readonly IVeterinarianManagementService _vetService;

    public VaccinationsController(
        IPetAndVaccinationService petService,
        IVeterinarianManagementService vetService)
    {
        _petService = petService;
        _vetService = vetService;
    }

    private string CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;
    private bool IsAdmin => User.IsInRole(RoleNames.Admin);
    private bool IsVet => User.IsInRole(RoleNames.Veterinarian);

    public async Task<IActionResult> Index(int? petId = null)
    {
        if (petId.HasValue)
        {
            var petCheck = await _petService.GetPetByIdAuthorizedAsync(petId.Value, CurrentUserId, IsAdmin, IsVet);
            if (!petCheck.Success)
                return petCheck.StatusCode == 403 ? Forbid() : NotFound();
        }

        var records = await _petService.GetVaccinationsForUserAsync(CurrentUserId, IsAdmin, IsVet, petId);
        var pets = await _petService.GetPetsForUserAsync(CurrentUserId, IsAdmin, IsVet);
        ViewBag.Pets = pets;
        ViewBag.SelectedPetId = petId;
        return View(records);
    }

    [HttpGet]
    public async Task<IActionResult> Create(int? petId = null)
    {
        await PopulateLookupsAsync(petId);
        var model = new VaccinationRecord
        {
            PetId = petId ?? 0,
            AdministeredDate = DateOnly.FromDateTime(DateTime.Today),
            NextDueDate = DateOnly.FromDateTime(DateTime.Today.AddMonths(12))
        };
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(VaccinationRecord record)
    {
        if (!ModelState.IsValid)
        {
            await PopulateLookupsAsync(record.PetId, record.VeterinarianId);
            return View(record);
        }

        var result = await _petService.CreateVaccinationAsync(record, CurrentUserId, IsAdmin, IsVet);
        if (!result.Success)
        {
            if (result.StatusCode == 403) return Forbid();
            ModelState.AddModelError(string.Empty, result.Message);
            await PopulateLookupsAsync(record.PetId, record.VeterinarianId);
            return View(record);
        }

        TempData["Success"] = result.Message;
        return RedirectToAction(nameof(Index), new { petId = record.PetId });
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var result = await _petService.GetVaccinationByIdAuthorizedAsync(id, CurrentUserId, IsAdmin, IsVet);
        if (!result.Success)
            return result.StatusCode == 403 ? Forbid() : NotFound();

        await PopulateLookupsAsync(result.Data!.PetId, result.Data.VeterinarianId);
        return View(result.Data);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, VaccinationRecord record)
    {
        if (id != record.Id) return BadRequest();

        if (!ModelState.IsValid)
        {
            await PopulateLookupsAsync(record.PetId, record.VeterinarianId);
            return View(record);
        }

        var result = await _petService.UpdateVaccinationAsync(record, CurrentUserId, IsAdmin, IsVet);
        if (!result.Success)
        {
            if (result.StatusCode == 403) return Forbid();
            if (result.StatusCode == 404) return NotFound();
            ModelState.AddModelError(string.Empty, result.Message);
            await PopulateLookupsAsync(record.PetId, record.VeterinarianId);
            return View(record);
        }

        TempData["Success"] = result.Message;
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await _petService.GetVaccinationByIdAuthorizedAsync(id, CurrentUserId, IsAdmin, IsVet);
        if (!result.Success)
            return result.StatusCode == 403 ? Forbid() : NotFound();

        return View(result.Data);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var result = await _petService.DeleteVaccinationAsync(id, CurrentUserId, IsAdmin, IsVet);
        if (!result.Success && result.StatusCode == 403)
            return Forbid();

        TempData[result.Success ? "Success" : "Error"] = result.Message;
        return RedirectToAction(nameof(Index));
    }

    private async Task PopulateLookupsAsync(int? selectedPetId = null, int? selectedVetId = null)
    {
        var pets = await _petService.GetPetsForUserAsync(CurrentUserId, IsAdmin, IsVet);
        ViewBag.PetList = new SelectList(
            pets.Select(p => new { p.Id, Display = $"{p.Name} ({p.Species} - {p.Owner?.FullName})" }),
            "Id",
            "Display",
            selectedPetId);

        var vets = await _vetService.GetAllVeterinariansAsync(onlyActive: true);
        ViewBag.VetList = new SelectList(
            vets.Select(v => new { v.Id, Display = $"{v.Title} {v.FullName} ({v.Clinic?.Name})" }),
            "Id",
            "Display",
            selectedVetId);
    }
}
