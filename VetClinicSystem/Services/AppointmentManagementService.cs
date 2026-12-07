using Microsoft.EntityFrameworkCore;
using VetClinicSystem.Data;
using VetClinicSystem.Models.DTOs;
using VetClinicSystem.Models.Entities;
using VetClinicSystem.Models.Enums;

namespace VetClinicSystem.Services;

public interface IAppointmentManagementService
{
    Task<List<Appointment>> GetAppointmentsForUserAsync(string userId, bool isAdmin, bool isVet, AppointmentStatus? statusFilter = null);
    Task<List<AppointmentDto>> GetAppointmentDtosForUserAsync(string userId, bool isAdmin, bool isVet);
    Task<ServiceResult<Appointment>> GetByIdAuthorizedAsync(int id, string userId, bool isAdmin, bool isVet);
    Task<ServiceResult<List<AvailableVeterinarianSlotsDto>>> GetAvailableSlotsAsync(int serviceId, DateOnly date, int? veterinarianId = null);
    Task<ServiceResult<AppointmentDto>> CreateAppointmentAsync(CreateAppointmentRequestDto request, string userId, bool isAdmin);
    Task<ServiceResult<AppointmentDto>> CreateAppointmentByPetNameAsync(string petName, int serviceId, int veterinarianId, DateOnly date, TimeSpan startTime, string? ownerNotes, string userId, bool isAdmin);
    Task<ServiceResult<Appointment>> UpdateAppointmentAsync(int id, CreateAppointmentRequestDto request, string userId, bool isAdmin);
    Task<ServiceResult<bool>> DeleteAppointmentAsync(int id, string userId, bool isAdmin);
    Task<ServiceResult<Appointment>> ApproveAppointmentAsync(int id, string userId, bool isAdmin, bool isVet);
    Task<ServiceResult<Appointment>> RejectAppointmentAsync(int id, string? reason, string userId, bool isAdmin, bool isVet);
    Task<ServiceResult<Appointment>> CompleteAppointmentAsync(int id, string examinationNote, string userId, bool isAdmin, bool isVet);
    Task<ServiceResult<Appointment>> CancelAppointmentAsync(int id, string userId, bool isAdmin);
}

public class AppointmentManagementService : IAppointmentManagementService
{
    private readonly ApplicationDbContext _context;

    public AppointmentManagementService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<List<Appointment>> GetAppointmentsForUserAsync(string userId, bool isAdmin, bool isVet, AppointmentStatus? statusFilter = null)
    {
        var query = _context.Appointments
            .Include(a => a.Pet).ThenInclude(p => p!.Owner)
            .Include(a => a.ClinicService).ThenInclude(s => s!.Clinic)
            .Include(a => a.Veterinarian).ThenInclude(v => v!.Clinic)
            .AsQueryable();

        if (isAdmin)
        {
            // Admin sees all appointments
        }
        else if (isVet)
        {
            var vet = await _context.Veterinarians.FirstOrDefaultAsync(v => v.UserId == userId);
            if (vet is null)
                return [];

            query = query.Where(a => a.VeterinarianId == vet.Id);
        }
        else
        {
            query = query.Where(a => a.Pet != null && a.Pet.OwnerId == userId);
        }

        if (statusFilter.HasValue)
            query = query.Where(a => a.Status == statusFilter.Value);

        return await query
            .OrderByDescending(a => a.AppointmentDate)
            .ThenBy(a => a.StartTime)
            .ToListAsync();
    }

    public async Task<List<AppointmentDto>> GetAppointmentDtosForUserAsync(string userId, bool isAdmin, bool isVet)
    {
        var list = await GetAppointmentsForUserAsync(userId, isAdmin, isVet);
        return list.Select(MapToDto).ToList();
    }

    public async Task<ServiceResult<Appointment>> GetByIdAuthorizedAsync(int id, string userId, bool isAdmin, bool isVet)
    {
        var appointment = await _context.Appointments
            .Include(a => a.Pet).ThenInclude(p => p!.Owner)
            .Include(a => a.ClinicService).ThenInclude(s => s!.Clinic)
            .Include(a => a.Veterinarian).ThenInclude(v => v!.Clinic)
            .FirstOrDefaultAsync(a => a.Id == id);

        if (appointment is null)
            return new(false, "Randevu bulunamadı.", null, 404);

        if (!await CanViewAppointmentAsync(appointment, userId, isAdmin, isVet))
            return new(false, "Bu randevuyu görüntüleme yetkiniz yok.", null, 403);

        return new(true, "Başarılı.", appointment, 200);
    }

