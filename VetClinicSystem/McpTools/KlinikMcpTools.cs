using System.ComponentModel;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using ModelContextProtocol.Server;
using VetClinicSystem.Data;
using VetClinicSystem.DTOs;
using VetClinicSystem.Services;

namespace VetClinicSystem.McpTools
{
    [McpServerToolType]
    public class KlinikMcpTools
    {
        private readonly IKlinikIslemService _klinikService;
        private readonly ApplicationDbContext _context;

        public KlinikMcpTools(IKlinikIslemService klinikService, ApplicationDbContext context)
        {
            _klinikService = klinikService;
            _context = context;
        }

        // 1. ARAÇ: Tüm veteriner hekimleri ve verebildikleri hizmetleri listeler
        [McpServerTool, Description("Klinikteki tüm veteriner hekimleri, uzmanlık alanlarını, mesai saatlerini ve verebildikleri hizmetleri listeler.")]
        public async Task<string> VeterinerleriListele()
        {
            var veterinerler = await _klinikService.TumVeterinerleriGetirAsync();
            return JsonSerializer.Serialize(veterinerler, new JsonSerializerOptions { WriteIndented = true });
        }

        // 2. ARAÇ: Belirli bir hizmet ve tarih için uygun veterinerleri ve boş saat dilimlerini sorgular
        [McpServerTool, Description("Belirtilen hizmet adı (örneğin: Genel Muayene, Aşı Uygulaması, Diş Bakımı) ve tarih (YYYY-AA-GG) için uygun veteriner hekimleri ve boş randevu saatlerini getirir.")]
        public async Task<string> UygunSaatleriSorgula(
            [Description("Hizmet adı (örn: Genel Muayene, Aşı Uygulaması)")] string hizmetAdi,
            [Description("Randevu tarihi (YYYY-AA-GG formatında, örn: 2026-12-15)")] string tarih)
        {
            if (!DateTime.TryParse(tarih, out DateTime parsedTarih))
                return "Hata: Geçersiz tarih formatı. Lütfen YYYY-AA-GG formatında bir tarih giriniz.";

            var hizmet = await _context.Hizmetler
                .FirstOrDefaultAsync(h => h.Ad.ToLower().Contains(hizmetAdi.ToLower()));

            if (hizmet == null)
                return $"Hata: '{hizmetAdi}' adında bir hizmet bulunamadı.";

            var uygunSaatler = await _klinikService.UygunSaatleriGetirAsync(hizmet.Id, parsedTarih);
            return JsonSerializer.Serialize(uygunSaatler, new JsonSerializerOptions { WriteIndented = true });
        }

        // 3. ARAÇ: Evcil hayvanın aşı geçmişini ve yaklaşan aşılarını getirir (Yetki kontrollü)
        [McpServerTool, Description("Belirtilen evcil hayvanın geçmiş aşı kayıtlarını ve yaklaşan aşı tarihlerini sorgular. Güvenlik için hayvan sahibinin e-posta adresi gereklidir.")]
        public async Task<string> AsiTakvimiGetir(
            [Description("Evcil hayvanın adı (örn: Pamuk)")] string hayvanAdi,
            [Description("Hayvan sahibinin sisteme kayıtlı e-posta adresi")] string sahipEmail)
        {
            var kullanici = await _context.Users.FirstOrDefaultAsync(u => u.Email == sahipEmail);
            if (kullanici == null)
                return "Hata: Belirtilen e-posta adresine sahip kullanıcı bulunamadı.";

            // Ortak servis katmanı üzerinden sadece bu kullanıcıya ait hayvanın aşılarını getir
            var asilar = await _klinikService.AsiTakvimiGetirAsync(hayvanAdi, kullanici.Id, adminMi: false);

            if (!asilar.Any())
                return $"'{sahipEmail}' kullanıcısına ait '{hayvanAdi}' isimli hayvan için kayıtlı aşı bulunamadı.";

            return JsonSerializer.Serialize(asilar, new JsonSerializerOptions { WriteIndented = true });
        }

        // 4. ARAÇ: Doğal dille yeni randevu oluşturur (Ortak iş kuralları servisini kullanır)
        [McpServerTool, Description("Kullanıcının evcil hayvanı için seçilen veteriner, hizmet ve tarih-saate yeni randevu oluşturur. Mesai saati ve çakışma kontrollerini otomatik uygular.")]
        public async Task<string> RandevuOlustur(
            [Description("Hayvan sahibinin sisteme kayıtlı e-posta adresi")] string sahipEmail,
            [Description("Evcil hayvanın adı (örn: Pamuk)")] string hayvanAdi,
            [Description("Veteriner hekimin adı soyadı")] string veterinerAdi,
            [Description("Alınmak istenen hizmet adı (örn: Genel Muayene)")] string hizmetAdi,
            [Description("Randevu tarihi ve saati (YYYY-AA-GG HH:mm formatında, örn: 2026-12-15 10:30)")] string tarihSaat)
        {
            var kullanici = await _context.Users.FirstOrDefaultAsync(u => u.Email == sahipEmail);
            if (kullanici == null)
                return "Hata: Kullanıcı bulunamadı.";

            var hayvan = await _context.EvcilHayvanlar
                .FirstOrDefaultAsync(h => h.SahipId == kullanici.Id && h.Ad.ToLower() == hayvanAdi.ToLower());
            if (hayvan == null)
                return $"Hata: '{sahipEmail}' kullanıcısına ait '{hayvanAdi}' isimli evcil hayvan bulunamadı.";

            var veteriner = await _context.Veterinerler
                .FirstOrDefaultAsync(v => v.AdSoyad.ToLower().Contains(veterinerAdi.ToLower()));
            if (veteriner == null)
                return $"Hata: '{veterinerAdi}' isimli veteriner hekim bulunamadı.";

            var hizmet = await _context.Hizmetler
                .FirstOrDefaultAsync(h => h.Ad.ToLower().Contains(hizmetAdi.ToLower()));
            if (hizmet == null)
                return $"Hata: '{hizmetAdi}' isimli hizmet bulunamadı.";

            if (!DateTime.TryParse(tarihSaat, out DateTime parsedTarihSaat))
                return "Hata: Geçersiz tarih/saat formatı. Örnek format: 2026-12-15 10:30";

            var dto = new RandevuOlusturDto
            {
                EvcilHayvanId = hayvan.Id,
                VeterinerId = veteriner.Id,
                HizmetId = hizmet.Id,
                RandevuTarihi = parsedTarihSaat
            };

            // Ortak servis katmanındaki tüm iş kurallarını (mesai, süre, çakışma, yetki) çalıştır
            var sonuc = await _klinikService.RandevuOlusturAsync(dto, kullanici.Id, adminMi: false);
            return sonuc.Mesaj;
        }
    }
}