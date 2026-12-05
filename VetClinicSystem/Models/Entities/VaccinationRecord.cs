using System.ComponentModel.DataAnnotations;

namespace VetClinicSystem.Models.Entities;

public class VaccinationRecord
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Evcil hayvan seçimi zorunludur.")]
    [Display(Name = "Evcil Hayvan")]
    public int PetId { get; set; }

    [Required(ErrorMessage = "Aşı adı zorunludur.")]
    [StringLength(120, MinimumLength = 2, ErrorMessage = "Aşı adı 2 ile 120 karakter arasında olmalıdır.")]
    [Display(Name = "Aşı Adı")]
    public string VaccineName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Yapıldığı tarih zorunludur.")]
    [DataType(DataType.Date)]
    [Display(Name = "Yapıldığı Tarih")]
    public DateOnly AdministeredDate { get; set; } = DateOnly.FromDateTime(DateTime.Today);

    [DataType(DataType.Date)]
    [Display(Name = "Bir Sonraki Doz Tarihi")]
    public DateOnly? NextDueDate { get; set; }

    [Display(Name = "Uygulayan Hekim")]
    public int? VeterinarianId { get; set; }

    [StringLength(400)]
    [Display(Name = "Notlar")]
    public string? Notes { get; set; }

    public Pet? Pet { get; set; }
    public Veterinarian? Veterinarian { get; set; }
}
