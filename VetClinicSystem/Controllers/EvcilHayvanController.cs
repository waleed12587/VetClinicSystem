using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetClinicSystem.Data;
using VetClinicSystem.Models;

namespace VetClinicSystem.Controllers
{
    // Sadece giriş yapmış üyeler (ve Admin) erişebilir
    [Authorize]
    public class EvcilHayvanController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IWebHostEnvironment _env;

        public EvcilHayvanController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager,
            IWebHostEnvironment env)
        {
            _context = context;
            _userManager = userManager;
            _env = env;
        }

        // 1. ÜYENİN KENDİ EVCİL HAYVANLARINI LİSTELEME (READ)
        public async Task<IActionResult> Index()
        {
            var userId = _userManager.GetUserId(User);
            var hayvanlar = await _context.EvcilHayvanlar
                .Include(h => h.AsiKayitlari)
                .Where(h => h.SahipId == userId) // Sadece giriş yapan üyenin hayvanları!
                .ToListAsync();

            return View(hayvanlar);
        }

        // 2. YENİ EVCİL HAYVAN EKLEME (CREATE)
        public IActionResult Ekle() => View();

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Ekle(EvcilHayvan hayvan, IFormFile? fotograf)
        {
            var userId = _userManager.GetUserId(User);
            hayvan.SahipId = userId!;

            // SahipId formdan gelmediği için ModelState'den çıkarıyoruz
            ModelState.Remove("SahipId");

            if (ModelState.IsValid)
            {
                // İsteğe bağlı fotoğraf yükleme işlemi
                if (fotograf != null && fotograf.Length > 0)
                {
                    hayvan.FotografYolu = await FotografKaydetAsync(fotograf);
                }

                _context.EvcilHayvanlar.Add(hayvan);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            return View(hayvan);
        }

        // 3. EVCİL HAYVAN DÜZENLEME (UPDATE + IDOR YETKİ KONTROLÜ)
        public async Task<IActionResult> Duzenle(int id)
        {
            var hayvan = await _context.EvcilHayvanlar.FindAsync(id);
            if (hayvan == null) return NotFound();

            // GÜVENLİK: Adres çubuğundan ID değiştirerek başkasının hayvanına erişimi engelle!
            var userId = _userManager.GetUserId(User);
            if (hayvan.SahipId != userId && !User.IsInRole("Admin"))
                return Forbid();

            return View(hayvan);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Duzenle(int id, EvcilHayvan hayvan, IFormFile? fotograf)
        {
            if (id != hayvan.Id) return BadRequest();

            var mevcutHayvan = await _context.EvcilHayvanlar.FindAsync(id);
            if (mevcutHayvan == null) return NotFound();

            // GÜVENLİK KONTROLÜ
            var userId = _userManager.GetUserId(User);
            if (mevcutHayvan.SahipId != userId && !User.IsInRole("Admin"))
                return Forbid();

            ModelState.Remove("SahipId");

            if (ModelState.IsValid)
            {
                mevcutHayvan.Ad = hayvan.Ad;
                mevcutHayvan.Tur = hayvan.Tur;
                mevcutHayvan.Irk = hayvan.Irk;
                mevcutHayvan.DogumTarihi = hayvan.DogumTarihi;
                mevcutHayvan.Kilo = hayvan.Kilo;

                if (fotograf != null && fotograf.Length > 0)
                {
                    mevcutHayvan.FotografYolu = await FotografKaydetAsync(fotograf);
                }

                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            return View(hayvan);
        }

        // 4. EVCİL HAYVAN SİLME (DELETE + IDOR YETKİ KONTROLÜ)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Sil(int id)
        {
            var hayvan = await _context.EvcilHayvanlar.FindAsync(id);
            if (hayvan == null) return NotFound();

            var userId = _userManager.GetUserId(User);
            if (hayvan.SahipId != userId && !User.IsInRole("Admin"))
                return Forbid();

            _context.EvcilHayvanlar.Remove(hayvan);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        // ==================== AŞI KAYDI CRUD İŞLEMLERİ ====================

        // 5. HAYVAN DETAYI VE AŞI GEÇMİŞİ (IDOR KONTROLLÜ)
        public async Task<IActionResult> Detay(int id)
        {
            var hayvan = await _context.EvcilHayvanlar
                .Include(h => h.AsiKayitlari.OrderByDescending(a => a.YapildigiTarih))
                .Include(h => h.Randevular)
                    .ThenInclude(r => r.Hizmet)
                .Include(h => h.Randevular)
                    .ThenInclude(r => r.Veteriner)
                .FirstOrDefaultAsync(h => h.Id == id);

            if (hayvan == null) return NotFound();

            // GÜVENLİK: Başka bir üyenin hayvan detayını görmesini engelle!
            var userId = _userManager.GetUserId(User);
            if (hayvan.SahipId != userId && !User.IsInRole("Admin"))
                return Forbid();

            return View(hayvan);
        }

        // 6. YENİ AŞI KAYDI EKLEME (CREATE)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AsiEkle(AsiKaydi asi)
        {
            var hayvan = await _context.EvcilHayvanlar.FindAsync(asi.EvcilHayvanId);
            if (hayvan == null) return NotFound();

            var userId = _userManager.GetUserId(User);
            if (hayvan.SahipId != userId && !User.IsInRole("Admin"))
                return Forbid();

            if (ModelState.IsValid)
            {
                _context.AsiKayitlari.Add(asi);
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Detay), new { id = asi.EvcilHayvanId });
        }

        // 7. AŞI KAYDI SİLME (DELETE)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AsiSil(int id)
        {
            var asi = await _context.AsiKayitlari
                .Include(a => a.EvcilHayvan)
                .FirstOrDefaultAsync(a => a.Id == id);

            if (asi == null) return NotFound();

            var userId = _userManager.GetUserId(User);
            if (asi.EvcilHayvan?.SahipId != userId && !User.IsInRole("Admin"))
                return Forbid();

            int hayvanId = asi.EvcilHayvanId;
            _context.AsiKayitlari.Remove(asi);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Detay), new { id = hayvanId });
        }

        // Yardımcı Metot: Fotoğrafı wwwroot/uploads/hayvanlar klasörüne kaydeder
        private async Task<string> FotografKaydetAsync(IFormFile dosya)
        {
            string klasorYolu = Path.Combine(_env.WebRootPath, "uploads", "hayvanlar");
            Directory.CreateDirectory(klasorYolu);

            string benzersizAd = Guid.NewGuid().ToString() + Path.GetExtension(dosya.FileName);
            string tamYol = Path.Combine(klasorYolu, benzersizAd);

            using (var stream = new FileStream(tamYol, FileMode.Create))
            {
                await dosya.CopyToAsync(stream);
            }
            return "/uploads/hayvanlar/" + benzersizAd;
        }
    }
}   