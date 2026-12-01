# PatiVet — Veteriner Kliniği Randevu ve Hasta Takip Sistemi

> **Proje Başlığı:** PatiVet — Veteriner Kliniği Randevu ve Hasta Takip Sistemi
> **Öğrenci Numarası, Adı Soyadı:** B241200063 — Hüseyin SAHİLLİOĞULLARI
> **Ders Grubu:** A
> **GitHub Bağlantısı:** https://github.com/sahillihuseyin/PatiVet

## Proje Hakkında

**PatiVet**, Web Programlama dersi (2026-2027 Güz Dönemi) proje ödevi kapsamında geliştirilen, **ASP.NET Core MVC (.NET 10 LTS)** tabanlı bir **Veteriner Kliniği Randevu ve Hasta Takip Sistemi**dir.

Sistem; veteriner kliniklerinin sunduğu hizmetleri, veteriner hekimlerin uzmanlık alanlarını ve haftalık müsaitlik saatlerini, hayvan sahiplerinin evcil hayvan profillerini, aşı takvimlerini, randevu onay süreçlerini ve muayene notlarını yönetmeyi amaçlamaktadır. Ayrıca resmî C# SDK (`ModelContextProtocol.AspNetCore`) ile yetkilendirmeli bir **MCP (Model Context Protocol)** sunucusu sunarak yapay zekâ asistanlarının doğrudan uygulama üzerinden sorgulama ve randevu işlemi yapabilmesini sağlayacaktır.

## Planlanan Teknolojiler ve Modüller

- **Teknolojiler:** ASP.NET Core MVC (.NET 10 LTS), C#, Microsoft SQL Server, Entity Framework Core (Code First, Migration), LINQ, ASP.NET Core Identity, `ModelContextProtocol.AspNetCore`, Bootstrap 5, HTML5, CSS3, JavaScript, jQuery
- **Modüller:**
  1. Çoklu Klinik ve Hizmet Yönetimi (CRUD)
  2. Veteriner Hekim, Uzmanlık ve Haftalık Müsaitlik Yönetimi (CRUD)
  3. Hayvan Sahibi Üyeliği, Evcil Hayvan ve Aşı Kaydı Yönetimi (CRUD + IDOR Koruması)
  4. Hizmet Süresi Dahil Çakışma Kontrollü Randevu, Onay Mekanizması ve Muayene Notu
  5. LINQ ve DTO Tabanlı REST API & Raporlama Modülü
  6. Yetkilendirmeli MCP Sunucusu (`/mcp`)
