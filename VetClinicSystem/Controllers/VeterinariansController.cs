using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using VetClinicSystem.Data;
using VetClinicSystem.Models.ViewModels;
using VetClinicSystem.Services;

namespace VetClinicSystem.Controllers;

public class VeterinariansController : Controller
{
    private readonly IVeterinarianManagementService _vetService;
    private readonly IClinicManagementService _clinicService;

    public VeterinariansController(
        IVeterinarianManagementService vetService,
        IClinicManagementService clinicService)
    {
        _vetService = vetService;
        _clinicService = clinicService;
    }

    public async Task<IActionResult> Index(int? clinicId = null)
    {
        var onlyActive = !User.IsInRole(RoleNames.Admin);
        var vets = await _vetService.GetAllVeterinariansAsync(clinicId, onlyActive);
        ViewBag.Clinics = await _clinicService.GetAllClinicsAsync(onlyActive);
        ViewBag.SelectedClinicId = clinicId;
        return View(vets);
    }

    public async Task<IActionResult> Details(int id)
    {
        var vet = await _vetService.GetByIdAsync(id);
        if (vet is null) return NotFound();
        return View(vet);
    }

    [Authorize(Roles = RoleNames.Admin)]
    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var model = new VeterinarianFormViewModel
        {
            Availabilities = BuildDefaultAvailabilities()
        };

        await PopulateFormLookupsAsync();
        return View(model);
    }

    [Authorize(Roles = RoleNames.Admin)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(VeterinarianFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            EnsureDayNames(model.Availabilities);
            await PopulateFormLookupsAsync(model.ClinicId, model.UserId);
            return View(model);
        }

        var result = await _vetService.CreateAsync(model);
        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.Message);
            EnsureDayNames(model.Availabilities);
            await PopulateFormLookupsAsync(model.ClinicId, model.UserId);
            return View(model);
        }

        TempData["Success"] = result.Message;
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = RoleNames.Admin)]
    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var vet = await _vetService.GetByIdAsync(id);
        if (vet is null) return NotFound();

        var avails = TurkishHelper.OrderedWeekDays.Select(day =>
        {
            var existing = vet.Availabilities.FirstOrDefault(a => a.DayOfWeek == day);
            return new AvailabilityInputItem
            {
                DayOfWeek = day,
                DayName = TurkishHelper.GetDayName(day),
                IsAvailable = existing?.IsAvailable ?? false,
                StartTime = existing?.StartTime ?? new TimeSpan(9, 0, 0),
                EndTime = existing?.EndTime ?? new TimeSpan(17, 0, 0)
            };
        }).ToList();

        var model = new VeterinarianFormViewModel
        {
            Id = vet.Id,
            UserId = vet.UserId,
            ClinicId = vet.ClinicId,
            Title = vet.Title,
            FullName = vet.FullName,
            Specializations = vet.Specializations,
            LicenseNumber = vet.LicenseNumber,
            Biography = vet.Biography,
            IsActive = vet.IsActive,
            SelectedServiceIds = vet.VeterinarianServices.Select(vs => vs.ClinicServiceId).ToList(),
            Availabilities = avails
        };

        await PopulateFormLookupsAsync(vet.ClinicId, vet.UserId);
        return View(model);
    }

    [Authorize(Roles = RoleNames.Admin)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, VeterinarianFormViewModel model)
    {
        if (id != model.Id) return BadRequest();

        if (!ModelState.IsValid)
        {
            EnsureDayNames(model.Availabilities);
            await PopulateFormLookupsAsync(model.ClinicId, model.UserId);
            return View(model);
        }

        var result = await _vetService.UpdateAsync(model);
        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.Message);
            EnsureDayNames(model.Availabilities);
            await PopulateFormLookupsAsync(model.ClinicId, model.UserId);
            return View(model);
        }

        TempData["Success"] = result.Message;
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = RoleNames.Admin)]
    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var vet = await _vetService.GetByIdAsync(id);
        if (vet is null) return NotFound();
        return View(vet);
    }

    [Authorize(Roles = RoleNames.Admin)]
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var result = await _vetService.DeleteAsync(id);
        TempData[result.Success ? "Success" : "Error"] = result.Message;
        return RedirectToAction(nameof(Index));
    }

    private async Task PopulateFormLookupsAsync(int? selectedClinicId = null, string? currentUserId = null)
    {
        var clinics = await _clinicService.GetAllClinicsAsync();
        ViewBag.ClinicList = new SelectList(clinics, "Id", "Name", selectedClinicId);

        var allServices = await _clinicService.GetAllServicesAsync();
        ViewBag.AllServices = allServices;

        var vetUsers = await _vetService.GetUnassignedVetUsersAsync(currentUserId);
        ViewBag.VetUserList = new SelectList(
            vetUsers.Select(u => new { u.Id, Display = $"{u.FullName} ({u.Email})" }),
            "Id",
            "Display",
            currentUserId);
    }

    private static List<AvailabilityInputItem> BuildDefaultAvailabilities()
    {
        return TurkishHelper.OrderedWeekDays.Select(day => new AvailabilityInputItem
        {
            DayOfWeek = day,
            DayName = TurkishHelper.GetDayName(day),
            IsAvailable = day is not (DayOfWeek.Saturday or DayOfWeek.Sunday),
            StartTime = new TimeSpan(9, 0, 0),
            EndTime = new TimeSpan(17, 0, 0)
        }).ToList();
    }

    private static void EnsureDayNames(List<AvailabilityInputItem> availabilities)
    {
        foreach (var item in availabilities)
            item.DayName = TurkishHelper.GetDayName(item.DayOfWeek);
    }
}
