using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VetClinicSystem.Data;
using VetClinicSystem.Models;

namespace VetClinicSystem.Controllers
{
    // Sadece "Admin" rolüne sahip kullanıcılar bu paneldeki sayfalara erişebilir
    [Authorize(Roles = "Admin")]
    public class AdminController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public AdminController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // 1. ADMIN DASHBOARD (Özet İstatistikler)
        public async Task<IActionResult> Index()
        {
            ViewBag.KlinikSayisi = await _context.Klinikler.CountAsync();
            ViewBag.VeterinerSayisi = await _context.Veterinerler.CountAsync();
            ViewBag.HizmetSayisi = await _context.Hizmetler.CountAsync();
            ViewBag.HayvanSayisi = await _context.EvcilHayvanlar.CountAsync();
            ViewBag.BekleyenRandevuSayisi = await _context.Randevular.CountAsync(r => r.Durum == RandevuDurumu.Bekliyor);
            return View();
        }

        // ==================== KLİNİK CRUD İŞLEMLERİ ====================

        public async Task<IActionResult> Klinikler()
        {
            return View(await _context.Klinikler.ToListAsync());
        }

        public IActionResult KlinikEkle() => View();

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> KlinikEkle(Klinik klinik)
        {
            if (ModelState.IsValid)
            {
                _context.Klinikler.Add(klinik);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Klinikler));
            }
            return View(klinik);
        }

        public async Task<IActionResult> KlinikDuzenle(int id)
        {
            var klinik = await _context.Klinikler.FindAsync(id);
            if (klinik == null) return NotFound();
            return View(klinik);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> KlinikDuzenle(int id, Klinik klinik)
        {
            if (id != klinik.Id) return BadRequest();

            if (ModelState.IsValid)
            {
                _context.Update(klinik);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Klinikler));
            }
            return View(klinik);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> KlinikSil(int id)
        {
            var klinik = await _context.Klinikler.FindAsync(id);
            if (klinik != null)
            {
                _context.Klinikler.Remove(klinik);
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Klinikler));
        }

        // ==================== HİZMET CRUD İŞLEMLERİ ====================

        public async Task<IActionResult> Hizmetler()
        {
            var hizmetler = await _context.Hizmetler.Include(h => h.Klinik).ToListAsync();
            return View(hizmetler);
        }

        public async Task<IActionResult> HizmetEkle()
        {
            ViewBag.Klinikler = new SelectList(await _context.Klinikler.ToListAsync(), "Id", "Ad");
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> HizmetEkle(Hizmet hizmet)
        {
            if (ModelState.IsValid)
            {
                _context.Hizmetler.Add(hizmet);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Hizmetler));
            }
            ViewBag.Klinikler = new SelectList(await _context.Klinikler.ToListAsync(), "Id", "Ad", hizmet.KlinikId);
            return View(hizmet);
        }

        public async Task<IActionResult> HizmetDuzenle(int id)
        {
            var hizmet = await _context.Hizmetler.FindAsync(id);
            if (hizmet == null) return NotFound();
            ViewBag.Klinikler = new SelectList(await _context.Klinikler.ToListAsync(), "Id", "Ad", hizmet.KlinikId);
            return View(hizmet);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> HizmetDuzenle(int id, Hizmet hizmet)
        {
            if (id != hizmet.Id) return BadRequest();

            if (ModelState.IsValid)
            {
                _context.Update(hizmet);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Hizmetler));
            }
            ViewBag.Klinikler = new SelectList(await _context.Klinikler.ToListAsync(), "Id", "Ad", hizmet.KlinikId);
            return View(hizmet);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> HizmetSil(int id)
        {
            var hizmet = await _context.Hizmetler.FindAsync(id);
            if (hizmet != null)
            {
                _context.Hizmetler.Remove(hizmet);
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Hizmetler));
        }

        // ==================== VETERİNER HEKİM CRUD İŞLEMLERİ ====================

        public async Task<IActionResult> Veterinerler()
        {
            var veterinerler = await _context.Veterinerler
                .Include(v => v.Klinik)
                .Include(v => v.Hizmetler)
                .Include(v => v.ApplicationUser)
                .ToListAsync();
            return View(veterinerler);
        }

        public async Task<IActionResult> VeterinerEkle()
        {
            ViewBag.Klinikler = new SelectList(await _context.Klinikler.ToListAsync(), "Id", "Ad");
            ViewBag.TumHizmetler = await _context.Hizmetler.ToListAsync();
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> VeterinerEkle(Veteriner veteriner, int[] seciliHizmetler, string email, string sifre)
        {
            if (ModelState.IsValid)
            {
                // 1. Veteriner hekim için "Veteriner" rolünde giriş hesabı oluştur
                var yeniKullanici = new ApplicationUser
                {
                    UserName = email,
                    Email = email,
                    AdSoyad = veteriner.AdSoyad,
                    EmailConfirmed = true
                };

                var kullaniciSonuc = await _userManager.CreateAsync(yeniKullanici, sifre);
                if (!kullaniciSonuc.Succeeded)
                {
                    foreach (var hata in kullaniciSonuc.Errors)
                        ModelState.AddModelError("", hata.Description);

                    ViewBag.Klinikler = new SelectList(await _context.Klinikler.ToListAsync(), "Id", "Ad", veteriner.KlinikId);
                    ViewBag.TumHizmetler = await _context.Hizmetler.ToListAsync();
                    return View(veteriner);
                }

                await _userManager.AddToRoleAsync(yeniKullanici, "Veteriner");
                veteriner.ApplicationUserId = yeniKullanici.Id;

                // 2. Seçilen hizmetleri hekime ata (Çoka-Çok ilişki)
                if (seciliHizmetler != null)
                {
                    veteriner.Hizmetler = await _context.Hizmetler
                        .Where(h => seciliHizmetler.Contains(h.Id))
                        .ToListAsync();
                }

                _context.Veterinerler.Add(veteriner);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Veterinerler));
            }

            ViewBag.Klinikler = new SelectList(await _context.Klinikler.ToListAsync(), "Id", "Ad", veteriner.KlinikId);
            ViewBag.TumHizmetler = await _context.Hizmetler.ToListAsync();
            return View(veteriner);
        }

        public async Task<IActionResult> VeterinerDuzenle(int id)
        {
            var veteriner = await _context.Veterinerler
                .Include(v => v.Hizmetler)
                .FirstOrDefaultAsync(v => v.Id == id);

            if (veteriner == null) return NotFound();

            ViewBag.Klinikler = new SelectList(await _context.Klinikler.ToListAsync(), "Id", "Ad", veteriner.KlinikId);
            ViewBag.TumHizmetler = await _context.Hizmetler.ToListAsync();
            return View(veteriner);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> VeterinerDuzenle(int id, Veteriner veteriner, int[] seciliHizmetler)
        {
            if (id != veteriner.Id) return BadRequest();

            var mevcutVet = await _context.Veterinerler
                .Include(v => v.Hizmetler)
                .FirstOrDefaultAsync(v => v.Id == id);

            if (mevcutVet == null) return NotFound();

            if (ModelState.IsValid)
            {
                mevcutVet.AdSoyad = veteriner.AdSoyad;
                mevcutVet.UzmanlikAlani = veteriner.UzmanlikAlani;
                mevcutVet.MesaiBaslangic = veteriner.MesaiBaslangic;
                mevcutVet.MesaiBitis = veteriner.MesaiBitis;
                mevcutVet.KlinikId = veteriner.KlinikId;

                // Hizmet listesini güncelle
                mevcutVet.Hizmetler.Clear();
                if (seciliHizmetler != null)
                {
                    var hizmetler = await _context.Hizmetler
                        .Where(h => seciliHizmetler.Contains(h.Id))
                        .ToListAsync();
                    foreach (var h in hizmetler) mevcutVet.Hizmetler.Add(h);
                }

                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Veterinerler));
            }

            ViewBag.Klinikler = new SelectList(await _context.Klinikler.ToListAsync(), "Id", "Ad", veteriner.KlinikId);
            ViewBag.TumHizmetler = await _context.Hizmetler.ToListAsync();
            return View(veteriner);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> VeterinerSil(int id)
        {
            var veteriner = await _context.Veterinerler.FindAsync(id);
            if (veteriner != null)
            {
                _context.Veterinerler.Remove(veteriner);
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Veterinerler));
        }
    }
}