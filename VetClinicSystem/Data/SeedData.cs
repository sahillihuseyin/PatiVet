using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetClinicSystem.Models.Entities;
using VetClinicSystem.Models.Enums;

namespace VetClinicSystem.Data;

public static class SeedData
{
    public static async Task InitializeAsync(IServiceProvider serviceProvider)
    {
        using var scope = serviceProvider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var configuration = scope.ServiceProvider.GetRequiredService<IConfiguration>();

        await context.Database.MigrateAsync();

        // 1. Roles
        string[] roles = [RoleNames.Admin, RoleNames.Veterinarian, RoleNames.Member];
        foreach (var role in roles)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new IdentityRole(role));
            }
        }

        // 2. Admin User (b241200063@sakarya.edu.tr / sau)
        var adminEmail = configuration["SeedSettings:AdminEmail"] ?? "b241200063@sakarya.edu.tr";
        var adminPassword = configuration["SeedSettings:AdminPassword"] ?? "sau";
        var adminUser = await EnsureUserAsync(userManager, adminEmail, "Hüseyin Sahillioğulları (Admin)", adminPassword, RoleNames.Admin, "0555 000 00 01", "Sakarya Üniversitesi Kampüsü");

        // 3. Veterinarian Users
        var vetUser1 = await EnsureUserAsync(userManager, "dr.ayse@pativet.local", "Dr. Ayşe Yılmaz", "sau", RoleNames.Veterinarian, "0532 100 10 01", "Serdivan, Sakarya");
        var vetUser2 = await EnsureUserAsync(userManager, "dr.mehmet@pativet.local", "Dr. Mehmet Demir", "sau", RoleNames.Veterinarian, "0532 100 10 02", "Serdivan, Sakarya");
        var vetUser3 = await EnsureUserAsync(userManager, "dr.zeynep@pativet.local", "Dr. Zeynep Kaya", "sau", RoleNames.Veterinarian, "0532 100 10 03", "Adapazarı, Sakarya");

        // 4. Member Users (Pet Owners)
        var member1 = await EnsureUserAsync(userManager, "ahmet.yilmaz@example.com", "Ahmet Yılmaz", "sau", RoleNames.Member, "0533 200 20 01", "İstiklal Mah. Serdivan, Sakarya");
        var member2 = await EnsureUserAsync(userManager, "elif.demir@example.com", "Elif Demir", "sau", RoleNames.Member, "0533 200 20 02", "Çark Caddesi Adapazarı, Sakarya");

        // 5. Seed Clinics & Domain Data only if empty
        if (await context.Clinics.AnyAsync())
            return;

        var clinic1 = new Clinic
        {
            Name = "PatiVet Serdivan Merkez Kliniği",
            Address = "Arabacıalanı Mah. Mehmet Akif Ersoy Cad. No:42, Serdivan / Sakarya",
            Phone = "0264 211 10 20",
            Email = "serdivan@pativet.local",
            Description = "Küçük hayvan, cerrahi, diş sağlığı ve acil veterinerlik hizmetleri sunan merkez kliniğimiz.",
            OpeningTime = new TimeSpan(9, 0, 0),
            ClosingTime = new TimeSpan(19, 0, 0),
            WorkingDays = "Pazartesi - Cumartesi",
            IsActive = true
        };

        var clinic2 = new Clinic
        {
            Name = "PatiVet Adapazarı Şube Kliniği",
            Address = "Semerciler Mah. Çark Cad. No:118, Adapazarı / Sakarya",
            Phone = "0264 277 30 40",
            Email = "adapazari@pativet.local",
            Description = "Egzotik hayvan, dermatoloji, aşı takibi ve pet bakım hizmetleri sunan şube kliniğimiz.",
            OpeningTime = new TimeSpan(9, 0, 0),
            ClosingTime = new TimeSpan(18, 0, 0),
            WorkingDays = "Pazartesi - Cuma",
            IsActive = true
        };

        context.Clinics.AddRange(clinic1, clinic2);
        await context.SaveChangesAsync();

        // 6. Clinic Services
        var services = new List<ClinicService>
        {
            new() { ClinicId = clinic1.Id, Name = "Genel Muayene", Category = "Muayene", Description = "Kapsamlı fiziksel muayene, ateş ve kalp-akciğer dinlemesi.", DurationMinutes = 30, Price = 650m, IsActive = true },
            new() { ClinicId = clinic1.Id, Name = "Aşı Uygulaması", Category = "Aşı", Description = "Kuduz, karma, lösemi ve iç-dış parazit aşı uygulamaları.", DurationMinutes = 20, Price = 550m, IsActive = true },
            new() { ClinicId = clinic1.Id, Name = "Kısırlaştırma Operasyonu", Category = "Cerrahi", Description = "Genel anestezi altında steril kısırlaştırma cerrahisi ve operasyon sonrası bakım.", DurationMinutes = 90, Price = 4200m, IsActive = true },
            new() { ClinicId = clinic1.Id, Name = "Diş Taşı Temizliği", Category = "Diş Bakımı", Description = "Ultrasonik cihaz ile ağız ve diş taşı temizliği.", DurationMinutes = 45, Price = 1800m, IsActive = true },
            new() { ClinicId = clinic1.Id, Name = "Tıraş ve Bakım", Category = "Bakım & Tıraş", Description = "Hijyenik tıraş, tırnak kesimi, kulak temizliği ve banyo.", DurationMinutes = 60, Price = 950m, IsActive = true },
            new() { ClinicId = clinic2.Id, Name = "Dermatoloji Muayenesi", Category = "Muayene", Description = "Deri hastalıkları, alerji testi ve tüy dökülmesi tedavisi.", DurationMinutes = 30, Price = 800m, IsActive = true },
            new() { ClinicId = clinic2.Id, Name = "Egzotik Hayvan Muayenesi", Category = "Egzotik", Description = "Kuş, tavşan, hamster ve sürüngenler için uzman muayene.", DurationMinutes = 30, Price = 750m, IsActive = true },
            new() { ClinicId = clinic2.Id, Name = "Şube Aşı Uygulaması", Category = "Aşı", Description = "Adapazarı şubesinde koruyucu aşı uygulaması ve pasaport işleme.", DurationMinutes = 20, Price = 550m, IsActive = true }
        };

        context.ClinicServices.AddRange(services);
        await context.SaveChangesAsync();

        // 7. Veterinarians
        var vet1 = new Veterinarian
        {
            UserId = vetUser1.Id,
            ClinicId = clinic1.Id,
            Title = "Uzm. Vet. Hek.",
            FullName = "Ayşe Yılmaz",
            Specializations = "Küçük Hayvan, Dahiliye, Diş Bakımı",
            LicenseNumber = "TR-54-1024",
            Biography = "10 yıllık küçük hayvan dahiliye ve koruyucu hekimlik deneyimi.",
            IsActive = true
        };

        var vet2 = new Veterinarian
        {
            UserId = vetUser2.Id,
            ClinicId = clinic1.Id,
            Title = "Op. Vet. Hek.",
            FullName = "Mehmet Demir",
            Specializations = "Cerrahi, Ortopedi, Küçük Hayvan",
            LicenseNumber = "TR-54-1089",
            Biography = "Yumuşak doku cerrahisi ve ortopedi alanında uzman veteriner hekim.",
            IsActive = true
        };

        var vet3 = new Veterinarian
        {
            UserId = vetUser3.Id,
            ClinicId = clinic2.Id,
            Title = "Uzm. Vet. Hek.",
            FullName = "Zeynep Kaya",
            Specializations = "Egzotik Hayvan, Dermatoloji, Küçük Hayvan",
            LicenseNumber = "TR-54-1142",
            Biography = "Egzotik hayvan sağlığı ve veteriner dermatoloji alanında uzman.",
            IsActive = true
        };

        context.Veterinarians.AddRange(vet1, vet2, vet3);
        await context.SaveChangesAsync();

        // 8. Veterinarian Services (Many-to-Many)
        context.VeterinarianServices.AddRange(
            // Dr. Ayşe: Genel Muayene, Aşı, Diş Temizliği, Tıraş ve Bakım
            new VeterinarianService { VeterinarianId = vet1.Id, ClinicServiceId = services[0].Id },
            new VeterinarianService { VeterinarianId = vet1.Id, ClinicServiceId = services[1].Id },
            new VeterinarianService { VeterinarianId = vet1.Id, ClinicServiceId = services[3].Id },
            new VeterinarianService { VeterinarianId = vet1.Id, ClinicServiceId = services[4].Id },
            // Dr. Mehmet: Genel Muayene, Aşı, Kısırlaştırma, Diş Temizliği
            new VeterinarianService { VeterinarianId = vet2.Id, ClinicServiceId = services[0].Id },
            new VeterinarianService { VeterinarianId = vet2.Id, ClinicServiceId = services[1].Id },
            new VeterinarianService { VeterinarianId = vet2.Id, ClinicServiceId = services[2].Id },
            new VeterinarianService { VeterinarianId = vet2.Id, ClinicServiceId = services[3].Id },
            // Dr. Zeynep (Clinic 2): Dermatoloji, Egzotik, Şube Aşı
            new VeterinarianService { VeterinarianId = vet3.Id, ClinicServiceId = services[5].Id },
            new VeterinarianService { VeterinarianId = vet3.Id, ClinicServiceId = services[6].Id },
            new VeterinarianService { VeterinarianId = vet3.Id, ClinicServiceId = services[7].Id }
        );

        // 9. Veterinarian Availabilities
        var weekdays = new[] { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday };
        foreach (var day in weekdays)
        {
            context.VeterinarianAvailabilities.Add(new VeterinarianAvailability
            {
                VeterinarianId = vet1.Id, DayOfWeek = day, StartTime = new TimeSpan(9, 0, 0), EndTime = new TimeSpan(17, 30, 0), IsAvailable = true
            });
            context.VeterinarianAvailabilities.Add(new VeterinarianAvailability
            {
                VeterinarianId = vet2.Id, DayOfWeek = day, StartTime = new TimeSpan(10, 0, 0), EndTime = new TimeSpan(18, 30, 0), IsAvailable = true
            });
            context.VeterinarianAvailabilities.Add(new VeterinarianAvailability
            {
                VeterinarianId = vet3.Id, DayOfWeek = day, StartTime = new TimeSpan(9, 0, 0), EndTime = new TimeSpan(17, 0, 0), IsAvailable = true
            });
        }

        // Saturday availability for Clinic 1 vets
        context.VeterinarianAvailabilities.Add(new VeterinarianAvailability
        {
            VeterinarianId = vet1.Id, DayOfWeek = DayOfWeek.Saturday, StartTime = new TimeSpan(10, 0, 0), EndTime = new TimeSpan(15, 0, 0), IsAvailable = true
        });
        context.VeterinarianAvailabilities.Add(new VeterinarianAvailability
        {
            VeterinarianId = vet2.Id, DayOfWeek = DayOfWeek.Saturday, StartTime = new TimeSpan(10, 0, 0), EndTime = new TimeSpan(16, 0, 0), IsAvailable = true
        });

        await context.SaveChangesAsync();

        // 10. Pets (including Pamuk for the PDF scenario!)
        var today = DateOnly.FromDateTime(DateTime.Today);
        var pamuk = new Pet
        {
            OwnerId = member1.Id,
            Name = "Pamuk",
            Species = "Kedi",
            Breed = "British Shorthair",
            BirthDate = today.AddYears(-2).AddMonths(-3),
            WeightKg = 4.30m,
            Gender = "Dişi",
            Notes = "Sakin huylu, tavuklu mamaya hassasiyeti var."
        };

        var karabas = new Pet
        {
            OwnerId = member1.Id,
            Name = "Karabaş",
            Species = "Köpek",
            Breed = "Golden Retriever",
            BirthDate = today.AddYears(-3).AddMonths(-5),
            WeightKg = 28.50m,
            Gender = "Erkek",
            Notes = "Düzenli yürüyüş yapıyor, sağlıklı."
        };

        var limon = new Pet
        {
            OwnerId = member2.Id,
            Name = "Limon",
            Species = "Kuş",
            Breed = "Muhabbet Kuşu",
            BirthDate = today.AddYears(-1).AddMonths(-2),
            WeightKg = 0.06m,
            Gender = "Erkek",
            Notes = "Kanat kontrolü takipte."
        };

        var boncuk = new Pet
        {
            OwnerId = member2.Id,
            Name = "Boncuk",
            Species = "Kedi",
            Breed = "Tekir",
            BirthDate = today.AddYears(-4),
            WeightKg = 5.10m,
            Gender = "Dişi",
            Notes = "Kısırlaştırılmış."
        };

        context.Pets.AddRange(pamuk, karabas, limon, boncuk);
        await context.SaveChangesAsync();

        // 11. Vaccination Records (past + upcoming)
        context.VaccinationRecords.AddRange(
            new VaccinationRecord
            {
                PetId = pamuk.Id,
                VaccineName = "Kuduz Aşısı",
                AdministeredDate = today.AddMonths(-11),
                NextDueDate = today.AddDays(18),
                VeterinarianId = vet1.Id,
                Notes = "İlk yıllık doz tamamlandı, yan etki gözlenmedi."
            },
            new VaccinationRecord
            {
                PetId = pamuk.Id,
                VaccineName = "Karma Aşı (FVRCP)",
                AdministeredDate = today.AddMonths(-10),
                NextDueDate = today.AddDays(45),
                VeterinarianId = vet1.Id,
                Notes = "Yıllık tekrar dozu planlandı."
            },
            new VaccinationRecord
            {
                PetId = pamuk.Id,
                VaccineName = "İç-Dış Parazit",
                AdministeredDate = today.AddMonths(-2),
                NextDueDate = today.AddDays(10),
                VeterinarianId = vet1.Id,
                Notes = "2 ayda bir tekrar önerilir."
            },
            new VaccinationRecord
            {
                PetId = karabas.Id,
                VaccineName = "Köpek Karma Aşısı (DHPPi)",
                AdministeredDate = today.AddMonths(-8),
                NextDueDate = today.AddMonths(4),
                VeterinarianId = vet2.Id,
                Notes = "Sorunsuz uygulandı."
            },
            new VaccinationRecord
            {
                PetId = boncuk.Id,
                VaccineName = "Lösemi Aşısı (FeLV)",
                AdministeredDate = today.AddMonths(-11),
                NextDueDate = today.AddDays(22),
                VeterinarianId = vet3.Id,
                Notes = "Adapazarı şubesinde uygulandı."
            }
        );

        // 12. Appointments (Completed with examination note, Approved, Pending)
        var nextWorkday = GetNextWorkday(today.AddDays(1));
        var nextWorkday2 = GetNextWorkday(nextWorkday.AddDays(1));

        context.Appointments.AddRange(
            new Appointment
            {
                PetId = pamuk.Id,
                ClinicServiceId = services[0].Id,
                VeterinarianId = vet1.Id,
                AppointmentDate = today.AddDays(-12),
                StartTime = new TimeSpan(10, 0, 0),
                EndTime = new TimeSpan(10, 30, 0),
                DurationMinutes = services[0].DurationMinutes,
                Price = services[0].Price,
                Status = AppointmentStatus.Completed,
                OwnerNotes = "Genel kontrol ve kilo takibi.",
                ExaminationNote = "Vücut ısısı 38.4°C, kalp ve solunum sesleri normal. Diş etleri sağlıklı. 6 ay sonra kontrol önerildi."
            },
            new Appointment
            {
                PetId = karabas.Id,
                ClinicServiceId = services[3].Id,
                VeterinarianId = vet2.Id,
                AppointmentDate = today.AddDays(-5),
                StartTime = new TimeSpan(11, 0, 0),
                EndTime = new TimeSpan(11, 45, 0),
                DurationMinutes = services[3].DurationMinutes,
                Price = services[3].Price,
                Status = AppointmentStatus.Completed,
                OwnerNotes = "Ağız kokusu şikayeti ile diş temizliği.",
                ExaminationNote = "Ultrasonik diş taşı temizliği tamamlandı. Diş eti iltihabı hafif düzeyde, 5 gün ağız bakım jeli önerildi."
            },
            new Appointment
            {
                PetId = pamuk.Id,
                ClinicServiceId = services[1].Id,
                VeterinarianId = vet1.Id,
                AppointmentDate = nextWorkday,
                StartTime = new TimeSpan(10, 0, 0),
                EndTime = new TimeSpan(10, 20, 0),
                DurationMinutes = services[1].DurationMinutes,
                Price = services[1].Price,
                Status = AppointmentStatus.Approved,
                OwnerNotes = "Yaklaşan kuduz aşısı randevusu."
            },
            new Appointment
            {
                PetId = karabas.Id,
                ClinicServiceId = services[4].Id,
                VeterinarianId = vet1.Id,
                AppointmentDate = nextWorkday,
                StartTime = new TimeSpan(14, 0, 0),
                EndTime = new TimeSpan(15, 0, 0),
                DurationMinutes = services[4].DurationMinutes,
                Price = services[4].Price,
                Status = AppointmentStatus.Pending,
                OwnerNotes = "Yazlık tıraş ve tırnak bakımı."
            },
            new Appointment
            {
                PetId = limon.Id,
                ClinicServiceId = services[6].Id,
                VeterinarianId = vet3.Id,
                AppointmentDate = nextWorkday2,
                StartTime = new TimeSpan(11, 0, 0),
                EndTime = new TimeSpan(11, 30, 0),
                DurationMinutes = services[6].DurationMinutes,
                Price = services[6].Price,
                Status = AppointmentStatus.Pending,
                OwnerNotes = "Tüy dökülmesi kontrolü."
            }
        );

        await context.SaveChangesAsync();
    }

    private static DateOnly GetNextWorkday(DateOnly date)
    {
        while (date.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
        {
            date = date.AddDays(1);
        }
        return date;
    }

    private static async Task<ApplicationUser> EnsureUserAsync(
        UserManager<ApplicationUser> userManager,
        string email,
        string fullName,
        string password,
        string role,
        string phone,
        string address)
    {
        var user = await userManager.FindByEmailAsync(email);
        if (user is null)
        {
            user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                FullName = fullName,
                PhoneNumber = phone,
                Address = address,
                EmailConfirmed = true
            };

            var result = await userManager.CreateAsync(user, password);
            if (!result.Succeeded)
            {
                var errors = string.Join(", ", result.Errors.Select(e => e.Description));
                throw new InvalidOperationException($"Kullanıcı oluşturulamadı ({email}): {errors}");
            }
        }

        if (!await userManager.IsInRoleAsync(user, role))
        {
            await userManager.AddToRoleAsync(user, role);
        }

        return user;
    }
}
