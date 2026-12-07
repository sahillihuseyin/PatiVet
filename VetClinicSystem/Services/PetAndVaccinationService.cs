using Microsoft.EntityFrameworkCore;
using VetClinicSystem.Data;
using VetClinicSystem.Models.DTOs;
using VetClinicSystem.Models.Entities;

namespace VetClinicSystem.Services;

public interface IPetAndVaccinationService
{
    Task<List<Pet>> GetPetsForUserAsync(string userId, bool isAdmin, bool isVet);
    Task<List<PetSummaryDto>> GetPetDtosForUserAsync(string userId, bool isAdmin, bool isVet);
    Task<ServiceResult<Pet>> GetPetByIdAuthorizedAsync(int petId, string userId, bool isAdmin, bool isVet);
    Task<ServiceResult<Pet>> CreatePetAsync(Pet pet, string currentUserId, bool isAdmin);
    Task<ServiceResult<Pet>> UpdatePetAsync(Pet updated, string currentUserId, bool isAdmin);
    Task<ServiceResult<bool>> DeletePetAsync(int petId, string currentUserId, bool isAdmin);

    Task<List<VaccinationRecord>> GetVaccinationsForUserAsync(string userId, bool isAdmin, bool isVet, int? petId = null);
    Task<ServiceResult<VaccinationRecord>> GetVaccinationByIdAuthorizedAsync(int id, string userId, bool isAdmin, bool isVet);
    Task<ServiceResult<VaccinationRecord>> CreateVaccinationAsync(VaccinationRecord record, string userId, bool isAdmin, bool isVet);
    Task<ServiceResult<VaccinationRecord>> UpdateVaccinationAsync(VaccinationRecord updated, string userId, bool isAdmin, bool isVet);
    Task<ServiceResult<bool>> DeleteVaccinationAsync(int id, string userId, bool isAdmin, bool isVet);

    Task<ServiceResult<PetVaccinationScheduleDto>> GetVaccinationScheduleByPetIdAsync(int petId, string userId, bool isAdmin, bool isVet);
    Task<ServiceResult<PetVaccinationScheduleDto>> GetVaccinationScheduleByPetNameAsync(string petName, string userId, bool isAdmin, bool isVet);
}

public class PetAndVaccinationService : IPetAndVaccinationService
{
    private readonly ApplicationDbContext _context;

    public PetAndVaccinationService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<List<Pet>> GetPetsForUserAsync(string userId, bool isAdmin, bool isVet)
    {
        var query = _context.Pets
            .Include(p => p.Owner)
            .Include(p => p.Vaccinations)
            .Include(p => p.Appointments)
            .AsQueryable();

        if (!isAdmin && !isVet)
            query = query.Where(p => p.OwnerId == userId);

        return await query.OrderBy(p => p.Name).ToListAsync();
    }

    public async Task<List<PetSummaryDto>> GetPetDtosForUserAsync(string userId, bool isAdmin, bool isVet)
    {
        var query = _context.Pets
            .Include(p => p.Owner)
            .AsQueryable();

        // In API/MCP context, members only ever see their own pets
        if (!isAdmin && !isVet)
            query = query.Where(p => p.OwnerId == userId);

        return await query
            .OrderBy(p => p.Name)
            .Select(p => new PetSummaryDto(
                p.Id,
                p.Name,
                p.Species,
                p.Breed,
                p.BirthDate,
                p.WeightKg,
                p.Gender,
                p.Owner != null ? p.Owner.FullName : ""))
            .ToListAsync();
    }

    public async Task<ServiceResult<Pet>> GetPetByIdAuthorizedAsync(int petId, string userId, bool isAdmin, bool isVet)
    {
        var pet = await _context.Pets
            .Include(p => p.Owner)
            .Include(p => p.Vaccinations.OrderByDescending(v => v.AdministeredDate))
                .ThenInclude(v => v.Veterinarian)
            .Include(p => p.Appointments.OrderByDescending(a => a.AppointmentDate).ThenByDescending(a => a.StartTime))
                .ThenInclude(a => a.ClinicService)
            .Include(p => p.Appointments)
                .ThenInclude(a => a.Veterinarian)
            .FirstOrDefaultAsync(p => p.Id == petId);

        if (pet is null)
            return new(false, "Evcil hayvan kaydı bulunamadı.", null, 404);

        if (!isAdmin && !isVet && pet.OwnerId != userId)
            return new(false, "Bu evcil hayvan kaydını görüntüleme yetkiniz yok.", null, 403);

        return new(true, "Başarılı.", pet, 200);
    }

    public async Task<ServiceResult<Pet>> CreatePetAsync(Pet pet, string currentUserId, bool isAdmin)
    {
        if (pet.BirthDate > DateOnly.FromDateTime(DateTime.Today))
            return new(false, "Doğum tarihi bugünden ileri bir tarih olamaz.", null, 400);

        // Non-admin users can only create pets for themselves
        pet.OwnerId = (isAdmin && !string.IsNullOrWhiteSpace(pet.OwnerId)) ? pet.OwnerId : currentUserId;
        pet.CreatedAt = DateTime.UtcNow;

        _context.Pets.Add(pet);
        await _context.SaveChangesAsync();
        return new(true, "Evcil hayvan kaydı oluşturuldu.", pet, 201);
    }

