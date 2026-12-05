using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace VetClinicSystem.Models.Entities;

public class ApplicationUser : IdentityUser
{
    [Required(ErrorMessage = "Ad Soyad alanı zorunludur.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Ad Soyad 2 ile 100 karakter arasında olmalıdır.")]
    [Display(Name = "Ad Soyad")]
    public string FullName { get; set; } = string.Empty;

    [StringLength(250, ErrorMessage = "Adres en fazla 250 karakter olabilir.")]
    [Display(Name = "Adres")]
    public string? Address { get; set; }

    /// <summary>
    /// SHA-256 hash of the user's personal MCP / REST API Bearer token.
    /// Plaintext token is never persisted to the database.
    /// </summary>
    [StringLength(128)]
    public string? McpApiKeyHash { get; set; }

    public DateTime? McpApiKeyCreatedAt { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<Pet> Pets { get; set; } = new List<Pet>();

    public Veterinarian? VeterinarianProfile { get; set; }
}
