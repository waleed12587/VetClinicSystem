# VetClinicSystem — Veteriner Klinik Yönetim Sistemi

ASP.NET Core MVC (.NET 10 LTS) kullanılarak geliştirilmiş; rol tabanlı yetkilendirme, evcil hayvan ve aşı takibi, dinamik randevu yönetimi, REST API ve MCP (Model Context Protocol) sunucusu entegrasyonuna sahip kapsamlı bir veteriner klinik yönetim sistemidir.

## 👤 Geliştirici Bilgileri
- **Ad Soyad:** Walid Alshawi
- **Öğrenci No:** B221210580
- **Üniversite:** Sakarya Üniversitesi — Bilgisayar Mühendisliği

---

## 🚀 Kullanılan Teknolojiler
- **Backend:** ASP.NET Core MVC (.NET 10 LTS), C#
- **Veritabanı & ORM:** Entity Framework Core, SQL Server (LocalDB)
- **Kimlik Doğrulama & Güvenlik:** ASP.NET Core Identity, Rol Tabanlı Yetkilendirme (`Admin`, `Veteriner`, `Uye`), Anti-Forgery Token (CSRF), IDOR Sahiplik Kontrolü (`SahipId`)
- **Frontend:** Razor Views, Bootstrap 5, Bootstrap Icons, Vanilla JavaScript (AJAX / Fetch API)
- **API & Yapay Zeka Entegrasyonu:** REST API (JSON / DTO / LINQ), Model Context Protocol (MCP) Server (`ModelContextProtocol.AspNetCore`)

---

## 🏗️ Mimari Yapı
- **`Models/`:** `ApplicationUser`, `Klinik`, `Hizmet`, `Veteriner`, `EvcilHayvan`, `AsiKaydi`, `Randevu`
- **`DTOs/`:** API, MVC ve MCP katmanları arasında veri taşıyan nesneler (`VeterinerDto`, `UygunSaatDto`, `RandevuOlusturDto`, `AsiTakvimiDto`, `HizmetRaporDto`, `IslemSonucDto`)
- **`Services/`:** `IKlinikIslemService` ve `KlinikIslemService` — tüm iş kuralları (mesai saati, hizmet süresi, randevu çakışması engelleme, sahiplik kontrolü) tek merkezde toplanmıştır ve MVC, REST API ile MCP tarafından ortaklaşa kullanılır.
- **`Controllers/`:** `HomeController`, `AdminController`, `EvcilHayvanController`, `RandevuController`
- **`Controllers/Api/`:** `KlinikApiController` (REST API)
- **`McpTools/`:** `KlinikMcpTools` (MCP Sunucu Araçları)

---

## ✨ Temel Özellikler

### 1. Admin Paneli (`/Admin`)
- Klinik, hizmet ve veteriner hekim için tam CRUD işlemleri
- Veteriner eklerken otomatik `Veteriner` rolünde giriş hesabı oluşturma ve verebildiği hizmetleri atama
- Özet istatistik kartları

### 2. Üye Portalı (`/EvcilHayvan`)
- Birden fazla evcil hayvan kaydı (isteğe bağlı fotoğraf yükleme `IFormFile`)
- Evcil hayvan bazlı aşı geçmişi ve yaklaşan doz takibi (CRUD)
- IDOR koruması: Bir üye yalnızca kendi hayvanlarını görüntüleyebilir ve düzenleyebilir

### 3. Randevu Sistemi (`/Randevu`)
- AJAX ile hizmet ve tarihe göre müsait veteriner hekimlerin ve boş saat dilimlerinin canlı olarak listelenmesi
- Veteriner Hekim Onay Paneli (`/Randevu/VeterinerPaneli`): Randevuları onaylama, reddetme ve tamamlama

---

## 🌐 REST API Endpointleri (`/api/klinik`)

| Metot | Endpoint | Yetki | Açıklama |
| :--- | :--- | :--- | :--- |
| `GET` | `/api/klinik/veterinerler?uzmanlik=...` | Herkese Açık | Veteriner hekimleri ve hizmetlerini listeler |
| `GET` | `/api/klinik/uygun-saatler?hizmetId=1&tarih=2026-12-20` | Herkese Açık | Belirtilen hizmet ve tarih için uygun saatleri getirir |
| `GET` | `/api/klinik/asi-takvimi?hayvanAdi=Pamuk` | Giriş Gerekli | Kullanıcının evcil hayvanına ait aşı takvimini getirir |
| `POST` | `/api/klinik/randevu-olustur` | Giriş Gerekli | Ortak iş kuralları servisiyle yeni randevu oluşturur |
| `GET` | `/api/klinik/randevular?durum=Onaylandi` | Admin / Veteriner | Filtrelenmiş randevu listesini döndürür |
| `GET` | `/api/klinik/ciro-raporu` | Admin | LINQ `GroupBy` ve `Sum` ile hizmet bazlı ciro raporu döndürür |

---

## 🤖 MCP (Model Context Protocol) Sunucusu
Uygulama, yapay zeka asistanlarının klinik verilerine güvenli şekilde erişip işlem yapabilmesi için `/mcp` uç noktasında bir Streamable HTTP MCP sunucusu barındırır.

### Tanımlı MCP Araçları
1. `VeterinerleriListele` — Tüm veteriner hekimleri ve hizmetlerini listeler.
2. `UygunSaatleriSorgula` — Belirtilen hizmet adı ve tarih için boş randevu saatlerini sorgular.
3. `AsiTakvimiGetir` — Sahip e-postası doğrulaması ile evcil hayvanın aşı geçmişini getirir.
4. `RandevuOlustur` — Ortak iş kuralları servisini kullanarak yeni randevu oluşturur.

### MCP Inspector ile Test Etme
Proje çalışırken terminalde şu komutu çalıştırın:
```bash
npx @modelcontextprotocol/inspector