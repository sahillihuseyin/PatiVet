using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using VetClinicSystem.Data;
using VetClinicSystem.Models.DTOs;
using VetClinicSystem.Models.Enums;
using VetClinicSystem.Models.ViewModels;
using VetClinicSystem.Services;

namespace VetClinicSystem.Controllers;

[Authorize]
public class AppointmentsController : Controller
{
    private readonly IAppointmentManagementService _appointmentService;
    private readonly IPetAndVaccinationService _petService;
    private readonly IClinicManagementService _clinicService;
    private readonly IVeterinarianManagementService _vetService;

    public AppointmentsController(
        IAppointmentManagementService appointmentService,
        IPetAndVaccinationService petService,
        IClinicManagementService clinicService,
        IVeterinarianManagementService vetService)
    {
        _appointmentService = appointmentService;
        _petService = petService;
        _clinicService = clinicService;
        _vetService = vetService;
    }

    private string CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;
    private bool IsAdmin => User.IsInRole(RoleNames.Admin);
    private bool IsVet => User.IsInRole(RoleNames.Veterinarian);

    public async Task<IActionResult> Index(AppointmentStatus? status = null)
    {
        var appointments = await _appointmentService.GetAppointmentsForUserAsync(CurrentUserId, IsAdmin, IsVet, status);
        ViewBag.SelectedStatus = status;
        return View(appointments);
    }

    public async Task<IActionResult> Details(int id)
    {
        var result = await _appointmentService.GetByIdAuthorizedAsync(id, CurrentUserId, IsAdmin, IsVet);
        if (!result.Success)
            return result.StatusCode == 403 ? Forbid() : NotFound();

        return View(result.Data);
    }

