using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using VetClinicSystem.Models;
using VetClinicSystem.Models.ViewModels;
using VetClinicSystem.Services;

namespace VetClinicSystem.Controllers;

public class HomeController : Controller
{
    private readonly IClinicManagementService _clinicService;
    private readonly IVeterinarianManagementService _vetService;

    public HomeController(
        IClinicManagementService clinicService,
        IVeterinarianManagementService vetService)
    {
        _clinicService = clinicService;
        _vetService = vetService;
    }

    public async Task<IActionResult> Index()
    {
        var clinics = await _clinicService.GetAllClinicsAsync(onlyActive: true);
        var services = await _clinicService.GetAllServicesAsync(onlyActive: true);
        var vets = await _vetService.GetAllVeterinariansAsync(onlyActive: true);

        var vm = new HomeViewModel
        {
            ClinicCount = clinics.Count,
            ServiceCount = services.Count,
            VeterinarianCount = vets.Count,
            Clinics = clinics,
            FeaturedServices = services.Take(6).ToList(),
            Veterinarians = vets.Take(6).ToList()
        };

        return View(vm);
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
