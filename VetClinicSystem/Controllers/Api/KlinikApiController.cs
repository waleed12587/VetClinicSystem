using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetClinicSystem.Data;
using VetClinicSystem.DTOs;
using VetClinicSystem.Models;
using VetClinicSystem.Services;

namespace VetClinicSystem.Controllers.Api
{
    [Route("api/klinik")]
    [ApiController]
    public class KlinikApiController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly IKlinikIslemService _klinikService;
        private readonly UserManager<ApplicationUser> _userManager;

        public KlinikApiController(
            ApplicationDbContext context,
            IKlinikIslemService klinikService,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _klinikService = klinikService;
            _userManager = userManager;
        }

        // 1. TÜM VETERİNER HEKİMLERİ VE HİZMETLERİNİ LİSTELE (Herkese Açık)
        // GET: /api/klinik/veterinerler?uzmanlik=Cerrahi
        [HttpGet("veterinerler")]
        public async Task<ActionResult<List<VeterinerDto>>> GetVeterinerler([FromQuery] string? uzmanlik)
        {
            var veterinerler = await _klinikService.TumVeterinerleriGetirAsync();

            // İsteğe bağlı LINQ filtreleme
            if (!string.IsNullOrWhiteSpace(uzmanlik))
            {
                veterinerler = veterinerler
                    .Where(v => v.UzmanlikAlani.Contains(uzmanlik, StringComparison.OrdinalIgnoreCase))
                    .OrderBy(v => v.AdSoyad)
                    .ToList();
            }

            return Ok(veterinerler);
        }

        // 2. BELİRLİ BİR HİZMET VE TARİH İÇİN UYGUN SAATLERİ GETİR (Ortak Servis Katmanı)
        // GET: /api/klinik/uygun-saatler?hizmetId=1&tarih=2026-12-10
        [HttpGet("uygun-saatler")]
        public async Task<ActionResult<List<UygunSaatDto>>> GetUygunSaatler([FromQuery] int hizmetId, [FromQuery] DateTime tarih)
        {
            if (hizmetId <= 0 || tarih == default)
                return BadRequest(new { mesaj = "Geçerli bir hizmetId ve tarih parametresi gönderilmelidir." });

            var sonuc = await _klinikService.UygunSaatleriGetirAsync(hizmetId, tarih);
            return Ok(sonuc);
        }

        // 3. EVCİL HAYVANIN AŞI TAKVİMİNİ GETİR (Giriş Zorunlu + Yetki Kontrollü)
        // GET: /api/klinik/asi-takvimi?hayvanAdi=Pamuk
        [Authorize]
        [HttpGet("asi-takvimi")]
        public async Task<ActionResult<List<AsiTakvimiDto>>> GetAsiTakvimi([FromQuery] string hayvanAdi)
        {
            if (string.IsNullOrWhiteSpace(hayvanAdi))
                return BadRequest(new { mesaj = "hayvanAdi parametresi zorunludur." });

            var userId = _userManager.GetUserId(User)!;
            bool adminMi = User.IsInRole("Admin");

            var asilar = await _klinikService.AsiTakvimiGetirAsync(hayvanAdi, userId, adminMi);
            return Ok(asilar);
        }

        // 4. API ÜZERİNDEN RANDEVU OLUŞTUR (Ortak İş Kuralları Servisini Kullanır)
        // POST: /api/klinik/randevu-olustur
        [Authorize]
        [HttpPost("randevu-olustur")]
        public async Task<ActionResult<IslemSonucDto>> PostRandevuOlustur([FromBody] RandevuOlusturDto dto)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var userId = _userManager.GetUserId(User)!;
            bool adminMi = User.IsInRole("Admin");

            var sonuc = await _klinikService.RandevuOlusturAsync(dto, userId, adminMi);

            if (!sonuc.Basarili)
                return BadRequest(sonuc);

            return Ok(sonuc);
        }

        // 5. LİNQ İLE DURUMA VE TARİHE GÖRE FİLTRELENMİŞ RANDEVU LİSTESİ (Admin / Veteriner)
        // GET: /api/klinik/randevular?durum=Onaylandi
        [Authorize(Roles = "Admin,Veteriner")]
        [HttpGet("randevular")]
        public async Task<IActionResult> GetFiltreliRandevular([FromQuery] RandevuDurumu? durum, [FromQuery] DateTime? baslangicTarihi)
        {
            var sorgu = _context.Randevular
                .Include(r => r.EvcilHayvan)
                .Include(r => r.Veteriner)
                .Include(r => r.Hizmet)
                .AsQueryable();

            if (durum.HasValue)
                sorgu = sorgu.Where(r => r.Durum == durum.Value);

            if (baslangicTarihi.HasValue)
                sorgu = sorgu.Where(r => r.RandevuTarihi >= baslangicTarihi.Value);

            var liste = await sorgu
                .OrderByDescending(r => r.RandevuTarihi)
                .Select(r => new
                {
                    r.Id,
                    Hayvan = r.EvcilHayvan!.Ad,
                    Veteriner = r.Veteriner!.AdSoyad,
                    Hizmet = r.Hizmet!.Ad,
                    Tarih = r.RandevuTarihi,
                    Bitis = r.BitisTarihi,
                    r.Ucret,
                    Durum = r.Durum.ToString()
                })
                .ToListAsync();

            return Ok(liste);
        }

        // 6. HİZMET BAZLI RANDEVU SAYISI VE CİRO RAPORU (LINQ GroupBy + Sum)
        // GET: /api/klinik/ciro-raporu
        [Authorize(Roles = "Admin")]
        [HttpGet("ciro-raporu")]
        public async Task<ActionResult<List<HizmetRaporDto>>> GetCiroRaporu()
        {
            var rapor = await _klinikService.HizmetCiroRaporuGetirAsync();
            return Ok(rapor);
        }
    }
}