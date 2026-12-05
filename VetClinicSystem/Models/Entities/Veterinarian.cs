using System.ComponentModel.DataAnnotations;

namespace VetClinicSystem.Models.Entities;

public class Veterinarian
{
    public int Id { get; set; }

    [Display(Name = "Bağlı Kullanıcı Hesabı")]
    public string? UserId { get; set; }

    [Required(ErrorMessage = "Klinik seçimi zorunludur.")]
    [Display(Name = "Klinik")]
    public int ClinicId { get; set; }

    [Required(ErrorMessage = "Unvan zorunludur.")]
    [StringLength(50)]
    [Display(Name = "Unvan")]
    public string Title { get; set; } = "Vet. Hek.";

    [Required(ErrorMessage = "Ad Soyad zorunludur.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Ad Soyad 2 ile 100 karakter arasında olmalıdır.")]
    [Display(Name = "Ad Soyad")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Uzmanlık alanları zorunludur.")]
    [StringLength(250)]
    [Display(Name = "Uzmanlık Alanları")]
    public string Specializations { get; set; } = string.Empty;

    [StringLength(50)]
    [Display(Name = "Diploma / Sicil No")]
    public string? LicenseNumber { get; set; }

    [StringLength(600)]
    [Display(Name = "Özgeçmiş")]
    public string? Biography { get; set; }

    [Display(Name = "Aktif")]
    public bool IsActive { get; set; } = true;

    public ApplicationUser? User { get; set; }
    public Clinic? Clinic { get; set; }
    public ICollection<VeterinarianService> VeterinarianServices { get; set; } = new List<VeterinarianService>();
    public ICollection<VeterinarianAvailability> Availabilities { get; set; } = new List<VeterinarianAvailability>();
    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
    public ICollection<VaccinationRecord> AdministeredVaccinations { get; set; } = new List<VaccinationRecord>();
}
