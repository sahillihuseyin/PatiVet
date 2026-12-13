using System.ComponentModel;
using System.Globalization;
using System.Security.Claims;
using System.Text.Encodings.Web;
using System.Text.Json;
using ModelContextProtocol.Server;
using VetClinicSystem.Data;
using VetClinicSystem.Services;

namespace VetClinicSystem.Mcp;

/// <summary>
/// MCP (Model Context Protocol) sunucu araçları.
/// Tüm iş kuralları için MVC ve REST API ile aynı servis katmanını kullanır.
/// Her araç yalnızca kimliği doğrulanmış kullanıcının kendi verisine erişir.
/// </summary>
[McpServerToolType]
public class VetClinicMcpTools
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    private readonly IClinicManagementService _clinicService;
    private readonly IAppointmentManagementService _appointmentService;
    private readonly IPetAndVaccinationService _petService;
    private readonly IHttpContextAccessor _httpContextAccessor;

    public VetClinicMcpTools(
        IClinicManagementService clinicService,
        IAppointmentManagementService appointmentService,
        IPetAndVaccinationService petService,
        IHttpContextAccessor httpContextAccessor)
    {
        _clinicService = clinicService;
        _appointmentService = appointmentService;
        _petService = petService;
        _httpContextAccessor = httpContextAccessor;
    }

    private (string UserId, bool IsAdmin, bool IsVet) GetAuthenticatedUser()
    {
        var user = _httpContextAccessor.HttpContext?.User;
        var userId = user?.FindFirstValue(ClaimTypes.NameIdentifier);
        if (user?.Identity?.IsAuthenticated != true || string.IsNullOrWhiteSpace(userId))
        {
            throw new UnauthorizedAccessException("Bu MCP aracını kullanmak için geçerli bir erişim anahtarı (Bearer Token) ile kimlik doğrulaması gereklidir.");
        }

        return (userId, user.IsInRole(RoleNames.Admin), user.IsInRole(RoleNames.Veterinarian));
    }

    [McpServerTool(Name = "hizmetleri_listele")]
    [Description("Kliniklerde sunulan aktif veterinerlik hizmetlerini (ID, klinik adı, kategori, süre, ücret) listeler.")]
    public async Task<string> ListServicesAsync(
        [Description("İsteğe bağlı: Yalnızca belirli bir kliniğin hizmetlerini getirmek için klinik ID'si.")] int? klinikId = null)
    {
        GetAuthenticatedUser();
        var services = await _clinicService.GetServiceDtosAsync(klinikId);
        return JsonSerializer.Serialize(new
        {
            basarili = true,
            toplam = services.Count,
            hizmetler = services
        }, JsonOptions);
    }

    [McpServerTool(Name = "hayvanlarim")]
    [Description("Giriş yapmış hayvan sahibinin kendi kayıtlı evcil hayvanlarını (ID, ad, tür, ırk, kilo) listeler.")]
    public async Task<string> GetMyPetsAsync()
    {
        var (userId, isAdmin, isVet) = GetAuthenticatedUser();
        var pets = await _petService.GetPetDtosForUserAsync(userId, isAdmin, isVet);
        return JsonSerializer.Serialize(new
        {
            basarili = true,
            toplam = pets.Count,
            hayvanlar = pets
        }, JsonOptions);
    }

    [McpServerTool(Name = "uygun_saatler")]
    [Description("Belirtilen hizmet ID ve tarih (YYYY-MM-DD) için o gün boş olan veteriner hekimleri ve uygun randevu saatlerini listeler.")]
    public async Task<string> GetAvailableSlotsAsync(
        [Description("Hizmet ID'si (hizmetleri_listele aracından alınabilir).")] int hizmetId,
        [Description("Sorgulanacak tarih (YYYY-MM-DD formatında, örn: 2026-12-03).")] string tarih)
    {
        GetAuthenticatedUser();

        if (!DateOnly.TryParseExact(tarih, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsedDate))
        {
            return JsonSerializer.Serialize(new
            {
                basarili = false,
                mesaj = "Geçersiz tarih formatı. Lütfen YYYY-MM-DD formatında giriniz (örn: 2026-12-03)."
            }, JsonOptions);
        }

        var result = await _appointmentService.GetAvailableSlotsAsync(hizmetId, parsedDate);
        return JsonSerializer.Serialize(new
        {
            basarili = result.Success,
            mesaj = result.Message,
            tarih = parsedDate.ToString("yyyy-MM-dd"),
            uygunHekimler = result.Data ?? []
        }, JsonOptions);
    }

    [McpServerTool(Name = "asi_takvimi")]
    [Description("Kullanıcının kendi evcil hayvanının (adı ile) geçmiş aşı kayıtlarını ve yaklaşan bir sonraki doz tarihlerini döner.")]
    public async Task<string> GetVaccinationScheduleAsync(
        [Description("Evcil hayvanın adı (örn: Pamuk).")] string hayvanAdi)
    {
        var (userId, isAdmin, isVet) = GetAuthenticatedUser();
        var result = await _petService.GetVaccinationScheduleByPetNameAsync(hayvanAdi, userId, isAdmin, isVet);

        if (!result.Success || result.Data is null)
        {
            return JsonSerializer.Serialize(new
            {
                basarili = false,
                mesaj = result.Message
            }, JsonOptions);
        }

        return JsonSerializer.Serialize(new
        {
            basarili = true,
            evcilHayvan = result.Data.PetName,
            tur = result.Data.Species,
            irk = result.Data.Breed,
            yaklasanAsilar = result.Data.UpcomingVaccinations,
            gecmisAsilar = result.Data.PastVaccinations
        }, JsonOptions);
    }

    [McpServerTool(Name = "randevu_olustur")]
    [Description("Kullanıcının kendi evcil hayvanı için 'Bekliyor' durumunda yeni bir randevu oluşturur. Çakışma veya müsaitlik sorunu varsa nedenini açıklar.")]
    public async Task<string> CreateAppointmentAsync(
        [Description("Evcil hayvanın adı (örn: Pamuk).")] string hayvanAdi,
        [Description("Seçilen hizmet ID'si.")] int hizmetId,
        [Description("Seçilen veteriner hekim ID'si.")] int veterinerId,
        [Description("Randevu tarihi (YYYY-MM-DD formatında).")] string tarih,
        [Description("Randevu başlangıç saati (HH:mm formatında, örn: 10:30).")] string saat,
        [Description("İsteğe bağlı şikayet veya randevu notu.")] string? not = null)
    {
        var (userId, isAdmin, _) = GetAuthenticatedUser();

        if (!DateOnly.TryParseExact(tarih, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsedDate))
        {
            return JsonSerializer.Serialize(new
            {
                basarili = false,
                mesaj = "Geçersiz tarih formatı. Lütfen YYYY-MM-DD formatında giriniz."
            }, JsonOptions);
        }

        if (!TimeSpan.TryParseExact(saat, @"hh\:mm", CultureInfo.InvariantCulture, out var parsedTime))
        {
            return JsonSerializer.Serialize(new
            {
                basarili = false,
                mesaj = "Geçersiz saat formatı. Lütfen HH:mm formatında giriniz (örn: 14:00)."
            }, JsonOptions);
        }

        var result = await _appointmentService.CreateAppointmentByPetNameAsync(
            hayvanAdi,
            hizmetId,
            veterinerId,
            parsedDate,
            parsedTime,
            not,
            userId,
            isAdmin);

        return JsonSerializer.Serialize(new
        {
            basarili = result.Success,
            mesaj = result.Message,
            randevu = result.Data
        }, JsonOptions);
    }

    [McpServerTool(Name = "randevularim")]
    [Description("Giriş yapmış kullanıcının mevcut randevularını, durumlarını ve muayene notlarını listeler.")]
    public async Task<string> GetMyAppointmentsAsync()
    {
        var (userId, isAdmin, isVet) = GetAuthenticatedUser();
        var appointments = await _appointmentService.GetAppointmentDtosForUserAsync(userId, isAdmin, isVet);
        return JsonSerializer.Serialize(new
        {
            basarili = true,
            toplam = appointments.Count,
            randevular = appointments
        }, JsonOptions);
    }
}
