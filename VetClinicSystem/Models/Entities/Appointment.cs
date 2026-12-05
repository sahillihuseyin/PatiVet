using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using VetClinicSystem.Models.Enums;

namespace VetClinicSystem.Models.Entities;

public class Appointment
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Evcil hayvan seçimi zorunludur.")]
    [Display(Name = "Evcil Hayvan")]
    public int PetId { get; set; }

    [Required(ErrorMessage = "Hizmet seçimi zorunludur.")]
    [Display(Name = "Hizmet")]
    public int ClinicServiceId { get; set; }

    [Required(ErrorMessage = "Veteriner hekim seçimi zorunludur.")]
    [Display(Name = "Veteriner Hekim")]
    public int VeterinarianId { get; set; }

    [Required(ErrorMessage = "Randevu tarihi zorunludur.")]
    [DataType(DataType.Date)]
    [Display(Name = "Randevu Tarihi")]
    public DateOnly AppointmentDate { get; set; }

    [Required(ErrorMessage = "Başlangıç saati zorunludur.")]
    [Display(Name = "Başlangıç Saati")]
    public TimeSpan StartTime { get; set; }

    [Display(Name = "Bitiş Saati")]
    public TimeSpan EndTime { get; set; }

    [Range(10, 300)]
    [Display(Name = "Süre (Dakika)")]
    public int DurationMinutes { get; set; }

    [Column(TypeName = "decimal(10,2)")]
    [Display(Name = "Ücret (₺)")]
    public decimal Price { get; set; }

    [Display(Name = "Durum")]
    public AppointmentStatus Status { get; set; } = AppointmentStatus.Pending;

    [StringLength(500)]
    [Display(Name = "Hayvan Sahibi Notu")]
    public string? OwnerNotes { get; set; }

    [StringLength(1500)]
    [Display(Name = "Hekim Muayene Notu")]
    public string? ExaminationNote { get; set; }

    [StringLength(400)]
    [Display(Name = "Ret / İptal Sebebi")]
    public string? RejectionReason { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public Pet? Pet { get; set; }
    public ClinicService? ClinicService { get; set; }
    public Veterinarian? Veterinarian { get; set; }
}