    public async Task<ServiceResult<List<AvailableVeterinarianSlotsDto>>> GetAvailableSlotsAsync(int serviceId, DateOnly date, int? veterinarianId = null)
    {
        var service = await _context.ClinicServices
            .Include(s => s.Clinic)
            .FirstOrDefaultAsync(s => s.Id == serviceId && s.IsActive);

        if (service is null || service.Clinic is null || !service.Clinic.IsActive)
            return new(false, "Seçilen hizmet bulunamadı veya aktif değil.", null, 404);

        if (date < DateOnly.FromDateTime(DateTime.Today))
            return new(false, "Geçmiş bir tarih için uygun saat sorgulanamaz.", null, 400);

        var vetQuery = _context.Veterinarians
            .Include(v => v.Clinic)
            .Include(v => v.Availabilities)
            .Include(v => v.VeterinarianServices)
            .Where(v => v.IsActive
                        && v.ClinicId == service.ClinicId
                        && v.VeterinarianServices.Any(vs => vs.ClinicServiceId == serviceId))
            .AsQueryable();

        if (veterinarianId.HasValue)
            vetQuery = vetQuery.Where(v => v.Id == veterinarianId.Value);

        var vets = await vetQuery.OrderBy(v => v.FullName).ToListAsync();
        var vetIds = vets.Select(v => v.Id).ToList();

        var existingAppointments = await _context.Appointments
            .Where(a => vetIds.Contains(a.VeterinarianId)
                        && a.AppointmentDate == date
                        && a.Status != AppointmentStatus.Rejected
                        && a.Status != AppointmentStatus.Cancelled)
            .ToListAsync();

        var now = DateTime.Now;
        var isToday = date == DateOnly.FromDateTime(now);
        var duration = TimeSpan.FromMinutes(service.DurationMinutes);
        var step = TimeSpan.FromMinutes(30);
        if (service.DurationMinutes < 30 && service.DurationMinutes % 15 == 0)
            step = TimeSpan.FromMinutes(15);
        else if (service.DurationMinutes == 20)
            step = TimeSpan.FromMinutes(20);

        var result = new List<AvailableVeterinarianSlotsDto>();

        foreach (var vet in vets)
        {
            var availability = vet.Availabilities
                .FirstOrDefault(a => a.DayOfWeek == date.DayOfWeek && a.IsAvailable);

            if (availability is null)
                continue;

            var effectiveStart = availability.StartTime > service.Clinic.OpeningTime
                ? availability.StartTime
                : service.Clinic.OpeningTime;

            var effectiveEnd = availability.EndTime < service.Clinic.ClosingTime
                ? availability.EndTime
                : service.Clinic.ClosingTime;

            var vetAppointments = existingAppointments
                .Where(a => a.VeterinarianId == vet.Id)
                .ToList();

            var freeSlots = new List<string>();
            for (var cursor = effectiveStart; cursor + duration <= effectiveEnd; cursor += step)
            {
                if (isToday && cursor <= now.TimeOfDay.Add(TimeSpan.FromMinutes(15)))
                    continue;

                var slotEnd = cursor + duration;
                var hasConflict = vetAppointments.Any(a => a.StartTime < slotEnd && cursor < a.EndTime);
                if (!hasConflict)
                {
                    freeSlots.Add(cursor.ToString(@"hh\:mm"));
                }
            }

            if (freeSlots.Count > 0)
            {
                result.Add(new AvailableVeterinarianSlotsDto(
                    vet.Id,
                    $"{vet.Title} {vet.FullName}",
                    service.Clinic.Name,
                    vet.Specializations,
                    service.Name,
                    service.DurationMinutes,
                    service.Price,
                    date,
                    freeSlots));
            }
        }

        return new(true, result.Count > 0 ? "Uygun hekim ve saatler listelendi." : "Seçilen tarih ve hizmet için boş randevu saati bulunamadı.", result, 200);
    }

