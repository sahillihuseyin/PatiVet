using Microsoft.EntityFrameworkCore;
using VetClinicSystem.Data;
using VetClinicSystem.Models.DTOs;
using VetClinicSystem.Models.Entities;

namespace VetClinicSystem.Services;

public interface IClinicManagementService
{
    Task<List<Clinic>> GetAllClinicsAsync(bool onlyActive = false);
    Task<Clinic?> GetClinicByIdAsync(int id);
    Task<ServiceResult<Clinic>> CreateClinicAsync(Clinic clinic);
    Task<ServiceResult<Clinic>> UpdateClinicAsync(Clinic clinic);
    Task<ServiceResult<bool>> DeleteClinicAsync(int id);

    Task<List<ClinicService>> GetAllServicesAsync(int? clinicId = null, bool onlyActive = false);
    Task<List<ClinicServiceDto>> GetServiceDtosAsync(int? clinicId = null, string? category = null);
    Task<ClinicService?> GetServiceByIdAsync(int id);
    Task<ServiceResult<ClinicService>> CreateServiceAsync(ClinicService service);
    Task<ServiceResult<ClinicService>> UpdateServiceAsync(ClinicService service);
    Task<ServiceResult<bool>> DeleteServiceAsync(int id);
}

public class ClinicManagementService : IClinicManagementService
{
    private readonly ApplicationDbContext _context;

    public ClinicManagementService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<List<Clinic>> GetAllClinicsAsync(bool onlyActive = false)
    {
        var query = _context.Clinics
            .Include(c => c.Services)
            .Include(c => c.Veterinarians)
            .AsQueryable();

        if (onlyActive)
            query = query.Where(c => c.IsActive);

        return await query.OrderBy(c => c.Name).ToListAsync();
    }

    public async Task<Clinic?> GetClinicByIdAsync(int id)
    {
        return await _context.Clinics
            .Include(c => c.Services)
            .Include(c => c.Veterinarians)
            .FirstOrDefaultAsync(c => c.Id == id);
    }

    public async Task<ServiceResult<Clinic>> CreateClinicAsync(Clinic clinic)
    {
        if (clinic.ClosingTime <= clinic.OpeningTime)
            return new(false, "Kapanış saati açılış saatinden sonra olmalıdır.", null, 400);

        _context.Clinics.Add(clinic);
        await _context.SaveChangesAsync();
        return new(true, "Klinik başarıyla oluşturuldu.", clinic, 201);
    }

    public async Task<ServiceResult<Clinic>> UpdateClinicAsync(Clinic clinic)
    {
        if (clinic.ClosingTime <= clinic.OpeningTime)
            return new(false, "Kapanış saati açılış saatinden sonra olmalıdır.", null, 400);

        var existing = await _context.Clinics.FindAsync(clinic.Id);
        if (existing is null)
            return new(false, "Klinik bulunamadı.", null, 404);

        existing.Name = clinic.Name;
        existing.Address = clinic.Address;
        existing.Phone = clinic.Phone;
        existing.Email = clinic.Email;
        existing.Description = clinic.Description;
        existing.OpeningTime = clinic.OpeningTime;
        existing.ClosingTime = clinic.ClosingTime;
        existing.WorkingDays = clinic.WorkingDays;
        existing.IsActive = clinic.IsActive;

        await _context.SaveChangesAsync();
        return new(true, "Klinik bilgileri güncellendi.", existing, 200);
    }

    public async Task<ServiceResult<bool>> DeleteClinicAsync(int id)
    {
        var clinic = await _context.Clinics
            .Include(c => c.Services)
            .Include(c => c.Veterinarians)
            .FirstOrDefaultAsync(c => c.Id == id);

        if (clinic is null)
            return new(false, "Klinik bulunamadı.", false, 404);

        if (clinic.Services.Any() || clinic.Veterinarians.Any())
            return new(false, "Bu kliniğe bağlı hizmet veya veteriner hekim bulunduğu için silinemez. Önce bağlı kayıtları taşıyın veya kliniği pasif yapın.", false, 400);

        _context.Clinics.Remove(clinic);
        await _context.SaveChangesAsync();
        return new(true, "Klinik silindi.", true, 200);
    }

