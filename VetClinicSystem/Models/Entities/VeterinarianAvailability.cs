using System.ComponentModel.DataAnnotations;

namespace VetClinicSystem.Models.Entities;

public class VeterinarianAvailability
{
    public int Id { get; set; }

    [Required]
    public int VeterinarianId { get; set; }

    [Required(ErrorMessage = "Gün seçimi zorunludur.")]
    [Display(Name = "Gün")]
    public DayOfWeek DayOfWeek { get; set; }

    [Required(ErrorMessage = "Başlangıç saati zorunludur.")]
    [Display(Name = "Başlangıç Saati")]
    public TimeSpan StartTime { get; set; } = new(9, 0, 0);

    [Required(ErrorMessage = "Bitiş saati zorunludur.")]
    [Display(Name = "Bitiş Saati")]
    public TimeSpan EndTime { get; set; } = new(17, 0, 0);

    [Display(Name = "Müsait")]
    public bool IsAvailable { get; set; } = true;

    public Veterinarian? Veterinarian { get; set; }
}