    public async Task<ServiceResult<AppointmentDto>> CreateAppointmentAsync(CreateAppointmentRequestDto request, string userId, bool isAdmin)
    {
        var validation = await ValidateAppointmentSlotAsync(request, userId, isAdmin, excludeAppointmentId: null);
        if (!validation.Success || validation.Data is null)
            return new(false, validation.Message, null, validation.StatusCode);

        var (pet, service, vet, endTime) = validation.Data.Value;

        var appointment = new Appointment
        {
            PetId = pet.Id,
            ClinicServiceId = service.Id,
            VeterinarianId = vet.Id,
            AppointmentDate = request.AppointmentDate,
            StartTime = request.StartTime,
            EndTime = endTime,
            DurationMinutes = service.DurationMinutes,
            Price = service.Price,
            Status = AppointmentStatus.Pending,
            OwnerNotes = request.OwnerNotes?.Trim(),
            CreatedAt = DateTime.UtcNow
        };

        _context.Appointments.Add(appointment);
        await _context.SaveChangesAsync();

        // Reload navigation properties for DTO response
        var created = await _context.Appointments
            .Include(a => a.Pet).ThenInclude(p => p!.Owner)
            .Include(a => a.ClinicService).ThenInclude(s => s!.Clinic)
            .Include(a => a.Veterinarian)
            .FirstAsync(a => a.Id == appointment.Id);

        return new(true, $"Randevunuz 'Bekliyor' durumunda oluşturuldu (#{created.Id}). Hekim veya yönetici onayı beklenmektedir.", MapToDto(created), 201);
    }

    public async Task<ServiceResult<AppointmentDto>> CreateAppointmentByPetNameAsync(
        string petName,
        int serviceId,
        int veterinarianId,
        DateOnly date,
        TimeSpan startTime,
        string? ownerNotes,
        string userId,
        bool isAdmin)
    {
        if (string.IsNullOrWhiteSpace(petName))
            return new(false, "Evcil hayvan adı belirtilmelidir.", null, 400);

        var normalized = petName.Trim().ToLower();
        var query = _context.Pets.AsQueryable();
        if (!isAdmin)
            query = query.Where(p => p.OwnerId == userId);

        var pet = await query.FirstOrDefaultAsync(p => p.Name.ToLower() == normalized);
        if (pet is null)
            return new(false, $"'{petName}' adında size ait bir evcil hayvan bulunamadı.", null, 404);

        var request = new CreateAppointmentRequestDto
        {
            PetId = pet.Id,
            ClinicServiceId = serviceId,
            VeterinarianId = veterinarianId,
            AppointmentDate = date,
            StartTime = startTime,
            OwnerNotes = ownerNotes
        };

        return await CreateAppointmentAsync(request, userId, isAdmin);
    }

    public async Task<ServiceResult<Appointment>> UpdateAppointmentAsync(int id, CreateAppointmentRequestDto request, string userId, bool isAdmin)
    {
        var existing = await _context.Appointments
            .Include(a => a.Pet)
            .FirstOrDefaultAsync(a => a.Id == id);

        if (existing is null)
            return new(false, "Randevu bulunamadı.", null, 404);

        if (!isAdmin && existing.Pet?.OwnerId != userId)
            return new(false, "Bu randevuyu düzenleme yetkiniz yok.", null, 403);

        if (!isAdmin && existing.Status is AppointmentStatus.Completed or AppointmentStatus.Rejected)
            return new(false, "Tamamlanmış veya reddedilmiş randevular düzenlenemez.", null, 400);

        var validation = await ValidateAppointmentSlotAsync(request, userId, isAdmin, excludeAppointmentId: id);
        if (!validation.Success || validation.Data is null)
            return new(false, validation.Message, null, validation.StatusCode);

        var (pet, service, vet, endTime) = validation.Data.Value;

        existing.PetId = pet.Id;
        existing.ClinicServiceId = service.Id;
        existing.VeterinarianId = vet.Id;
        existing.AppointmentDate = request.AppointmentDate;
        existing.StartTime = request.StartTime;
        existing.EndTime = endTime;
        existing.DurationMinutes = service.DurationMinutes;
        existing.Price = service.Price;
        existing.OwnerNotes = request.OwnerNotes?.Trim();

        // Rescheduling resets approval to Pending unless admin explicitly keeps it
        if (!isAdmin && existing.Status == AppointmentStatus.Approved)
            existing.Status = AppointmentStatus.Pending;

        await _context.SaveChangesAsync();
        return new(true, "Randevu başarıyla güncellendi.", existing, 200);
    }