    public async Task<ServiceResult<Pet>> UpdatePetAsync(Pet updated, string currentUserId, bool isAdmin)
    {
        if (updated.BirthDate > DateOnly.FromDateTime(DateTime.Today))
            return new(false, "Doğum tarihi bugünden ileri bir tarih olamaz.", null, 400);

        var existing = await _context.Pets.FindAsync(updated.Id);
        if (existing is null)
            return new(false, "Evcil hayvan kaydı bulunamadı.", null, 404);

        if (!isAdmin && existing.OwnerId != currentUserId)
            return new(false, "Bu evcil hayvan kaydını düzenleme yetkiniz yok.", null, 403);

        existing.Name = updated.Name;
        existing.Species = updated.Species;
        existing.Breed = updated.Breed;
        existing.BirthDate = updated.BirthDate;
        existing.WeightKg = updated.WeightKg;
        existing.Gender = updated.Gender;
        existing.Notes = updated.Notes;

        if (!string.IsNullOrWhiteSpace(updated.PhotoPath))
            existing.PhotoPath = updated.PhotoPath;

        if (isAdmin && !string.IsNullOrWhiteSpace(updated.OwnerId))
            existing.OwnerId = updated.OwnerId;

        await _context.SaveChangesAsync();
        return new(true, "Evcil hayvan bilgileri güncellendi.", existing, 200);
    }

    public async Task<ServiceResult<bool>> DeletePetAsync(int petId, string currentUserId, bool isAdmin)
    {
        var pet = await _context.Pets.FindAsync(petId);
        if (pet is null)
            return new(false, "Evcil hayvan kaydı bulunamadı.", false, 404);

        if (!isAdmin && pet.OwnerId != currentUserId)
            return new(false, "Bu evcil hayvan kaydını silme yetkiniz yok.", false, 403);

        _context.Pets.Remove(pet);
        await _context.SaveChangesAsync();
        return new(true, "Evcil hayvan kaydı silindi.", true, 200);
    }

    public async Task<List<VaccinationRecord>> GetVaccinationsForUserAsync(string userId, bool isAdmin, bool isVet, int? petId = null)
    {
        var query = _context.VaccinationRecords
            .Include(v => v.Pet).ThenInclude(p => p!.Owner)
            .Include(v => v.Veterinarian)
            .AsQueryable();

        if (!isAdmin && !isVet)
            query = query.Where(v => v.Pet != null && v.Pet.OwnerId == userId);

        if (petId.HasValue)
            query = query.Where(v => v.PetId == petId.Value);

        return await query
            .OrderByDescending(v => v.AdministeredDate)
            .ToListAsync();
    }

    public async Task<ServiceResult<VaccinationRecord>> GetVaccinationByIdAuthorizedAsync(int id, string userId, bool isAdmin, bool isVet)
    {
        var record = await _context.VaccinationRecords
            .Include(v => v.Pet).ThenInclude(p => p!.Owner)
            .Include(v => v.Veterinarian)
            .FirstOrDefaultAsync(v => v.Id == id);

        if (record is null)
            return new(false, "Aşı kaydı bulunamadı.", null, 404);

        if (!isAdmin && !isVet && record.Pet?.OwnerId != userId)
            return new(false, "Bu aşı kaydına erişim yetkiniz yok.", null, 403);

        return new(true, "Başarılı.", record, 200);
    }

    public async Task<ServiceResult<VaccinationRecord>> CreateVaccinationAsync(VaccinationRecord record, string userId, bool isAdmin, bool isVet)
    {
        var pet = await _context.Pets.FindAsync(record.PetId);
        if (pet is null)
            return new(false, "Seçilen evcil hayvan bulunamadı.", null, 404);

        if (!isAdmin && !isVet && pet.OwnerId != userId)
            return new(false, "Başka bir üyenin evcil hayvanına aşı kaydı ekleyemezsiniz.", null, 403);

        if (record.NextDueDate.HasValue && record.NextDueDate.Value <= record.AdministeredDate)
            return new(false, "Bir sonraki doz tarihi, aşının yapıldığı tarihten sonra olmalıdır.", null, 400);

        _context.VaccinationRecords.Add(record);
        await _context.SaveChangesAsync();
        return new(true, "Aşı kaydı başarıyla eklendi.", record, 201);
    }

