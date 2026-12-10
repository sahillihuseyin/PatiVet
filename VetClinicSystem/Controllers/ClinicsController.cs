using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetClinicSystem.Data;
using VetClinicSystem.Models.Entities;
using VetClinicSystem.Services;

namespace VetClinicSystem.Controllers;

public class ClinicsController : Controller
{
    private readonly IClinicManagementService _clinicService;

    public ClinicsController(IClinicManagementService clinicService)
    {
        _clinicService = clinicService;
    }

    public async Task<IActionResult> Index()
    {
        var onlyActive = !User.IsInRole(RoleNames.Admin);
        var clinics = await _clinicService.GetAllClinicsAsync(onlyActive);
        return View(clinics);
    }

    public async Task<IActionResult> Details(int id)
    {
        var clinic = await _clinicService.GetClinicByIdAsync(id);
        if (clinic is null) return NotFound();
        return View(clinic);
    }

    [Authorize(Roles = RoleNames.Admin)]
    [HttpGet]
    public IActionResult Create()
    {
        return View(new Clinic());
    }

    [Authorize(Roles = RoleNames.Admin)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Clinic clinic)
    {
        if (!ModelState.IsValid)
            return View(clinic);

        var result = await _clinicService.CreateClinicAsync(clinic);
        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.Message);
            return View(clinic);
        }

        TempData["Success"] = result.Message;
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = RoleNames.Admin)]
    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var clinic = await _clinicService.GetClinicByIdAsync(id);
        if (clinic is null) return NotFound();
        return View(clinic);
    }

    [Authorize(Roles = RoleNames.Admin)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Clinic clinic)
    {
        if (id != clinic.Id) return BadRequest();
        if (!ModelState.IsValid) return View(clinic);

        var result = await _clinicService.UpdateClinicAsync(clinic);
        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.Message);
            return View(clinic);
        }

        TempData["Success"] = result.Message;
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = RoleNames.Admin)]
    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var clinic = await _clinicService.GetClinicByIdAsync(id);
        if (clinic is null) return NotFound();
        return View(clinic);
    }

    [Authorize(Roles = RoleNames.Admin)]
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var result = await _clinicService.DeleteClinicAsync(id);
        TempData[result.Success ? "Success" : "Error"] = result.Message;
        return RedirectToAction(nameof(Index));
    }
}