    public async Task<ServiceResult<bool>> DeleteAppointmentAsync(int id, string userId, bool isAdmin)
    {
        var appointment = await _context.Appointments
            .Include(a => a.Pet)
            .FirstOrDefaultAsync(a => a.Id == id);

        if (appointment is null)
            return new(false, "Randevu bulunamadı.", false, 404);

        if (!isAdmin && appointment.Pet?.OwnerId != userId)
            return new(false, "Bu randevuyu silme yetkiniz yok.", false, 403);

        _context.Appointments.Remove(appointment);
        await _context.SaveChangesAsync();
        return new(true, "Randevu kaydı silindi.", true, 200);
    }

    public async Task<ServiceResult<Appointment>> ApproveAppointmentAsync(int id, string userId, bool isAdmin, bool isVet)
    {
        var appointment = await _context.Appointments
            .Include(a => a.Veterinarian)
            .FirstOrDefaultAsync(a => a.Id == id);

        if (appointment is null)
            return new(false, "Randevu bulunamadı.", null, 404);

        if (!CanManageApproval(appointment, userId, isAdmin, isVet))
            return new(false, "Yalnızca yönetici veya randevunun atandığı veteriner hekim onay verebilir.", null, 403);

        if (appointment.Status != AppointmentStatus.Pending)
            return new(false, "Yalnızca 'Bekliyor' durumundaki randevular onaylanabilir.", null, 400);

        appointment.Status = AppointmentStatus.Approved;
        appointment.RejectionReason = null;
        await _context.SaveChangesAsync();
        return new(true, "Randevu onaylandı.", appointment, 200);
    }

    public async Task<ServiceResult<Appointment>> RejectAppointmentAsync(int id, string? reason, string userId, bool isAdmin, bool isVet)
    {
        var appointment = await _context.Appointments
            .Include(a => a.Veterinarian)
            .FirstOrDefaultAsync(a => a.Id == id);

        if (appointment is null)
            return new(false, "Randevu bulunamadı.", null, 404);

        if (!CanManageApproval(appointment, userId, isAdmin, isVet))
            return new(false, "Yalnızca yönetici veya randevunun atandığı veteriner hekim randevuyu reddedebilir.", null, 403);

        if (appointment.Status is AppointmentStatus.Completed or AppointmentStatus.Cancelled)
            return new(false, "Tamamlanmış veya iptal edilmiş randevular reddedilemez.", null, 400);

        appointment.Status = AppointmentStatus.Rejected;
        appointment.RejectionReason = string.IsNullOrWhiteSpace(reason) ? "Hekim/Yönetici tarafından reddedildi." : reason.Trim();
        await _context.SaveChangesAsync();
        return new(true, "Randevu reddedildi.", appointment, 200);
    }

    public async Task<ServiceResult<Appointment>> CompleteAppointmentAsync(int id, string examinationNote, string userId, bool isAdmin, bool isVet)
    {
        var appointment = await _context.Appointments
            .Include(a => a.Veterinarian)
            .FirstOrDefaultAsync(a => a.Id == id);

        if (appointment is null)
            return new(false, "Randevu bulunamadı.", null, 404);

        if (!CanManageApproval(appointment, userId, isAdmin, isVet))
            return new(false, "Yalnızca yönetici veya ilgili veteriner hekim muayene notu girip randevuyu tamamlayabilir.", null, 403);

        if (string.IsNullOrWhiteSpace(examinationNote) || examinationNote.Trim().Length < 5)
            return new(false, "Muayene notu en az 5 karakter olmalıdır.", null, 400);

        if (appointment.Status is AppointmentStatus.Rejected or AppointmentStatus.Cancelled)
            return new(false, "Reddedilmiş veya iptal edilmiş randevu tamamlanamaz.", null, 400);

        appointment.Status = AppointmentStatus.Completed;
        appointment.ExaminationNote = examinationNote.Trim();
        await _context.SaveChangesAsync();
        return new(true, "Randevu tamamlandı ve muayene notu kaydedildi.", appointment, 200);
    }

