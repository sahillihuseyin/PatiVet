using System.ComponentModel.DataAnnotations;

namespace VetClinicSystem.Models.DTOs;

public record ServiceResult<T>(bool Success, string Message, T? Data = default, int StatusCode = 200);

public record ClinicServiceDto(
    int Id,
    int ClinicId,
    string ClinicName,
    string Name,
    string Category,
    int DurationMinutes,
    decimal Price,
    string? Description);

public record VeterinarianDto(
    int Id,
    int ClinicId,
    string ClinicName,
    string Title,
    string FullName,
    string Specializations,
    string? LicenseNumber,
    IReadOnlyList<string> Services,
    IReadOnlyList<AvailabilitySlotDto> WeeklySchedule);

public record AvailabilitySlotDto(
    string DayName,
    DayOfWeek DayOfWeek,
    string StartTime,
    string EndTime);

public record AvailableVeterinarianSlotsDto(
    int VeterinarianId,
    string VeterinarianName,
    string ClinicName,
    string Specializations,
    string ServiceName,
    int DurationMinutes,
    decimal Price,
    DateOnly Date,
    IReadOnlyList<string> FreeTimeSlots);

public record PetSummaryDto(
    int Id,
    string Name,
    string Species,
    string Breed,
    DateOnly BirthDate,
    decimal WeightKg,
    string Gender,
    string OwnerName);

public record VaccinationItemDto(
    int Id,
    string VaccineName,
    DateOnly AdministeredDate,
    DateOnly? NextDueDate,
    bool IsUpcoming,
    bool IsOverdue,
    int? DaysUntilNextDose,
    string? VeterinarianName,
    string? Notes);

public record PetVaccinationScheduleDto(
    int PetId,
    string PetName,
    string Species,
    string Breed,
    IReadOnlyList<VaccinationItemDto> PastVaccinations,
    IReadOnlyList<VaccinationItemDto> UpcomingVaccinations);

public record AppointmentDto(
    int Id,
    int PetId,
    string PetName,
    string OwnerName,
    int ClinicServiceId,
    string ServiceName,
    string ClinicName,
    int VeterinarianId,
    string VeterinarianName,
    DateOnly AppointmentDate,
    string StartTime,
    string EndTime,
    int DurationMinutes,
    decimal Price,
    string Status,
    string? OwnerNotes,
    string? ExaminationNote,
    string? RejectionReason);

public class CreateAppointmentRequestDto
{
    [Required(ErrorMessage = "Evcil hayvan seçimi zorunludur.")]
    public int PetId { get; set; }

    [Required(ErrorMessage = "Hizmet seçimi zorunludur.")]
    public int ClinicServiceId { get; set; }

    [Required(ErrorMessage = "Veteriner hekim seçimi zorunludur.")]
    public int VeterinarianId { get; set; }

    [Required(ErrorMessage = "Randevu tarihi zorunludur.")]
    public DateOnly AppointmentDate { get; set; }

    [Required(ErrorMessage = "Randevu saati zorunludur.")]
    public TimeSpan StartTime { get; set; }

    [StringLength(500)]
    public string? OwnerNotes { get; set; }
}

public record ServiceRevenueReportItemDto(
    int ServiceId,
    string ServiceName,
    string Category,
    string ClinicName,
    int TotalAppointments,
    int CompletedAppointments,
    int ApprovedAppointments,
    int PendingAppointments,
    decimal ConfirmedRevenue,
    decimal TotalScheduledRevenue);

public record ServiceRevenueReportDto(
    DateOnly? StartDate,
    DateOnly? EndDate,
    int TotalAppointmentCount,
    decimal TotalConfirmedRevenue,
    IReadOnlyList<ServiceRevenueReportItemDto> Items);

public record DashboardSummaryDto(
    int ClinicCount,
    int ServiceCount,
    int VeterinarianCount,
    int PetCount,
    int TotalAppointments,
    int PendingAppointments,
    int ApprovedAppointments,
    int CompletedAppointments,
    decimal TotalRevenue,
    int UpcomingVaccinationsNext30Days);
