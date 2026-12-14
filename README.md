# PatiVet — Veteriner Kliniği Randevu ve Hasta Takip Sistemi

> **Proje Başlığı:** PatiVet — Veteriner Kliniği Randevu ve Hasta Takip Sistemi
> **Öğrenci Numarası, Adı Soyadı:** B241200063 — Hüseyin SAHİLLİOĞULLARI
> **Ders Grubu:** A
> **GitHub Bağlantısı:** `https://github.com/sahillihuseyin/PatiVet`

---

## 1. Proje Tanıtımı

**PatiVet**, veteriner kliniklerinin (çoklu klinik destekli) sunduğu hizmetleri, veteriner hekimlerin uzmanlık alanlarını ve haftalık müsaitlik saatlerini, hayvan sahiplerinin evcil hayvan profillerini, aşı takvimlerini, randevu onay süreçlerini ve muayene notlarını yöneten bir **ASP.NET Core MVC (.NET 10 LTS)** web uygulamasıdır.

Uygulama ayrıca resmî **`ModelContextProtocol.AspNetCore`** (MCP C# SDK) paketi ile korumalı bir **MCP Sunucusu (`/mcp`)** barındırır. Hayvan sahipleri kendi hesaplarından oluşturdukları kişisel Bearer anahtarı ile Claude Desktop, VS Code veya MCP Inspector üzerinden yapay zekâ asistanına *"Pamuk'un bir sonraki aşısı ne zaman?"* ya da *"Yarın Genel Muayene için boş saatler hangileri?"* diye sorduklarında asistan doğrudan veritabanı ve ortak iş kuralları katmanı üzerinden yanıt verir.

### Kullanılan Teknolojiler

- **Backend:** ASP.NET Core MVC (.NET 10 LTS), C#
- **Veritabanı & ORM:** Microsoft SQL Server (SSMS), Entity Framework Core 10 (Code First, Migration), LINQ
- **Kimlik Doğrulama & Yetkilendirme:** ASP.NET Core Identity (3 Rol: `Admin`, `Veteriner`, `Uye`) + Kişisel SHA-256 Hash'li Bearer Token (MCP & REST API)
- **Yapay Zekâ Entegrasyonu:** `ModelContextProtocol.AspNetCore` v2.4.0 (Streamable HTTP `/mcp`)
- **Front-End:** Bootstrap 5, Bootstrap Icons, HTML5, CSS3, JavaScript, jQuery, jQuery Unobtrusive Validation, Chart.js

---

## 2. Mimari ve Ortak Servis Katmanı

Projedeki tüm iş kuralları (randevu saat çakışma kontrolü, hizmet süresi hesaplama, hekim müsaitliği, klinik çalışma saatleri, IDOR/yetki kontrolleri) **`Services/`** altındaki ortak servis katmanında tek bir yerde yazılmıştır:

- **MVC Controller'ları** (`Controllers/`)
- **REST API Controller'ları** (`Controllers/Api/`)
- **MCP Araçları** (`Mcp/VetClinicMcpTools.cs`)

Bu üç giriş noktasının tamamı aynı servis arayüzlerini (`IClinicManagementService`, `IVeterinarianManagementService`, `IPetAndVaccinationService`, `IAppointmentManagementService`, `IReportService`) kullanır.

---

## 3. Veritabanı Modeli (ER Diyagramı)

```mermaid
erDiagram
    ApplicationUser ||--o{ Pet : "sahip olur"
    ApplicationUser ||--o| Veterinarian : "hekim profili"
    Clinic ||--o{ ClinicService : "sunar"
    Clinic ||--o{ Veterinarian : "calistirir"
    Veterinarian ||--o{ VeterinarianService : "verebilir"
    ClinicService ||--o{ VeterinarianService : "atanir"
    Veterinarian ||--o{ VeterinarianAvailability : "musaitlik"
    Pet ||--o{ VaccinationRecord : "asi gecmisi"
    Veterinarian ||--o{ VaccinationRecord : "uygular"
    Pet ||--o{ Appointment : "randevu alir"
    ClinicService ||--o{ Appointment : "hizmet"
    Veterinarian ||--o{ Appointment : "muayene eder"

    ApplicationUser {
        string Id PK
        string FullName
        string Email
        string PhoneNumber
        string Address
        string McpApiKeyHash
    }
    Clinic {
        int Id PK
        string Name
        string Address
        string Phone
        time OpeningTime
        time ClosingTime
        string WorkingDays
        bool IsActive
    }
    ClinicService {
        int Id PK
        int ClinicId FK
        string Name
        string Category
        int DurationMinutes
        decimal Price
        bool IsActive
    }
    Veterinarian {
        int Id PK
        string UserId FK
        int ClinicId FK
        string Title
        string FullName
        string Specializations
        string LicenseNumber
        bool IsActive
    }
    VeterinarianAvailability {
        int Id PK
        int VeterinarianId FK
        int DayOfWeek
        time StartTime
        time EndTime
        bool IsAvailable
    }
    Pet {
        int Id PK
        string OwnerId FK
        string Name
        string Species
        string Breed
        date BirthDate
        decimal WeightKg
        string PhotoPath
    }
    VaccinationRecord {
        int Id PK
        int PetId FK
        int VeterinarianId FK
        string VaccineName
        date AdministeredDate
        date NextDueDate
    }
    Appointment {
        int Id PK
        int PetId FK
        int ClinicServiceId FK
        int VeterinarianId FK
        date AppointmentDate
        time StartTime
        time EndTime
        int DurationMinutes
        decimal Price
        int Status
        string OwnerNotes
        string ExaminationNote
    }
```

### Temel İş Kuralları

1. **Çakışma Hesabı (Hizmet Süresi Dahil):** Yeni veya güncellenen randevuda `EndTime = StartTime + Service.DurationMinutes` hesaplanır. Klinik saatleri, hekimin haftanın o gününe ait müsaitlik aralığı ve mevcut reddedilmemiş/iptal edilmemiş randevularla `[S1 < E2 && S2 < E1]` kuralına göre çakışma denetimi yapılır.
2. **Randevu Onay Mekanizması:** Randevular `Bekliyor` durumunda oluşur; yalnızca `Admin` veya randevunun atandığı `Veteriner` hekim onaylayabilir, reddedebilir veya muayene notu girerek `Tamamlandı` durumuna geçirebilir.
3. **Rol Bazlı Yetkilendirme ve IDOR Koruması:**
   - **Admin:** Tüm klinikler, hizmetler, hekimler, raporlar ve randevular üzerinde tam CRUD yetkisi.
   - **Veteriner:** Yalnızca kendi randevularını görür, onaylar/reddeder, muayene notu ve aşı kaydı girer.
   - **Üye (Hayvan Sahibi):** Yalnızca kendi evcil hayvanlarını, aşılarını ve randevularını yönetebilir. URL'de `id` değiştirilerek başka bir üyenin hayvanına (`/Pets/Details/3`) veya API kaydına (`/api/pets/3/vaccinations`) erişim engellenir (`403 Forbidden` / `AccessDenied`).

---

## 4. REST API Uçları ve Örnek İstek / Cevaplar

Tüm REST API uçları Entity yerine **DTO** döndürür ve standart HTTP durum kodlarını (`200`, `201`, `400`, `401`, `403`, `404`, `409`) kullanır.

| Metot | Uç Nokta | Yetki | Açıklama |
| :--- | :--- | :--- | :--- |
| `GET` | `/api/veterinarians` | Herkese Açık | LINQ filtreleme (`clinicId`, `specialization`, `serviceId`) ile veteriner listesi |
| `GET` | `/api/veterinarians/available` | Herkese Açık | `serviceId` ve `date` (`YYYY-MM-DD`) için uygun hekimler ve boş saatler |
| `GET` | `/api/services` | Herkese Açık | Aktif klinik hizmetleri (`clinicId`, `category` filtreli) |
| `GET` | `/api/pets` | Giriş / Bearer | Kullanıcının yetkili olduğu evcil hayvanlar |
| `GET` | `/api/pets/{petId}/vaccinations` | Giriş / Bearer | Evcil hayvanın aşı geçmişi ve yaklaşan aşıları (IDOR korumalı) |
| `GET` | `/api/appointments` | Giriş / Bearer | Kullanıcının yetkili olduğu randevular |
| `POST` | `/api/appointments` | Giriş / Bearer | Çakışma kontrollü yeni randevu oluşturma (`201` / `409`) |
| `GET` | `/api/reports/services` | Admin / Veteriner | LINQ `GroupBy` ile hizmet türüne göre randevu sayısı ve ciro raporu |
| `GET` | `/api/reports/summary` | Admin / Veteriner | Genel sistem özet KPI verileri |

### Örnek REST API İsteği 1 — Uygun Hekim ve Saatler

**İstek:**
```http
GET /api/veterinarians/available?serviceId=1&date=2026-12-09 HTTP/1.1
Host: localhost:5099
```

**Yanıt (`200 OK`):**
```json
[
  {
    "veterinarianId": 1,
    "veterinarianName": "Uzm. Vet. Hek. Ayşe Yılmaz",
    "clinicName": "Serdivan Merkez Veteriner Kliniği",
    "specializations": "Küçük Hayvan, Dahiliye, Diş Bakımı",
    "serviceName": "Genel Muayene",
    "durationMinutes": 30,
    "price": 650.0,
    "date": "2026-12-09",
    "freeTimeSlots": ["09:00", "09:30", "10:00", "10:30", "11:00", "11:30"]
  }
]
```

### Örnek REST API İsteği 2 — Hizmet Bazlı Randevu ve Ciro Raporu (LINQ GroupBy)

**İstek:**
```http
GET /api/reports/services HTTP/1.1
Host: localhost:5099
Authorization: Bearer vet_<admin_token>
```

**Yanıt (`200 OK`):**
```json
{
  "startDate": null,
  "endDate": null,
  "totalAppointmentCount": 5,
  "totalConfirmedRevenue": 3000.00,
  "items": [
    {
      "serviceId": 4,
      "serviceName": "Diş Taşı Temizliği",
      "category": "Diş Bakımı",
      "clinicName": "Serdivan Merkez Veteriner Kliniği",
      "totalAppointments": 1,
      "completedAppointments": 1,
      "approvedAppointments": 0,
      "pendingAppointments": 0,
      "confirmedRevenue": 1800.00,
      "totalScheduledRevenue": 1800.00
    }
  ]
}
```

---

## 5. Yapay Zekâ Entegrasyonu — MCP (Model Context Protocol)

Uygulama, **`/mcp`** adresinde resmî `ModelContextProtocol.AspNetCore` paketiyle Streamable HTTP MCP sunucusu yayınlar.

### Yetkilendirme ve Veri İzolasyonu

- `/mcp` ucu `ApiOrMcpAuth` politikasıyla korunur; kimlik doğrulaması olmadan gelen çağrılara **`401 Unauthorized`** döner.
- Kullanıcılar **Profil & MCP Anahtarı** (`/Account/Profile`) sayfasından kişisel Bearer token (`vet_...`) oluşturur.
- Anahtar veritabanında düz metin olarak değil **SHA-256 hash** olarak saklanır.
- Her MCP aracı `ClaimsPrincipal` üzerinden giriş yapmış kullanıcıyı belirler ve **yalnızca ilgili kullanıcının verisini** döndürür (ör. Ahmet Yılmaz'ın anahtarı ile Elif Demir'e ait *Limon* sorgulandığında erişim reddedilir).

### Sunulan MCP Araçları

| Araç Adı | Tür | Açıklama |
| :--- | :--- | :--- |
| `hizmetleri_listele(klinikId?)` | Okuma | Kliniklerdeki aktif hizmetleri, süre ve ücretleri listeler |
| `hayvanlarim()` | Okuma | Giriş yapan hayvan sahibinin kendi evcil hayvanlarını listeler |
| `uygun_saatler(hizmetId, tarih)` | Okuma | Belirli hizmet ve tarihte boş olan hekim ve saatleri döner |
| `asi_takvimi(hayvanAdi)` | Okuma | Kullanıcının evcil hayvanının geçmiş ve yaklaşan aşılarını döner |
| `randevu_olustur(hayvanAdi, hizmetId, veterinerId, tarih, saat, not?)` | **Yazma** | `Bekliyor` durumunda randevu oluşturur; çakışma varsa nedenini açıklar |
| `randevularim()` | Okuma | Kullanıcının randevularını, durumlarını ve muayene notlarını listeler |

### MCP Inspector / VS Code Bağlantı Örneği

- **Transport Type:** Streamable HTTP
- **URL:** `http://localhost:5099/mcp`
- **Header:** `Authorization: Bearer vet_<profil_sayfasindan_olusturulan_anahtar>`

#### Örnek Araç Çağrısı — `asi_takvimi(hayvanAdi: "Pamuk")`
```json
{
  "basarili": true,
  "evcilHayvan": "Pamuk",
  "tur": "Kedi",
  "irk": "British Shorthair",
  "yaklasanAsilar": [
    {
      "vaccineName": "İç-Dış Parazit",
      "administeredDate": "2026-10-01",
      "nextDueDate": "2026-12-11",
      "daysUntilNextDose": 10,
      "veterinarianName": "Uzm. Vet. Hek. Ayşe Yılmaz"
    },
    {
      "vaccineName": "Kuduz Aşısı",
      "administeredDate": "2026-01-01",
      "nextDueDate": "2026-12-19",
      "daysUntilNextDose": 18,
      "veterinarianName": "Uzm. Vet. Hek. Ayşe Yılmaz"
    }
  ]
}
```

#### Örnek Çakışma Yanıtı — `randevu_olustur(...)`
```json
{
  "basarili": false,
  "mesaj": "Çakışma tespit edildi: Uzm. Vet. Hek. Ayşe Yılmaz hekiminin 09.12.2026 tarihinde 16:00 - 16:30 arasında başka bir randevusu bulunmaktadır. Seçtiğiniz 'Genel Muayene' hizmeti 30 dakika sürmektedir (16:15 - 16:45).",
  "randevu": null
}
```

---

## 6. Kurulum ve Çalıştırma

1. **Veritabanı Bağlantısı:** `VetClinicSystem/appsettings.json` içindeki `DefaultConnection` yerel SQL Server (`Server=.`, Windows Authentication — parola içermez) için yapılandırılmıştır. Farklı bir SQL Server instance kullanıyorsanız yerel ayarlarınızı `appsettings.Local.json` veya `dotnet user-secrets` ile tanımlayın (parolaları depoya koymayın).
2. **Migration ve Başlatma:**
   ```bash
   cd VetClinicSystem
   dotnet restore
   dotnet tool restore
   dotnet tool run dotnet-ef database update
   dotnet run
   ```
3. Uygulama ilk açılışta `SeedData` ile rolleri, Admin hesabını (`b241200063@sakarya.edu.tr` / `sau`), örnek klinikleri, hizmetleri, hekimleri ve evcil hayvanları otomatik oluşturur.
4. **SSMS ile Görüntüleme:** SQL Server Management Studio'da sunucu adı `.` (Windows Authentication) ile bağlanarak `VetClinicDb` veritabanını inceleyebilirsiniz.

---

## 7. Ekran Görüntüleri

### Ana Sayfa
![PatiVet Ana Sayfa](docs/screenshots/01-anasayfa.png)

### Dinamik Randevu Alma (REST API `/api/veterinarians/available` Boş Saat Seçici)
![Dinamik Randevu Alma](docs/screenshots/03-randevu-olustur.png)

### Evcil Hayvan Sağlık Kartı, Aşı Takvimi ve Muayene Notu (Pamuk)
![Evcil Hayvan Sağlık Kartı](docs/screenshots/04-evcil-hayvan-detay.png)

### Admin & Veteriner Raporlama Ekranı (REST API + LINQ `GroupBy`)
![Raporlama Ekranı](docs/screenshots/02-admin-raporlar.png)

### Hesap Profili & Kişisel MCP Bearer Erişim Anahtarı
![Profil ve MCP Anahtarı](docs/screenshots/05-mcp-token.png)

### MCP İstemcisinden Araç Çağrısı ve Kullanıcı Veri İzolasyonu (`asi_takvimi`)
![MCP Inspector Araç Çağrısı](docs/screenshots/06-mcp-inspector.png)