    public async Task<ServiceResult<Appointment>> CancelAppointmentAsync(int id, string userId, bool isAdmin)
    {
        var appointment = await _context.Appointments
            .Include(a => a.Pet)
            .FirstOrDefaultAsync(a => a.Id == id);

        if (appointment is null)
            return new(false, "Randevu bulunamadı.", null, 404);

        if (!isAdmin && appointment.Pet?.OwnerId != userId)
            return new(false, "Bu randevuyu iptal etme yetkiniz yok.", null, 403);

        if (appointment.Status == AppointmentStatus.Completed)
            return new(false, "Tamamlanmış randevular iptal edilemez.", null, 400);

        appointment.Status = AppointmentStatus.Cancelled;
        appointment.RejectionReason = "Kullanıcı tarafından iptal edildi.";
        await _context.SaveChangesAsync();
        return new(true, "Randevu iptal edildi.", appointment, 200);
    }

    private async Task<ServiceResult<(Pet Pet, ClinicService Service, Veterinarian Vet, TimeSpan EndTime)?>> ValidateAppointmentSlotAsync(
        CreateAppointmentRequestDto request,
        string userId,
        bool isAdmin,
        int? excludeAppointmentId)
    {
        // 1. Validate Pet & Ownership
        var pet = await _context.Pets.FirstOrDefaultAsync(p => p.Id == request.PetId);
        if (pet is null)
            return new(false, "Seçilen evcil hayvan bulunamadı.", null, 404);

        if (!isAdmin && pet.OwnerId != userId)
            return new(false, "Yalnızca kendi kayıtlı evcil hayvanınız için randevu alabilirsiniz.", null, 403);

        // 2. Validate Date & Past Time
        var now = DateTime.Now;
        var today = DateOnly.FromDateTime(now);
        if (request.AppointmentDate < today)
            return new(false, "Geçmiş bir tarihe randevu alınamaz.", null, 400);

        if (request.AppointmentDate == today && request.StartTime <= now.TimeOfDay)
            return new(false, "Geçmiş bir saate randevu alınamaz.", null, 400);

        // 3. Validate ClinicService
        var service = await _context.ClinicServices
            .Include(s => s.Clinic)
            .FirstOrDefaultAsync(s => s.Id == request.ClinicServiceId && s.IsActive);

        if (service is null || service.Clinic is null || !service.Clinic.IsActive)
            return new(false, "Seçilen hizmet bulunamadı veya aktif değil.", null, 404);

        // 4. Validate Veterinarian & Service Capability
        var vet = await _context.Veterinarians
            .Include(v => v.Availabilities)
            .Include(v => v.VeterinarianServices)
            .FirstOrDefaultAsync(v => v.Id == request.VeterinarianId && v.IsActive);

        if (vet is null)
            return new(false, "Seçilen veteriner hekim bulunamadı veya aktif değil.", null, 404);

        if (vet.ClinicId != service.ClinicId || !vet.VeterinarianServices.Any(vs => vs.ClinicServiceId == service.Id))
            return new(false, $"{vet.Title} {vet.FullName}, '{service.Name}' hizmetini vermemektedir.", null, 400);

        // 5. Compute EndTime using service duration
        var endTime = request.StartTime.Add(TimeSpan.FromMinutes(service.DurationMinutes));

        // 6. Validate Clinic Working Hours
        if (request.StartTime < service.Clinic.OpeningTime || endTime > service.Clinic.ClosingTime)
        {
            return new(false,
                $"Randevu saati ({request.StartTime:hh\\:mm} - {endTime:hh\\:mm}, {service.DurationMinutes} dk) kliniğin çalışma saatleri ({service.Clinic.OpeningTime:hh\\:mm} - {service.Clinic.ClosingTime:hh\\:mm}) dışındadır.",
                null, 400);
        }

        // 7. Validate Veterinarian Availability for DayOfWeek
        var dayAvailability = vet.Availabilities
            .FirstOrDefault(a => a.DayOfWeek == request.AppointmentDate.DayOfWeek && a.IsAvailable);

        if (dayAvailability is null)
        {
            return new(false,
                $"{vet.Title} {vet.FullName}, {TurkishHelper.GetDayName(request.AppointmentDate.DayOfWeek)} günleri çalışmamaktadır.",
                null, 409);
        }

        if (request.StartTime < dayAvailability.StartTime || endTime > dayAvailability.EndTime)
        {
            return new(false,
                $"Talep edilen saat aralığı ({request.StartTime:hh\\:mm} - {endTime:hh\\:mm}), hekimin {TurkishHelper.GetDayName(request.AppointmentDate.DayOfWeek)} müsaitlik saatleri ({dayAvailability.StartTime:hh\\:mm} - {dayAvailability.EndTime:hh\\:mm}) dışındadır.",
                null, 409);
        }

        // 8. Check Veterinarian Appointment Conflict (including service duration!)
        var vetConflict = await _context.Appointments
            .Where(a => a.VeterinarianId == vet.Id
                        && a.AppointmentDate == request.AppointmentDate
                        && a.Status != AppointmentStatus.Rejected
                        && a.Status != AppointmentStatus.Cancelled
                        && (!excludeAppointmentId.HasValue || a.Id != excludeAppointmentId.Value))
            .Where(a => a.StartTime < endTime && request.StartTime < a.EndTime)
            .FirstOrDefaultAsync();

        if (vetConflict is not null)
        {
            return new(false,
                $"Çakışma tespit edildi: {vet.Title} {vet.FullName} hekiminin {request.AppointmentDate:dd.MM.yyyy} tarihinde {vetConflict.StartTime:hh\\:mm} - {vetConflict.EndTime:hh\\:mm} arasında başka bir randevusu bulunmaktadır. Seçtiğiniz '{service.Name}' hizmeti {service.DurationMinutes} dakika sürmektedir ({request.StartTime:hh\\:mm} - {endTime:hh\\:mm}).",
                null, 409);
        }

        // 9. Check Pet Appointment Conflict
        var petConflict = await _context.Appointments
            .Where(a => a.PetId == pet.Id
                        && a.AppointmentDate == request.AppointmentDate
                        && a.Status != AppointmentStatus.Rejected
                        && a.Status != AppointmentStatus.Cancelled
                        && (!excludeAppointmentId.HasValue || a.Id != excludeAppointmentId.Value))
            .Where(a => a.StartTime < endTime && request.StartTime < a.EndTime)
            .FirstOrDefaultAsync();

        if (petConflict is not null)
        {
            return new(false,
                $"'{pet.Name}' için {request.AppointmentDate:dd.MM.yyyy} tarihinde {petConflict.StartTime:hh\\:mm} - {petConflict.EndTime:hh\\:mm} arasında zaten bir randevu mevcuttur.",
                null, 409);
        }

        return new(true, "Uygun.", (pet, service, vet, endTime), 200);
    }

