using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using VetClinicSystem.Data;
using VetClinicSystem.Models.Entities;
using VetClinicSystem.Models.ViewModels;
using VetClinicSystem.Services;

namespace VetClinicSystem.Controllers;

[Authorize]
public class PetsController : Controller
{
    private static readonly string[] AllowedExtensions = [".jpg", ".jpeg", ".png", ".webp"];
    private const long MaxPhotoSizeBytes = 2 * 1024 * 1024; // 2 MB

    private readonly IPetAndVaccinationService _petService;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IWebHostEnvironment _env;

    public PetsController(
        IPetAndVaccinationService petService,
        UserManager<ApplicationUser> userManager,
        IWebHostEnvironment env)
    {
        _petService = petService;
        _userManager = userManager;
        _env = env;
    }

    private string CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;
    private bool IsAdmin => User.IsInRole(RoleNames.Admin);
    private bool IsVet => User.IsInRole(RoleNames.Veterinarian);

    public async Task<IActionResult> Index()
    {
        var pets = await _petService.GetPetsForUserAsync(CurrentUserId, IsAdmin, IsVet);
        return View(pets);
    }

    public async Task<IActionResult> Details(int id)
    {
        var result = await _petService.GetPetByIdAuthorizedAsync(id, CurrentUserId, IsAdmin, IsVet);
        if (!result.Success)
            return result.StatusCode == 403 ? Forbid() : NotFound();

        return View(result.Data);
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        if (IsAdmin)
            await PopulateOwnersDropdownAsync();

        return View(new PetFormViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(PetFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            if (IsAdmin) await PopulateOwnersDropdownAsync(model.OwnerId);
            return View(model);
        }

        var (photoPath, photoError) = await SavePhotoAsync(model.PhotoFile);
        if (photoError is not null)
        {
            ModelState.AddModelError(nameof(model.PhotoFile), photoError);
            if (IsAdmin) await PopulateOwnersDropdownAsync(model.OwnerId);
            return View(model);
        }

        var pet = new Pet
        {
            Name = model.Name.Trim(),
            Species = model.Species.Trim(),
            Breed = model.Breed.Trim(),
            BirthDate = model.BirthDate,
            WeightKg = model.WeightKg,
            Gender = model.Gender,
            Notes = model.Notes?.Trim(),
            PhotoPath = photoPath,
            OwnerId = IsAdmin && !string.IsNullOrWhiteSpace(model.OwnerId) ? model.OwnerId : CurrentUserId
        };

        var result = await _petService.CreatePetAsync(pet, CurrentUserId, IsAdmin);
        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.Message);
            if (IsAdmin) await PopulateOwnersDropdownAsync(model.OwnerId);
            return View(model);
        }

        TempData["Success"] = result.Message;
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var result = await _petService.GetPetByIdAuthorizedAsync(id, CurrentUserId, IsAdmin, isVet: false);
        if (!result.Success || result.Data is null)
            return result.StatusCode == 403 ? Forbid() : NotFound();

        var pet = result.Data;
        var model = new PetFormViewModel
        {
            Id = pet.Id,
            Name = pet.Name,
            Species = pet.Species,
            Breed = pet.Breed,
            BirthDate = pet.BirthDate,
            WeightKg = pet.WeightKg,
            Gender = pet.Gender,
            ExistingPhotoPath = pet.PhotoPath,
            Notes = pet.Notes,
            OwnerId = pet.OwnerId
        };

        if (IsAdmin) await PopulateOwnersDropdownAsync(pet.OwnerId);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, PetFormViewModel model)
    {
        if (id != model.Id) return BadRequest();

        if (!ModelState.IsValid)
        {
            if (IsAdmin) await PopulateOwnersDropdownAsync(model.OwnerId);
            return View(model);
        }

        var (photoPath, photoError) = await SavePhotoAsync(model.PhotoFile);
        if (photoError is not null)
        {
            ModelState.AddModelError(nameof(model.PhotoFile), photoError);
            if (IsAdmin) await PopulateOwnersDropdownAsync(model.OwnerId);
            return View(model);
        }

        var updated = new Pet
        {
            Id = model.Id,
            Name = model.Name.Trim(),
            Species = model.Species.Trim(),
            Breed = model.Breed.Trim(),
            BirthDate = model.BirthDate,
            WeightKg = model.WeightKg,
            Gender = model.Gender,
            Notes = model.Notes?.Trim(),
            PhotoPath = photoPath,
            OwnerId = IsAdmin && !string.IsNullOrWhiteSpace(model.OwnerId) ? model.OwnerId : CurrentUserId
        };

        var result = await _petService.UpdatePetAsync(updated, CurrentUserId, IsAdmin);
        if (!result.Success)
        {
            if (result.StatusCode == 403) return Forbid();
            if (result.StatusCode == 404) return NotFound();
            ModelState.AddModelError(string.Empty, result.Message);
            if (IsAdmin) await PopulateOwnersDropdownAsync(model.OwnerId);
            return View(model);
        }

        TempData["Success"] = result.Message;
        return RedirectToAction(nameof(Details), new { id = model.Id });
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await _petService.GetPetByIdAuthorizedAsync(id, CurrentUserId, IsAdmin, isVet: false);
        if (!result.Success)
            return result.StatusCode == 403 ? Forbid() : NotFound();

        return View(result.Data);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var result = await _petService.DeletePetAsync(id, CurrentUserId, IsAdmin);
        if (!result.Success && result.StatusCode == 403)
            return Forbid();

        TempData[result.Success ? "Success" : "Error"] = result.Message;
        return RedirectToAction(nameof(Index));
    }

    private async Task<(string? Path, string? Error)> SavePhotoAsync(IFormFile? file)
    {
        if (file is null || file.Length == 0)
            return (null, null);

        if (file.Length > MaxPhotoSizeBytes)
            return (null, "Fotoğraf boyutu en fazla 2 MB olabilir.");

        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!AllowedExtensions.Contains(ext))
            return (null, "Yalnızca .jpg, .jpeg, .png veya .webp formatında fotoğraf yüklenebilir.");

        var uploadsDir = Path.Combine(_env.WebRootPath, "uploads", "pets");
        Directory.CreateDirectory(uploadsDir);

        var fileName = $"{Guid.NewGuid():N}{ext}";
        var fullPath = Path.Combine(uploadsDir, fileName);

        await using var stream = new FileStream(fullPath, FileMode.Create);
        await file.CopyToAsync(stream);

        return ($"/uploads/pets/{fileName}", null);
    }

    private async Task PopulateOwnersDropdownAsync(string? selectedOwnerId = null)
    {
        var users = _userManager.Users.OrderBy(u => u.FullName).ToList();
        ViewBag.OwnerList = new SelectList(
            users.Select(u => new { u.Id, Display = $"{u.FullName} ({u.Email})" }),
            "Id",
            "Display",
            selectedOwnerId);
    }
}
