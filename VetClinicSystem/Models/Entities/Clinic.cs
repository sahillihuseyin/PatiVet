using System.ComponentModel.DataAnnotations;

namespace VetClinicSystem.Models.Entities;

public class Clinic
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Klinik adı zorunludur.")]
    [StringLength(120, MinimumLength = 3, ErrorMessage = "Klinik adı 3 ile 120 karakter arasında olmalıdır.")]
    [Display(Name = "Klinik Adı")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Adres zorunludur.")]
    [StringLength(250, ErrorMessage = "Adres en fazla 250 karakter olabilir.")]
    [Display(Name = "Adres")]
    public string Address { get; set; } = string.Empty;

    [Required(ErrorMessage = "Telefon numarası zorunludur.")]
    [Phone(ErrorMessage = "Geçerli bir telefon numarası giriniz.")]
    [StringLength(25)]
    [Display(Name = "Telefon")]
    public string Phone { get; set; } = string.Empty;

    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz.")]
    [StringLength(120)]
    [Display(Name = "E-Posta")]
    public string? Email { get; set; }

    [StringLength(500)]
    [Display(Name = "Açıklama")]
    public string? Description { get; set; }

    [Required(ErrorMessage = "Açılış saati zorunludur.")]
    [Display(Name = "Açılış Saati")]
    public TimeSpan OpeningTime { get; set; } = new(9, 0, 0);

    [Required(ErrorMessage = "Kapanış saati zorunludur.")]
    [Display(Name = "Kapanış Saati")]
    public TimeSpan ClosingTime { get; set; } = new(18, 0, 0);

    [Required(ErrorMessage = "Çalışma günleri zorunludur.")]
    [StringLength(100)]
    [Display(Name = "Çalışma Günleri")]
    public string WorkingDays { get; set; } = "Pazartesi - Cumartesi";

    [Display(Name = "Aktif")]
    public bool IsActive { get; set; } = true;

    public ICollection<ClinicService> Services { get; set; } = new List<ClinicService>();
    public ICollection<Veterinarian> Veterinarians { get; set; } = new List<Veterinarian>();
}