    [HttpGet]
    public async Task<IActionResult> Create(int? petId = null, int? serviceId = null)
    {
        var pets = await _petService.GetPetsForUserAsync(CurrentUserId, IsAdmin, isVet: false);
        if (!IsAdmin && pets.Count == 0)
        {
            TempData["Error"] = "Randevu alabilmek için önce en az bir evcil hayvan kaydetmelisiniz.";
            return RedirectToAction("Create", "Pets");
        }

        var nextWorkday = DateOnly.FromDateTime(DateTime.Today.AddDays(1));
        while (nextWorkday.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
            nextWorkday = nextWorkday.AddDays(1);

        var model = new AppointmentFormViewModel
        {
            PetId = petId ?? pets.FirstOrDefault()?.Id ?? 0,
            ClinicServiceId = serviceId ?? 0,
            AppointmentDate = nextWorkday
        };

        await PopulateBookingLookupsAsync(model.PetId, model.ClinicServiceId, model.VeterinarianId);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(AppointmentFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            await PopulateBookingLookupsAsync(model.PetId, model.ClinicServiceId, model.VeterinarianId);
            return View(model);
        }

        var request = new CreateAppointmentRequestDto
        {
            PetId = model.PetId,
            ClinicServiceId = model.ClinicServiceId,
            VeterinarianId = model.VeterinarianId,
            AppointmentDate = model.AppointmentDate,
            StartTime = model.StartTime,
            OwnerNotes = model.OwnerNotes
        };

        var result = await _appointmentService.CreateAppointmentAsync(request, CurrentUserId, IsAdmin);
        if (!result.Success)
        {
            if (result.StatusCode == 403) return Forbid();
            ModelState.AddModelError(string.Empty, result.Message);
            await PopulateBookingLookupsAsync(model.PetId, model.ClinicServiceId, model.VeterinarianId);
            return View(model);
        }

        TempData["Success"] = result.Message;
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var result = await _appointmentService.GetByIdAuthorizedAsync(id, CurrentUserId, IsAdmin, isVet: false);
        if (!result.Success || result.Data is null)
            return result.StatusCode == 403 ? Forbid() : NotFound();

        var a = result.Data;
        var model = new AppointmentFormViewModel
        {
            Id = a.Id,
            PetId = a.PetId,
            ClinicServiceId = a.ClinicServiceId,
            VeterinarianId = a.VeterinarianId,
            AppointmentDate = a.AppointmentDate,
            StartTime = a.StartTime,
            OwnerNotes = a.OwnerNotes,
            Status = a.Status
        };

        await PopulateBookingLookupsAsync(model.PetId, model.ClinicServiceId, model.VeterinarianId);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, AppointmentFormViewModel model)
    {
        if (id != model.Id) return BadRequest();

        if (!ModelState.IsValid)
        {
            await PopulateBookingLookupsAsync(model.PetId, model.ClinicServiceId, model.VeterinarianId);
            return View(model);
        }

        var request = new CreateAppointmentRequestDto
        {
            PetId = model.PetId,
            ClinicServiceId = model.ClinicServiceId,
            VeterinarianId = model.VeterinarianId,
            AppointmentDate = model.AppointmentDate,
            StartTime = model.StartTime,
            OwnerNotes = model.OwnerNotes
        };

        var result = await _appointmentService.UpdateAppointmentAsync(id, request, CurrentUserId, IsAdmin);
        if (!result.Success)
        {
            if (result.StatusCode == 403) return Forbid();
            if (result.StatusCode == 404) return NotFound();
            ModelState.AddModelError(string.Empty, result.Message);
            await PopulateBookingLookupsAsync(model.PetId, model.ClinicServiceId, model.VeterinarianId);
            return View(model);
        }

        TempData["Success"] = result.Message;
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await _appointmentService.GetByIdAuthorizedAsync(id, CurrentUserId, IsAdmin, isVet: false);
        if (!result.Success)
            return result.StatusCode == 403 ? Forbid() : NotFound();

        return View(result.Data);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var result = await _appointmentService.DeleteAppointmentAsync(id, CurrentUserId, IsAdmin);
        if (!result.Success && result.StatusCode == 403) return Forbid();

        TempData[result.Success ? "Success" : "Error"] = result.Message;
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = $"{RoleNames.Admin},{RoleNames.Veterinarian}")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Approve(int id)
    {
        var result = await _appointmentService.ApproveAppointmentAsync(id, CurrentUserId, IsAdmin, IsVet);
        if (!result.Success && result.StatusCode == 403) return Forbid();

        TempData[result.Success ? "Success" : "Error"] = result.Message;
        return RedirectToAction(nameof(Details), new { id });
    }

    [Authorize(Roles = $"{RoleNames.Admin},{RoleNames.Veterinarian}")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reject(int id, string? rejectionReason)
    {
        var result = await _appointmentService.RejectAppointmentAsync(id, rejectionReason, CurrentUserId, IsAdmin, IsVet);
        if (!result.Success && result.StatusCode == 403) return Forbid();

        TempData[result.Success ? "Success" : "Error"] = result.Message;
        return RedirectToAction(nameof(Details), new { id });
    }

    [Authorize(Roles = $"{RoleNames.Admin},{RoleNames.Veterinarian}")]
    [HttpGet]
    public async Task<IActionResult> Complete(int id)
    {
        var result = await _appointmentService.GetByIdAuthorizedAsync(id, CurrentUserId, IsAdmin, IsVet);
        if (!result.Success || result.Data is null)
            return result.StatusCode == 403 ? Forbid() : NotFound();

        var a = result.Data;
        var vm = new CompleteAppointmentViewModel
        {
            AppointmentId = a.Id,
            PetName = a.Pet?.Name ?? "",
            ServiceName = a.ClinicService?.Name ?? "",
            AppointmentDate = a.AppointmentDate,
            StartTime = a.StartTime,
            ExaminationNote = a.ExaminationNote ?? ""
        };
        return View(vm);
    }

    [Authorize(Roles = $"{RoleNames.Admin},{RoleNames.Veterinarian}")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Complete(CompleteAppointmentViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var result = await _appointmentService.CompleteAppointmentAsync(model.AppointmentId, model.ExaminationNote, CurrentUserId, IsAdmin, IsVet);
        if (!result.Success)
        {
            if (result.StatusCode == 403) return Forbid();
            ModelState.AddModelError(string.Empty, result.Message);
            return View(model);
        }

        TempData["Success"] = result.Message;
        return RedirectToAction(nameof(Details), new { id = model.AppointmentId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id)
    {
        var result = await _appointmentService.CancelAppointmentAsync(id, CurrentUserId, IsAdmin);
        if (!result.Success && result.StatusCode == 403) return Forbid();

        TempData[result.Success ? "Success" : "Error"] = result.Message;
        return RedirectToAction(nameof(Details), new { id });
    }

    private async Task PopulateBookingLookupsAsync(int? selectedPetId = null, int? selectedServiceId = null, int? selectedVetId = null)
    {
        var pets = await _petService.GetPetsForUserAsync(CurrentUserId, IsAdmin, isVet: false);
        ViewBag.PetList = new SelectList(
            pets.Select(p => new { p.Id, Display = IsAdmin ? $"{p.Name} ({p.Species} - {p.Owner?.FullName})" : $"{p.Name} ({p.Species})" }),
            "Id",
            "Display",
            selectedPetId);

        var services = await _clinicService.GetAllServicesAsync(onlyActive: true);
        ViewBag.ServiceList = new SelectList(
            services.Select(s => new { s.Id, Display = $"{s.Name} — {s.Clinic?.Name} ({s.DurationMinutes} dk, {s.Price:N0} ₺)" }),
            "Id",
            "Display",
            selectedServiceId);

        var vets = await _vetService.GetAllVeterinariansAsync(onlyActive: true);
        ViewBag.VetList = new SelectList(
            vets.Select(v => new { v.Id, Display = $"{v.Title} {v.FullName} — {v.Clinic?.Name}" }),
            "Id",
            "Display",
            selectedVetId);
    }
}