    public async Task<List<ClinicService>> GetAllServicesAsync(int? clinicId = null, bool onlyActive = false)
    {
        var query = _context.ClinicServices
            .Include(s => s.Clinic)
            .Include(s => s.VeterinarianServices)
            .AsQueryable();

        if (clinicId.HasValue)
            query = query.Where(s => s.ClinicId == clinicId.Value);

        if (onlyActive)
            query = query.Where(s => s.IsActive && s.Clinic != null && s.Clinic.IsActive);

        return await query.OrderBy(s => s.Clinic!.Name).ThenBy(s => s.Name).ToListAsync();
    }

    public async Task<List<ClinicServiceDto>> GetServiceDtosAsync(int? clinicId = null, string? category = null)
    {
        var query = _context.ClinicServices
            .Include(s => s.Clinic)
            .Where(s => s.IsActive && s.Clinic != null && s.Clinic.IsActive)
            .AsQueryable();

        if (clinicId.HasValue)
            query = query.Where(s => s.ClinicId == clinicId.Value);

        if (!string.IsNullOrWhiteSpace(category))
            query = query.Where(s => s.Category.Contains(category.Trim()));

        return await query
            .OrderBy(s => s.Clinic!.Name)
            .ThenBy(s => s.Name)
            .Select(s => new ClinicServiceDto(
                s.Id,
                s.ClinicId,
                s.Clinic!.Name,
                s.Name,
                s.Category,
                s.DurationMinutes,
                s.Price,
                s.Description))
            .ToListAsync();
    }

    public async Task<ClinicService?> GetServiceByIdAsync(int id)
    {
        return await _context.ClinicServices
            .Include(s => s.Clinic)
            .Include(s => s.VeterinarianServices)
            .ThenInclude(vs => vs.Veterinarian)
            .FirstOrDefaultAsync(s => s.Id == id);
    }

    public async Task<ServiceResult<ClinicService>> CreateServiceAsync(ClinicService service)
    {
        var clinicExists = await _context.Clinics.AnyAsync(c => c.Id == service.ClinicId);
        if (!clinicExists)
            return new(false, "Seçilen klinik bulunamadı.", null, 404);

        _context.ClinicServices.Add(service);
        await _context.SaveChangesAsync();
        return new(true, "Hizmet başarıyla eklendi.", service, 201);
    }

    public async Task<ServiceResult<ClinicService>> UpdateServiceAsync(ClinicService service)
    {
        var existing = await _context.ClinicServices.FindAsync(service.Id);
        if (existing is null)
            return new(false, "Hizmet bulunamadı.", null, 404);

        existing.ClinicId = service.ClinicId;
        existing.Name = service.Name;
        existing.Category = service.Category;
        existing.Description = service.Description;
        existing.DurationMinutes = service.DurationMinutes;
        existing.Price = service.Price;
        existing.IsActive = service.IsActive;

        await _context.SaveChangesAsync();
        return new(true, "Hizmet bilgileri güncellendi.", existing, 200);
    }

    public async Task<ServiceResult<bool>> DeleteServiceAsync(int id)
    {
        var service = await _context.ClinicServices
            .Include(s => s.Appointments)
            .Include(s => s.VeterinarianServices)
            .FirstOrDefaultAsync(s => s.Id == id);

        if (service is null)
            return new(false, "Hizmet bulunamadı.", false, 404);

        if (service.Appointments.Any())
            return new(false, "Bu hizmete ait randevu kayıtları bulunduğu için silinemez. Hizmeti pasif duruma alabilirsiniz.", false, 400);

        _context.VeterinarianServices.RemoveRange(service.VeterinarianServices);
        _context.ClinicServices.Remove(service);
        await _context.SaveChangesAsync();
        return new(true, "Hizmet silindi.", true, 200);
    }
}
