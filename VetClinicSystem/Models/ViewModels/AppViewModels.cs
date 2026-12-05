using System.ComponentModel.DataAnnotations;
using VetClinicSystem.Models.Entities;
using VetClinicSystem.Models.Enums;

namespace VetClinicSystem.Models.ViewModels;

public class RegisterViewModel
{
    [Required(ErrorMessage = "Ad Soyad alanı zorunludur.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Ad Soyad 2 ile 100 karakter arasında olmalıdır.")]
    [Display(Name = "Ad Soyad")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "E-posta alanı zorunludur.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz.")]
    [Display(Name = "E-Posta")]
    public string Email { get; set; } = string.Empty;

    [Phone(ErrorMessage = "Geçerli bir telefon numarası giriniz.")]
    [Display(Name = "Telefon")]
    public string? PhoneNumber { get; set; }

    [StringLength(250)]
    [Display(Name = "Adres")]
    public string? Address { get; set; }

    [Required(ErrorMessage = "Şifre zorunludur.")]
    [StringLength(100, MinimumLength = 3, ErrorMessage = "Şifre en az 3 karakter olmalıdır.")]
    [DataType(DataType.Password)]
    [Display(Name = "Şifre")]
    public string Password { get; set; } = string.Empty;

    [Required(ErrorMessage = "Şifre tekrarı zorunludur.")]
    [DataType(DataType.Password)]
    [Compare("Password", ErrorMessage = "Şifreler eşleşmiyor.")]
    [Display(Name = "Şifre Tekrar")]
    public string ConfirmPassword { get; set; } = string.Empty;
}

public class LoginViewModel
{
    [Required(ErrorMessage = "E-posta alanı zorunludur.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz.")]
    [Display(Name = "E-Posta")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Şifre zorunludur.")]
    [DataType(DataType.Password)]
    [Display(Name = "Şifre")]
    public string Password { get; set; } = string.Empty;

    [Display(Name = "Beni Hatırla")]
    public bool RememberMe { get; set; }
}

public class ProfileViewModel
{
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? PhoneNumber { get; set; }
    public string? Address { get; set; }
    public IList<string> Roles { get; set; } = new List<string>();
    public bool HasMcpToken { get; set; }
    public DateTime? McpTokenCreatedAt { get; set; }
    public string? NewlyGeneratedToken { get; set; }
    public string McpEndpointUrl { get; set; } = string.Empty;
}

public class PetFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Evcil hayvan adı zorunludur.")]
    [StringLength(80, MinimumLength = 1, ErrorMessage = "Ad 1 ile 80 karakter arasında olmalıdır.")]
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
    [Display(Name = "Kilo (kg)")]
    public decimal WeightKg { get; set; } = 4.0m;

    [Display(Name = "Cinsiyet")]
    public string Gender { get; set; } = "Dişi";

    [Display(Name = "Fotoğraf (İsteğe Bağlı)")]
    public IFormFile? PhotoFile { get; set; }

    public string? ExistingPhotoPath { get; set; }

    [StringLength(500)]
    [Display(Name = "Notlar / Alerjiler")]
    public string? Notes { get; set; }

    [Display(Name = "Sahibi")]
    public string? OwnerId { get; set; }
}

public class VeterinarianFormViewModel
{
    public int Id { get; set; }

    [Display(Name = "Bağlı Kullanıcı Hesabı (Veteriner Rolü)")]
    public string? UserId { get; set; }

    [Required(ErrorMessage = "Klinik seçimi zorunludur.")]
    [Display(Name = "Klinik")]
    public int ClinicId { get; set; }

    [Required(ErrorMessage = "Unvan zorunludur.")]
    [StringLength(50)]
    [Display(Name = "Unvan")]
    public string Title { get; set; } = "Vet. Hek.";

    [Required(ErrorMessage = "Ad Soyad zorunludur.")]
    [StringLength(100, MinimumLength = 2)]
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

    [Display(Name = "Verebildiği Hizmetler")]
    public List<int> SelectedServiceIds { get; set; } = new();

    public List<AvailabilityInputItem> Availabilities { get; set; } = new();

    // Optional new account creation when adding a veterinarian
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta giriniz.")]
    [Display(Name = "Yeni Veteriner Hesabı E-Posta (Opsiyonel)")]
    public string? NewAccountEmail { get; set; }

    [DataType(DataType.Password)]
    [Display(Name = "Yeni Hesap Şifresi (Opsiyonel)")]
    public string? NewAccountPassword { get; set; }
}

public class AvailabilityInputItem
{
    public DayOfWeek DayOfWeek { get; set; }
    public string DayName { get; set; } = string.Empty;
    public bool IsAvailable { get; set; }
    public TimeSpan StartTime { get; set; } = new(9, 0, 0);
    public TimeSpan EndTime { get; set; } = new(17, 0, 0);
}

public class AppointmentFormViewModel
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
    public DateOnly AppointmentDate { get; set; } = DateOnly.FromDateTime(DateTime.Today.AddDays(1));

    [Required(ErrorMessage = "Başlangıç saati zorunludur.")]
    [Display(Name = "Başlangıç Saati")]
    public TimeSpan StartTime { get; set; } = new(10, 0, 0);

    [StringLength(500)]
    [Display(Name = "Şikayet / Not")]
    public string? OwnerNotes { get; set; }

    public AppointmentStatus Status { get; set; } = AppointmentStatus.Pending;
}

public class CompleteAppointmentViewModel
{
    public int AppointmentId { get; set; }
    public string PetName { get; set; } = string.Empty;
    public string ServiceName { get; set; } = string.Empty;
    public DateOnly AppointmentDate { get; set; }
    public TimeSpan StartTime { get; set; }

    [Required(ErrorMessage = "Muayene notu girilmelidir.")]
    [StringLength(1500, MinimumLength = 5, ErrorMessage = "Muayene notu en az 5 karakter olmalıdır.")]
    [Display(Name = "Muayene Notu")]
    public string ExaminationNote { get; set; } = string.Empty;
}

public class HomeViewModel
{
    public int ClinicCount { get; set; }
    public int VeterinarianCount { get; set; }
    public int ServiceCount { get; set; }
    public List<Clinic> Clinics { get; set; } = new();
    public List<ClinicService> FeaturedServices { get; set; } = new();
    public List<Veterinarian> Veterinarians { get; set; } = new();
}
