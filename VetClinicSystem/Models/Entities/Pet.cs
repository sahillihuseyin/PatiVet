using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace VetClinicSystem.Models.Entities;

public class Pet
{
    public int Id { get; set; }

    [Required]
    public string OwnerId { get; set; } = string.Empty;

    [Required(ErrorMessage = "Evcil hayvan adı zorunludur.")]
    [StringLength(80, MinimumLength = 1, ErrorMessage = "Evcil hayvan adı 1 ile 80 karakter arasında olmalıdır.")]
    [Display(Name = "Ad")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Tür zorunludur.")]
    [StringLength(50)]
    [Display(Name = "Tür")]
    public string Species { get; set; } = string.Empty;

    [Required(ErrorMessage = "Irk zorunludur.")]
    [StringLength(80)]
    [Display(Name = "Irk")]
    public string Breed { get; set; } = string.Empty;

    [Required(ErrorMessage = "Doğum tarihi zorunludur.")]
    [DataType(DataType.Date)]
    [Display(Name = "Doğum Tarihi")]
    public DateOnly BirthDate { get; set; } = DateOnly.FromDateTime(DateTime.Today.AddYears(-1));

    [Required(ErrorMessage = "Kilo bilgisi zorunludur.")]
    [Range(0.05, 150, ErrorMessage = "Kilo 0.05 ile 150 kg arasında olmalıdır.")]
    [Column(TypeName = "decimal(5,2)")]
    [Display(Name = "Kilo (kg)")]
    public decimal WeightKg { get; set; }

    [StringLength(20)]
    [Display(Name = "Cinsiyet")]
    public string Gender { get; set; } = "Belirtilmedi";

    [StringLength(260)]
    [Display(Name = "Fotoğraf")]
    public string? PhotoPath { get; set; }

    [StringLength(500)]
    [Display(Name = "Notlar / Alerjiler")]
    public string? Notes { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ApplicationUser? Owner { get; set; }
    public ICollection<VaccinationRecord> Vaccinations { get; set; } = new List<VaccinationRecord>();
    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
}
