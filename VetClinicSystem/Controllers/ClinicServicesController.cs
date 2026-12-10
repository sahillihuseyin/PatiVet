using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using VetClinicSystem.Data;
using VetClinicSystem.Models.Entities;
using VetClinicSystem.Services;

namespace VetClinicSystem.Controllers;

public class ClinicServicesController : Controller
{
    private readonly IClinicManagementService _clinicService;

    public ClinicServicesController(IClinicManagementService clinicService)
    {
        _clinicService = clinicService;
    }

    public async Task<IActionResult> Index(int? clinicId = null)
    {
        var onlyActive = !User.IsInRole(RoleNames.Admin);
        var services = await _clinicService.GetAllServicesAsync(clinicId, onlyActive);
        ViewBag.Clinics = await _clinicService.GetAllClinicsAsync(onlyActive);
        ViewBag.SelectedClinicId = clinicId;
        return View(services);
    }

    public async Task<IActionResult> Details(int id)
    {
        var service = await _clinicService.GetServiceByIdAsync(id);
        if (service is null) return NotFound();
        return View(service);
    }

    [Authorize(Roles = RoleNames.Admin)]
    [HttpGet]
    public async Task<IActionResult> Create()
    {
        await PopulateClinicsDropdownAsync();
        return View(new ClinicService());
    }

    [Authorize(Roles = RoleNames.Admin)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ClinicService service)
    {
        if (!ModelState.IsValid)
        {
            await PopulateClinicsDropdownAsync(service.ClinicId);
            return View(service);
        }

        var result = await _clinicService.CreateServiceAsync(service);
        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.Message);
            await PopulateClinicsDropdownAsync(service.ClinicId);
            return View(service);
        }

        TempData["Success"] = result.Message;
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = RoleNames.Admin)]
    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var service = await _clinicService.GetServiceByIdAsync(id);
        if (service is null) return NotFound();
        await PopulateClinicsDropdownAsync(service.ClinicId);
        return View(service);
    }

    [Authorize(Roles = RoleNames.Admin)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, ClinicService service)
    {
        if (id != service.Id) return BadRequest();
        if (!ModelState.IsValid)
        {
            await PopulateClinicsDropdownAsync(service.ClinicId);
            return View(service);
        }

        var result = await _clinicService.UpdateServiceAsync(service);
        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.Message);
            await PopulateClinicsDropdownAsync(service.ClinicId);
            return View(service);
        }

        TempData["Success"] = result.Message;
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = RoleNames.Admin)]
    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var service = await _clinicService.GetServiceByIdAsync(id);
        if (service is null) return NotFound();
        return View(service);
    }

    [Authorize(Roles = RoleNames.Admin)]
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var result = await _clinicService.DeleteServiceAsync(id);
        TempData[result.Success ? "Success" : "Error"] = result.Message;
        return RedirectToAction(nameof(Index));
    }

    private async Task PopulateClinicsDropdownAsync(int? selectedId = null)
    {
        var clinics = await _clinicService.GetAllClinicsAsync();
        ViewBag.ClinicList = new SelectList(clinics, "Id", "Name", selectedId);
    }
}
