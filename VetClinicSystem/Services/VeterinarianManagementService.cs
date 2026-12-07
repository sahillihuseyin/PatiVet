using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetClinicSystem.Data;
using VetClinicSystem.Models.DTOs;
using VetClinicSystem.Models.Entities;
using VetClinicSystem.Models.ViewModels;

namespace VetClinicSystem.Services;

public interface IVeterinarianManagementService
{
    Task<List<Veterinarian>> GetAllVeterinariansAsync(int? clinicId = null, bool onlyActive = false);
    Task<List<VeterinarianDto>> GetVeterinarianDtosAsync(int? clinicId = null, string? specialization = null, int? serviceId = null);
    Task<Veterinarian?> GetByIdAsync(int id);
    Task<Veterinarian?> GetByUserIdAsync(string userId);
    Task<ServiceResult<Veterinarian>> CreateAsync(VeterinarianFormViewModel model);
    Task<ServiceResult<Veterinarian>> UpdateAsync(VeterinarianFormViewModel model);
    Task<ServiceResult<bool>> DeleteAsync(int id);
    Task<List<ApplicationUser>> GetUnassignedVetUsersAsync(string? includeUserId = null);
}

public class VeterinarianManagementService : IVeterinarianManagementService
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public VeterinarianManagementService(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    public async Task<List<Veterinarian>> GetAllVeterinariansAsync(int? clinicId = null, bool onlyActive = false)
    {
        var query = _context.Veterinarians
            .Include(v => v.Clinic)
            .Include(v => v.User)
            .Include(v => v.VeterinarianServices).ThenInclude(vs => vs.ClinicService)
            .Include(v => v.Availabilities)
            .AsQueryable();

        if (clinicId.HasValue)
            query = query.Where(v => v.ClinicId == clinicId.Value);

        if (onlyActive)
            query = query.Where(v => v.IsActive && v.Clinic != null && v.Clinic.IsActive);

        return await query.OrderBy(v => v.FullName).ToListAsync();
    }

    public async Task<List<VeterinarianDto>> GetVeterinarianDtosAsync(int? clinicId = null, string? specialization = null, int? serviceId = null)
    {
        var query = _context.Veterinarians
            .Include(v => v.Clinic)
            .Include(v => v.VeterinarianServices).ThenInclude(vs => vs.ClinicService)
            .Include(v => v.Availabilities)
            .Where(v => v.IsActive && v.Clinic != null && v.Clinic.IsActive)
            .AsQueryable();

        if (clinicId.HasValue)
            query = query.Where(v => v.ClinicId == clinicId.Value);

        if (!string.IsNullOrWhiteSpace(specialization))
            query = query.Where(v => v.Specializations.Contains(specialization.Trim()));

        if (serviceId.HasValue)
            query = query.Where(v => v.VeterinarianServices.Any(vs => vs.ClinicServiceId == serviceId.Value));

        var vets = await query.OrderBy(v => v.FullName).ToListAsync();

        return vets.Select(v => new VeterinarianDto(
            v.Id,
            v.ClinicId,
            v.Clinic!.Name,
            v.Title,
            v.FullName,
            v.Specializations,
            v.LicenseNumber,
            v.VeterinarianServices
                .Where(vs => vs.ClinicService != null && vs.ClinicService.IsActive)
                .Select(vs => vs.ClinicService!.Name)
                .OrderBy(n => n)
                .ToList(),
            v.Availabilities
                .Where(a => a.IsAvailable)
                .OrderBy(a => a.DayOfWeek == DayOfWeek.Sunday ? 7 : (int)a.DayOfWeek)
                .Select(a => new AvailabilitySlotDto(
                    TurkishHelper.GetDayName(a.DayOfWeek),
                    a.DayOfWeek,
                    a.StartTime.ToString(@"hh\:mm"),
                    a.EndTime.ToString(@"hh\:mm")))
                .ToList()
        )).ToList();
    }

    public async Task<Veterinarian?> GetByIdAsync(int id)
    {
        return await _context.Veterinarians
            .Include(v => v.Clinic)
            .Include(v => v.User)
            .Include(v => v.VeterinarianServices).ThenInclude(vs => vs.ClinicService)
            .Include(v => v.Availabilities)
            .FirstOrDefaultAsync(v => v.Id == id);
    }

    public async Task<Veterinarian?> GetByUserIdAsync(string userId)
    {
        return await _context.Veterinarians
            .Include(v => v.Clinic)
            .Include(v => v.VeterinarianServices).ThenInclude(vs => vs.ClinicService)
            .Include(v => v.Availabilities)
            .FirstOrDefaultAsync(v => v.UserId == userId);
    }

    public async Task<ServiceResult<Veterinarian>> CreateAsync(VeterinarianFormViewModel model)
    {
        var validationError = ValidateAvailabilities(model.Availabilities);
        if (validationError is not null)
            return new(false, validationError, null, 400);

        string? linkedUserId = string.IsNullOrWhiteSpace(model.UserId) ? null : model.UserId;

        // Optionally create a fresh Identity account with Veteriner role
        if (linkedUserId is null && !string.IsNullOrWhiteSpace(model.NewAccountEmail))
        {
            if (string.IsNullOrWhiteSpace(model.NewAccountPassword))
                return new(false, "Yeni veteriner hesabı için şifre girmelisiniz.", null, 400);

            var existingUser = await _userManager.FindByEmailAsync(model.NewAccountEmail.Trim());
            if (existingUser is not null)
                return new(false, "Bu e-posta adresi zaten kayıtlı.", null, 400);

            var newUser = new ApplicationUser
            {
                UserName = model.NewAccountEmail.Trim(),
                Email = model.NewAccountEmail.Trim(),
                FullName = $"{model.Title} {model.FullName}".Trim(),
                EmailConfirmed = true
            };

            var createRes = await _userManager.CreateAsync(newUser, model.NewAccountPassword);
            if (!createRes.Succeeded)
                return new(false, string.Join(" ", createRes.Errors.Select(e => e.Description)), null, 400);

            await _userManager.AddToRoleAsync(newUser, RoleNames.Veterinarian);
            linkedUserId = newUser.Id;
        }

        var vet = new Veterinarian
        {
            UserId = linkedUserId,
            ClinicId = model.ClinicId,
            Title = model.Title.Trim(),
            FullName = model.FullName.Trim(),
            Specializations = model.Specializations.Trim(),
            LicenseNumber = model.LicenseNumber?.Trim(),
            Biography = model.Biography?.Trim(),
            IsActive = model.IsActive
        };

        _context.Veterinarians.Add(vet);
        await _context.SaveChangesAsync();

        await SyncServicesAndAvailabilitiesAsync(vet.Id, model.ClinicId, model.SelectedServiceIds, model.Availabilities);

        return new(true, "Veteriner hekim başarıyla eklendi.", vet, 201);
    }

    public async Task<ServiceResult<Veterinarian>> UpdateAsync(VeterinarianFormViewModel model)
    {
        var validationError = ValidateAvailabilities(model.Availabilities);
        if (validationError is not null)
            return new(false, validationError, null, 400);

        var vet = await _context.Veterinarians
            .Include(v => v.VeterinarianServices)
            .Include(v => v.Availabilities)
            .FirstOrDefaultAsync(v => v.Id == model.Id);

        if (vet is null)
            return new(false, "Veteriner hekim bulunamadı.", null, 404);

        vet.UserId = string.IsNullOrWhiteSpace(model.UserId) ? null : model.UserId;
        vet.ClinicId = model.ClinicId;
        vet.Title = model.Title.Trim();
        vet.FullName = model.FullName.Trim();
        vet.Specializations = model.Specializations.Trim();
        vet.LicenseNumber = model.LicenseNumber?.Trim();
        vet.Biography = model.Biography?.Trim();
        vet.IsActive = model.IsActive;

        await _context.SaveChangesAsync();

        await SyncServicesAndAvailabilitiesAsync(vet.Id, model.ClinicId, model.SelectedServiceIds, model.Availabilities);

        return new(true, "Veteriner hekim bilgileri güncellendi.", vet, 200);
    }

    public async Task<ServiceResult<bool>> DeleteAsync(int id)
    {
        var vet = await _context.Veterinarians
            .Include(v => v.Appointments)
            .FirstOrDefaultAsync(v => v.Id == id);

        if (vet is null)
            return new(false, "Veteriner hekim bulunamadı.", false, 404);

        if (vet.Appointments.Any())
            return new(false, "Bu hekime ait randevu kayıtları bulunduğu için silinemez. Hekimi pasif duruma alabilirsiniz.", false, 400);

        _context.Veterinarians.Remove(vet);
        await _context.SaveChangesAsync();
        return new(true, "Veteriner hekim silindi.", true, 200);
    }

    public async Task<List<ApplicationUser>> GetUnassignedVetUsersAsync(string? includeUserId = null)
    {
        var vetUsers = await _userManager.GetUsersInRoleAsync(RoleNames.Veterinarian);
        var assignedIds = await _context.Veterinarians
            .Where(v => v.UserId != null && v.UserId != includeUserId)
            .Select(v => v.UserId!)
            .ToListAsync();

        return vetUsers
            .Where(u => !assignedIds.Contains(u.Id))
            .OrderBy(u => u.FullName)
            .ToList();
    }

    private static string? ValidateAvailabilities(List<AvailabilityInputItem> availabilities)
    {
        foreach (var item in availabilities.Where(a => a.IsAvailable))
        {
            if (item.EndTime <= item.StartTime)
                return $"{TurkishHelper.GetDayName(item.DayOfWeek)} günü için bitiş saati başlangıç saatinden sonra olmalıdır.";
        }
        return null;
    }

    private async Task SyncServicesAndAvailabilitiesAsync(
        int vetId,
        int clinicId,
        List<int> selectedServiceIds,
        List<AvailabilityInputItem> availabilities)
    {
        // Replace services (keep only valid services belonging to the veterinarian's clinic)
        var validServiceIds = await _context.ClinicServices
            .Where(s => s.ClinicId == clinicId && selectedServiceIds.Contains(s.Id))
            .Select(s => s.Id)
            .ToListAsync();

        var oldServices = await _context.VeterinarianServices.Where(vs => vs.VeterinarianId == vetId).ToListAsync();
        _context.VeterinarianServices.RemoveRange(oldServices);
        foreach (var sid in validServiceIds.Distinct())
        {
            _context.VeterinarianServices.Add(new VeterinarianService
            {
                VeterinarianId = vetId,
                ClinicServiceId = sid
            });
        }

        // Replace weekly availabilities
        var oldAvails = await _context.VeterinarianAvailabilities.Where(a => a.VeterinarianId == vetId).ToListAsync();
        _context.VeterinarianAvailabilities.RemoveRange(oldAvails);
        foreach (var item in availabilities.Where(a => a.IsAvailable))
        {
            _context.VeterinarianAvailabilities.Add(new VeterinarianAvailability
            {
                VeterinarianId = vetId,
                DayOfWeek = item.DayOfWeek,
                StartTime = item.StartTime,
                EndTime = item.EndTime,
                IsAvailable = true
            });
        }

        await _context.SaveChangesAsync();
    }
}
