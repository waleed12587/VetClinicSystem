using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetClinicSystem.Models;

namespace VetClinicSystem.Data
{
    public static class DbSeeder
    {
        public static async Task SeedVerileriYukleAsync(IServiceProvider serviceProvider)
        {
            var roleManager = serviceProvider.GetRequiredService<RoleManager<IdentityRole>>();
            var userManager = serviceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var context = serviceProvider.GetRequiredService<ApplicationDbContext>();

            // 1. Bekleyen migration varsa veritabanını otomatik güncelle
            await context.Database.MigrateAsync();

            // 2. Zorunlu 3 rolü oluştur (Admin, Veteriner, Uye)
            string[] roller = { "Admin", "Veteriner", "Uye" };
            foreach (var rol in roller)
            {
                if (!await roleManager.RoleExistsAsync(rol))
                {
                    await roleManager.CreateAsync(new IdentityRole(rol));
                }
            }

            // 3. Ödevde istenen varsayılan Admin hesabını oluştur
            // NOT: Kendi öğrenci numaranı buraya yazmalısın!
            string adminEmail = "b221210580@sakarya.edu.tr";
            string adminSifre = "sau";

            var adminKullanici = await userManager.FindByEmailAsync(adminEmail);
            if (adminKullanici == null)
            {
                adminKullanici = new ApplicationUser
                {
                    UserName = adminEmail,
                    Email = adminEmail,
                    AdSoyad = "Sistem Yöneticisi (Admin)",
                    EmailConfirmed = true
                };

                var sonuc = await userManager.CreateAsync(adminKullanici, adminSifre);
                if (sonuc.Succeeded)
                {
                    await userManager.AddToRoleAsync(adminKullanici, "Admin");
                }
            }

            // 4. Başlangıç için örnek bir klinik ve temel hizmetler ekle
            if (!await context.Klinikler.AnyAsync())
            {
                var klinik = new Klinik
                {
                    Ad = "SAÜ Merkez Veteriner Kliniği",
                    Adres = "Serdivan, Sakarya",
                    Telefon = "0264 295 00 00",
                    AcilisSaati = new TimeSpan(9, 0, 0),
                    KapanisSaati = new TimeSpan(18, 0, 0)
                };
                context.Klinikler.Add(klinik);
                await context.SaveChangesAsync();

                context.Hizmetler.AddRange(
                    new Hizmet { Ad = "Genel Muayene", Aciklama = "Detaylı fiziksel kontrol", SureDakika = 30, Ucret = 500, KlinikId = klinik.Id },
                    new Hizmet { Ad = "Aşı Uygulaması", Aciklama = "Rutin ve koruyucu aşılar", SureDakika = 20, Ucret = 400, KlinikId = klinik.Id },
                    new Hizmet { Ad = "Diş Temizliği", Aciklama = "Ultrasonik diş taşı temizliği", SureDakika = 45, Ucret = 1200, KlinikId = klinik.Id }
                );
                await context.SaveChangesAsync();
            }
        }
    }
}