using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VetClinicSystem.Data;
using VetClinicSystem.DTOs;
using VetClinicSystem.Models;
using VetClinicSystem.Services;

namespace VetClinicSystem.Controllers
{
    [Authorize]
    public class RandevuController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IKlinikIslemService _klinikService;

        public RandevuController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager,
            IKlinikIslemService klinikService)
        {
            _context = context;
            _userManager = userManager;
            _klinikService = klinikService;
        }

        // ==================== ÜYE RANDEVU İŞLEMLERİ ====================

        // 1. ÜYENİN KENDİ RANDEVULARINI LİSTELEME (Admin tümünü görür)
        public async Task<IActionResult> Index()
        {
            var userId = _userManager.GetUserId(User);
            bool adminMi = User.IsInRole("Admin");

            var sorgu = _context.Randevular
                .Include(r => r.EvcilHayvan)
                .Include(r => r.Veteriner)
                .Include(r => r.Hizmet)
                .AsQueryable();

            if (!adminMi)
            {
                sorgu = sorgu.Where(r => r.EvcilHayvan!.SahipId == userId);
            }

            var randevular = await sorgu
                .OrderByDescending(r => r.RandevuTarihi)
                .ToListAsync();

            return View(randevular);
        }

        // 2. YENİ RANDEVU ALMA SAYFASI (GET)
        public async Task<IActionResult> Al()
        {
            var userId = _userManager.GetUserId(User);
            var hayvanlar = await _context.EvcilHayvanlar
                .Where(h => h.SahipId == userId)
                .ToListAsync();

            if (!hayvanlar.Any())
            {
                TempData["Uyari"] = "Randevu alabilmek için önce en az bir evcil hayvan kaydetmelisiniz.";
                return RedirectToAction("Ekle", "EvcilHayvan");
            }

            ViewBag.Hayvanlar = new SelectList(hayvanlar, "Id", "Ad");
            ViewBag.Hizmetler = await _context.Hizmetler.ToListAsync();
            return View();
        }

        // 3. AJAX İLE MÜSAİT HEKİMLERİ VE BOŞ SAATLERİ GETİRME (Ortak Servis Katmanını Kullanır)
        [HttpGet]
        public async Task<IActionResult> MusaitSaatleriGetir(int hizmetId, DateTime tarih)
        {
            var uygunSaatler = await _klinikService.UygunSaatleriGetirAsync(hizmetId, tarih);
            return Json(uygunSaatler);
        }

        // 4. RANDEVU OLUŞTURMA (POST - Ortak İş Kuralları Servisini Kullanır)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Al(int evcilHayvanId, int hizmetId, int veterinerId, DateTime tarih, string saat)
        {
            var userId = _userManager.GetUserId(User)!;
            bool adminMi = User.IsInRole("Admin");

            if (!TimeSpan.TryParse(saat, out TimeSpan secilenSaat))
            {
                TempData["Hata"] = "Lütfen geçerli bir randevu saati seçiniz.";
                return RedirectToAction(nameof(Al));
            }

            var dto = new RandevuOlusturDto
            {
                EvcilHayvanId = evcilHayvanId,
                HizmetId = hizmetId,
                VeterinerId = veterinerId,
                RandevuTarihi = tarih.Date.Add(secilenSaat)
            };

            // Tek merkezdeki iş kuralları servisini çağırıyoruz
            var sonuc = await _klinikService.RandevuOlusturAsync(dto, userId, adminMi);

            if (!sonuc.Basarili)
            {
                TempData["Hata"] = sonuc.Mesaj;
                return RedirectToAction(nameof(Al));
            }

            TempData["Basari"] = sonuc.Mesaj;
            return RedirectToAction(nameof(Index));
        }

        // 5. ÜYENİN BEKLEYEN RANDEVUSUNU İPTAL ETMESİ (IDOR KONTROLLÜ)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> IptalEt(int id)
        {
            var randevu = await _context.Randevular
                .Include(r => r.EvcilHayvan)
                .FirstOrDefaultAsync(r => r.Id == id);

            if (randevu == null) return NotFound();

            var userId = _userManager.GetUserId(User);
            if (randevu.EvcilHayvan?.SahipId != userId && !User.IsInRole("Admin"))
                return Forbid();

            if (randevu.Durum == RandevuDurumu.Bekliyor)
            {
                _context.Randevular.Remove(randevu);
                await _context.SaveChangesAsync();
                TempData["Basari"] = "Randevu iptal edildi.";
            }
            return RedirectToAction(nameof(Index));
        }

        // ==================== VETERİNER HEKİM PANELİ ====================

        // 6. VETERİNERİN KENDİ RANDEVULARINI GÖRÜNTÜLEMESİ
        [Authorize(Roles = "Veteriner,Admin")]
        public async Task<IActionResult> VeterinerPaneli()
        {
            var userId = _userManager.GetUserId(User);
            bool adminMi = User.IsInRole("Admin");

            var sorgu = _context.Randevular
                .Include(r => r.EvcilHayvan)
                    .ThenInclude(h => h!.Sahip)
                .Include(r => r.Hizmet)
                .Include(r => r.Veteriner)
                .AsQueryable();

            if (!adminMi)
            {
                sorgu = sorgu.Where(r => r.Veteriner!.ApplicationUserId == userId);
            }

            var randevular = await sorgu
                .OrderBy(r => r.Durum)
                .ThenBy(r => r.RandevuTarihi)
                .ToListAsync();

            return View(randevular);
        }

        // 7. VETERİNERİN RANDEVU DURUMUNU GÜNCELLEMESİ (Onayla / Reddet / Tamamla)
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Veteriner,Admin")]
        public async Task<IActionResult> DurumGuncelle(int id, RandevuDurumu yeniDurum)
        {
            var randevu = await _context.Randevular
                .Include(r => r.Veteriner)
                .FirstOrDefaultAsync(r => r.Id == id);

            if (randevu == null) return NotFound();

            // Güvenlik: Veteriner sadece kendine ait randevuyu onaylayabilir
            var userId = _userManager.GetUserId(User);
            if (!User.IsInRole("Admin") && randevu.Veteriner?.ApplicationUserId != userId)
                return Forbid();

            randevu.Durum = yeniDurum;
            await _context.SaveChangesAsync();

            TempData["Basari"] = $"Randevu durumu '{yeniDurum}' olarak güncellendi.";
            return RedirectToAction(nameof(VeterinerPaneli));
        }
    }
}