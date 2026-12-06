using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using VetClinicSystem.Models.Entities;

namespace VetClinicSystem.Data;

public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<Clinic> Clinics => Set<Clinic>();
    public DbSet<ClinicService> ClinicServices => Set<ClinicService>();
    public DbSet<Veterinarian> Veterinarians => Set<Veterinarian>();
    public DbSet<VeterinarianService> VeterinarianServices => Set<VeterinarianService>();
    public DbSet<VeterinarianAvailability> VeterinarianAvailabilities => Set<VeterinarianAvailability>();
    public DbSet<Pet> Pets => Set<Pet>();
    public DbSet<VaccinationRecord> VaccinationRecords => Set<VaccinationRecord>();
    public DbSet<Appointment> Appointments => Set<Appointment>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        // Composite PK for many-to-many Veterinarian <-> ClinicService
        builder.Entity<VeterinarianService>()
            .HasKey(vs => new { vs.VeterinarianId, vs.ClinicServiceId });

        builder.Entity<VeterinarianService>()
            .HasOne(vs => vs.Veterinarian)
            .WithMany(v => v.VeterinarianServices)
            .HasForeignKey(vs => vs.VeterinarianId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<VeterinarianService>()
            .HasOne(vs => vs.ClinicService)
            .WithMany(s => s.VeterinarianServices)
            .HasForeignKey(vs => vs.ClinicServiceId)
            .OnDelete(DeleteBehavior.Restrict);

        // Clinic -> ClinicServices
        builder.Entity<ClinicService>()
            .HasOne(s => s.Clinic)
            .WithMany(c => c.Services)
            .HasForeignKey(s => s.ClinicId)
            .OnDelete(DeleteBehavior.Restrict);

        // Clinic -> Veterinarians
        builder.Entity<Veterinarian>()
            .HasOne(v => v.Clinic)
            .WithMany(c => c.Veterinarians)
            .HasForeignKey(v => v.ClinicId)
            .OnDelete(DeleteBehavior.Restrict);

        // ApplicationUser <-> Veterinarian (1-to-0..1)
        builder.Entity<Veterinarian>()
            .HasOne(v => v.User)
            .WithOne(u => u.VeterinarianProfile)
            .HasForeignKey<Veterinarian>(v => v.UserId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.Entity<Veterinarian>()
            .HasIndex(v => v.UserId)
            .IsUnique()
            .HasFilter("[UserId] IS NOT NULL");

        // Veterinarian -> Availabilities
        builder.Entity<VeterinarianAvailability>()
            .HasOne(a => a.Veterinarian)
            .WithMany(v => v.Availabilities)
            .HasForeignKey(a => a.VeterinarianId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<VeterinarianAvailability>()
            .HasIndex(a => new { a.VeterinarianId, a.DayOfWeek })
            .IsUnique();

        // Pet -> Owner
        builder.Entity<Pet>()
            .HasOne(p => p.Owner)
            .WithMany(u => u.Pets)
            .HasForeignKey(p => p.OwnerId)
            .OnDelete(DeleteBehavior.Cascade);

        // VaccinationRecord -> Pet & Veterinarian
        builder.Entity<VaccinationRecord>()
            .HasOne(v => v.Pet)
            .WithMany(p => p.Vaccinations)
            .HasForeignKey(v => v.PetId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<VaccinationRecord>()
            .HasOne(v => v.Veterinarian)
            .WithMany(vet => vet.AdministeredVaccinations)
            .HasForeignKey(v => v.VeterinarianId)
            .OnDelete(DeleteBehavior.SetNull);

        // Appointment relationships (Restrict avoids SQL Server multiple cascade paths)
        builder.Entity<Appointment>()
            .HasOne(a => a.Pet)
            .WithMany(p => p.Appointments)
            .HasForeignKey(a => a.PetId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<Appointment>()
            .HasOne(a => a.ClinicService)
            .WithMany(s => s.Appointments)
            .HasForeignKey(a => a.ClinicServiceId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Appointment>()
            .HasOne(a => a.Veterinarian)
            .WithMany(v => v.Appointments)
            .HasForeignKey(a => a.VeterinarianId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Appointment>()
            .HasIndex(a => new { a.VeterinarianId, a.AppointmentDate, a.StartTime });

        builder.Entity<ApplicationUser>()
            .HasIndex(u => u.McpApiKeyHash)
            .IsUnique()
            .HasFilter("[McpApiKeyHash] IS NOT NULL");
    }
}