    private async Task<bool> CanViewAppointmentAsync(Appointment appointment, string userId, bool isAdmin, bool isVet)
    {
        if (isAdmin) return true;
        if (appointment.Pet?.OwnerId == userId) return true;
        if (isVet)
        {
            var vet = await _context.Veterinarians.FirstOrDefaultAsync(v => v.UserId == userId);
            if (vet is not null && appointment.VeterinarianId == vet.Id)
                return true;
        }
        return false;
    }

    private static bool CanManageApproval(Appointment appointment, string userId, bool isAdmin, bool isVet)
    {
        if (isAdmin) return true;
        if (isVet && appointment.Veterinarian?.UserId == userId) return true;
        return false;
    }

    public static AppointmentDto MapToDto(Appointment a) => new(
        a.Id,
        a.PetId,
        a.Pet?.Name ?? "",
        a.Pet?.Owner?.FullName ?? "",
        a.ClinicServiceId,
        a.ClinicService?.Name ?? "",
        a.ClinicService?.Clinic?.Name ?? "",
        a.VeterinarianId,
        a.Veterinarian is not null ? $"{a.Veterinarian.Title} {a.Veterinarian.FullName}" : "",
        a.AppointmentDate,
        a.StartTime.ToString(@"hh\:mm"),
        a.EndTime.ToString(@"hh\:mm"),
        a.DurationMinutes,
        a.Price,
        TurkishHelper.GetStatusText(a.Status),
        a.OwnerNotes,
        a.ExaminationNote,
        a.RejectionReason);
}