    public async Task<ServiceResult<VaccinationRecord>> UpdateVaccinationAsync(VaccinationRecord updated, string userId, bool isAdmin, bool isVet)
    {
        var existing = await _context.VaccinationRecords
            .Include(v => v.Pet)
            .FirstOrDefaultAsync(v => v.Id == updated.Id);

        if (existing is null)
            return new(false, "Aşı kaydı bulunamadı.", null, 404);

        if (!isAdmin && !isVet && existing.Pet?.OwnerId != userId)
            return new(false, "Bu aşı kaydını düzenleme yetkiniz yok.", null, 403);

        var targetPet = await _context.Pets.FindAsync(updated.PetId);
        if (targetPet is null)
            return new(false, "Seçilen evcil hayvan bulunamadı.", null, 404);

        if (!isAdmin && !isVet && targetPet.OwnerId != userId)
            return new(false, "Başka bir üyenin evcil hayvanına kayıt taşıyamazsınız.", null, 403);

        if (updated.NextDueDate.HasValue && updated.NextDueDate.Value <= updated.AdministeredDate)
            return new(false, "Bir sonraki doz tarihi, aşının yapıldığı tarihten sonra olmalıdır.", null, 400);

        existing.PetId = updated.PetId;
        existing.VaccineName = updated.VaccineName;
        existing.AdministeredDate = updated.AdministeredDate;
        existing.NextDueDate = updated.NextDueDate;
        existing.VeterinarianId = updated.VeterinarianId;
        existing.Notes = updated.Notes;

        await _context.SaveChangesAsync();
        return new(true, "Aşı kaydı güncellendi.", existing, 200);
    }

    public async Task<ServiceResult<bool>> DeleteVaccinationAsync(int id, string userId, bool isAdmin, bool isVet)
    {
        var existing = await _context.VaccinationRecords
            .Include(v => v.Pet)
            .FirstOrDefaultAsync(v => v.Id == id);

        if (existing is null)
            return new(false, "Aşı kaydı bulunamadı.", false, 404);

        if (!isAdmin && !isVet && existing.Pet?.OwnerId != userId)
            return new(false, "Bu aşı kaydını silme yetkiniz yok.", false, 403);

        _context.VaccinationRecords.Remove(existing);
        await _context.SaveChangesAsync();
        return new(true, "Aşı kaydı silindi.", true, 200);
    }

    public async Task<ServiceResult<PetVaccinationScheduleDto>> GetVaccinationScheduleByPetIdAsync(int petId, string userId, bool isAdmin, bool isVet)
    {
        var petResult = await GetPetByIdAuthorizedAsync(petId, userId, isAdmin, isVet);
        if (!petResult.Success || petResult.Data is null)
            return new(false, petResult.Message, null, petResult.StatusCode);

        return new(true, "Başarılı.", BuildVaccinationScheduleDto(petResult.Data), 200);
    }

    public async Task<ServiceResult<PetVaccinationScheduleDto>> GetVaccinationScheduleByPetNameAsync(string petName, string userId, bool isAdmin, bool isVet)
    {
        if (string.IsNullOrWhiteSpace(petName))
            return new(false, "Evcil hayvan adı boş olamaz.", null, 400);

        var normalized = petName.Trim().ToLower();
        var query = _context.Pets
            .Include(p => p.Vaccinations)
                .ThenInclude(v => v.Veterinarian)
            .AsQueryable();

        // Enforce strict per-user isolation: non-admin/non-vet users can ONLY query their own pets
        if (!isAdmin && !isVet)
            query = query.Where(p => p.OwnerId == userId);

        var pet = await query.FirstOrDefaultAsync(p => p.Name.ToLower() == normalized);

        if (pet is null)
            return new(false, $"'{petName}' adında erişim yetkiniz olan bir evcil hayvan bulunamadı.", null, 404);

        return new(true, "Başarılı.", BuildVaccinationScheduleDto(pet), 200);
    }

    private static PetVaccinationScheduleDto BuildVaccinationScheduleDto(Pet pet)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);

        var items = pet.Vaccinations
            .OrderByDescending(v => v.AdministeredDate)
            .Select(v =>
            {
                int? daysUntil = v.NextDueDate.HasValue
                    ? v.NextDueDate.Value.DayNumber - today.DayNumber
                    : null;
                bool isUpcoming = daysUntil.HasValue && daysUntil.Value >= 0;
                bool isOverdue = daysUntil.HasValue && daysUntil.Value < 0;

                return new VaccinationItemDto(
                    v.Id,
                    v.VaccineName,
                    v.AdministeredDate,
                    v.NextDueDate,
                    isUpcoming,
                    isOverdue,
                    daysUntil,
                    v.Veterinarian is not null ? $"{v.Veterinarian.Title} {v.Veterinarian.FullName}" : null,
                    v.Notes);
            })
            .ToList();

        var upcoming = items
            .Where(i => i.NextDueDate.HasValue && i.DaysUntilNextDose >= 0)
            .OrderBy(i => i.NextDueDate)
            .ToList();

        return new PetVaccinationScheduleDto(
            pet.Id,
            pet.Name,
            pet.Species,
            pet.Breed,
            items,
            upcoming);
    }
}
