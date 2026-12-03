using Microsoft.EntityFrameworkCore;
using VetClinicSystem.Data;
using VetClinicSystem.DTOs;
using VetClinicSystem.Models;

namespace VetClinicSystem.Services
{
    public class KlinikIslemService : IKlinikIslemService
    {
        private readonly ApplicationDbContext _context;

        public KlinikIslemService(ApplicationDbContext context)
        {
            _context = context;
        }

        // 1. Tüm veterinerleri ve verebildikleri hizmetleri LINQ ile getirir
        public async Task<List<VeterinerDto>> TumVeterinerleriGetirAsync()
        {
            return await _context.Veterinerler
                .Include(v => v.Hizmetler)
                .Select(v => new VeterinerDto
                {
                    Id = v.Id,
                    AdSoyad = v.AdSoyad,
                    UzmanlikAlani = v.UzmanlikAlani,
                    MesaiSaatleri = $"{v.MesaiBaslangic:hh\\:mm} - {v.MesaiBitis:hh\\:mm}",
                    VerebildigiHizmetler = v.Hizmetler.Select(h => h.Ad).ToList()
                })
                .ToListAsync();
        }

        // 2. Seçilen hizmet ve tarih için uygun veterinerleri ve boş saat dilimlerini hesaplar
        public async Task<List<UygunSaatDto>> UygunSaatleriGetirAsync(int hizmetId, DateTime tarih)
        {
            var hizmet = await _context.Hizmetler.FindAsync(hizmetId);
            if (hizmet == null) return new List<UygunSaatDto>();

            // Bu hizmeti verebilen veterinerleri getir
            var veterinerler = await _context.Veterinerler
                .Include(v => v.Hizmetler)
                .Include(v => v.Randevular.Where(r => r.RandevuTarihi.Date == tarih.Date && r.Durum != RandevuDurumu.Reddedildi))
                .Where(v => v.Hizmetler.Any(h => h.Id == hizmetId))
                .ToListAsync();

            var sonuc = new List<UygunSaatDto>();

            foreach (var vet in veterinerler)
            {
                var musaitSaatler = new List<string>();
                var suAnkiSaat = vet.MesaiBaslangic;

                // Hekimin mesaisi boyunca 30 dakikalık adımlarla uygun aralıkları kontrol et
                while (suAnkiSaat.Add(TimeSpan.FromMinutes(hizmet.SureDakika)) <= vet.MesaiBitis)
                {
                    var adayBaslangic = tarih.Date.Add(suAnkiSaat);
                    var adayBitis = adayBaslangic.AddMinutes(hizmet.SureDakika);

                    // Geçmiş saatleri ele
                    if (adayBaslangic > DateTime.Now)
                    {
                        // Mevcut randevularla çakışma kontrolü (Hizmet süresi dahil!)
                        bool cakismaVar = vet.Randevular.Any(r =>
                            adayBaslangic < r.BitisTarihi && adayBitis > r.RandevuTarihi);

                        if (!cakismaVar)
                        {
                            musaitSaatler.Add(suAnkiSaat.ToString(@"hh\:mm"));
                        }
                    }

                    suAnkiSaat = suAnkiSaat.Add(TimeSpan.FromMinutes(30));
                }

                sonuc.Add(new UygunSaatDto
                {
                    VeterinerId = vet.Id,
                    VeterinerAdSoyad = vet.AdSoyad,
                    UzmanlikAlani = vet.UzmanlikAlani,
                    MusaitSaatler = musaitSaatler
                });
            }

            return sonuc;
        }

        // 3. Evcil hayvanın aşı geçmişini ve yaklaşan aşılarını getirir (Yetki kontrollü)
        public async Task<List<AsiTakvimiDto>> AsiTakvimiGetirAsync(string hayvanAdi, string kullaniciId, bool adminMi)
        {
            var sorgu = _context.AsiKayitlari
                .Include(a => a.EvcilHayvan)
                .Where(a => a.EvcilHayvan != null && a.EvcilHayvan.Ad.ToLower() == hayvanAdi.ToLower());

            // Admin değilse sadece kendi hayvanının aşılarını görebilir!
            if (!adminMi)
            {
                sorgu = sorgu.Where(a => a.EvcilHayvan!.SahipId == kullaniciId);
            }

            return await sorgu
                .OrderByDescending(a => a.YapildigiTarih)
                .Select(a => new AsiTakvimiDto
                {
                    HayvanAdi = a.EvcilHayvan!.Ad,
                    AsiAdi = a.AsiAdi,
                    YapildigiTarih = a.YapildigiTarih,
                    SonrakiDozTarihi = a.SonrakiDozTarihi,
                    Durum = a.SonrakiDozTarihi.HasValue && a.SonrakiDozTarihi.Value >= DateTime.Today
                        ? "Yaklaşan Aşı"
                        : "Tamamlandı"
                })
                .ToListAsync();
        }

        // 4. Randevu oluşturur; mesai saati, yetki ve çakışma kurallarını denetler
        public async Task<IslemSonucDto> RandevuOlusturAsync(RandevuOlusturDto dto, string kullaniciId, bool adminMi)
        {
            var hayvan = await _context.EvcilHayvanlar.FindAsync(dto.EvcilHayvanId);
            if (hayvan == null)
                return new IslemSonucDto { Basarili = false, Mesaj = "Evcil hayvan bulunamadı." };

            // Yetkilendirme kontrolü: Üye başkasının hayvanına randevu alamaz
            if (!adminMi && hayvan.SahipId != kullaniciId)
                return new IslemSonucDto { Basarili = false, Mesaj = "Bu evcil hayvan üzerinde işlem yapma yetkiniz yok." };

            var hizmet = await _context.Hizmetler.FindAsync(dto.HizmetId);
            if (hizmet == null)
                return new IslemSonucDto { Basarili = false, Mesaj = "Seçilen hizmet bulunamadı." };

            var veteriner = await _context.Veterinerler
                .Include(v => v.Hizmetler)
                .FirstOrDefaultAsync(v => v.Id == dto.VeterinerId);

            if (veteriner == null)
                return new IslemSonucDto { Basarili = false, Mesaj = "Seçilen veteriner hekim bulunamadı." };

            // Hekim bu hizmeti verebiliyor mu kontrolü
            if (!veteriner.Hizmetler.Any(h => h.Id == dto.HizmetId))
                return new IslemSonucDto { Basarili = false, Mesaj = $"{veteriner.AdSoyad} bu hizmeti vermemektedir." };

            // Geçmiş tarih kontrolü
            if (dto.RandevuTarihi <= DateTime.Now)
                return new IslemSonucDto { Basarili = false, Mesaj = "Geçmiş bir tarih veya saate randevu alınamaz." };

            // Hizmet süresini ekleyerek bitiş saatini hesapla
            DateTime bitisTarihi = dto.RandevuTarihi.AddMinutes(hizmet.SureDakika);

            // Hekimin mesai saatleri içinde mi kontrolü
            if (dto.RandevuTarihi.TimeOfDay < veteriner.MesaiBaslangic || bitisTarihi.TimeOfDay > veteriner.MesaiBitis)
            {
                return new IslemSonucDto
                {
                    Basarili = false,
                    Mesaj = $"Seçilen saat hekimin mesai saatleri ({veteriner.MesaiBaslangic:hh\\:mm} - {veteriner.MesaiBitis:hh\\:mm}) dışındadır."
                };
            }

            // Çakışma kontrolü (Reddedilmeyen tüm randevularla zaman kesişimi)
            bool cakismaVar = await _context.Randevular.AnyAsync(r =>
                r.VeterinerId == dto.VeterinerId &&
                r.Durum != RandevuDurumu.Reddedildi &&
                dto.RandevuTarihi < r.BitisTarihi &&
                bitisTarihi > r.RandevuTarihi);

            if (cakismaVar)
            {
                return new IslemSonucDto
                {
                    Basarili = false,
                    Mesaj = $"Seçilen saatte ({dto.RandevuTarihi:HH:mm} - {bitisTarihi:HH:mm}) hekimin başka bir randevusu ile çakışma var."
                };
            }

            // Tüm kontroller geçtiyse "Bekliyor" durumunda randevuyu kaydet
            var yeniRandevu = new Randevu
            {
                EvcilHayvanId = dto.EvcilHayvanId,
                VeterinerId = dto.VeterinerId,
                HizmetId = dto.HizmetId,
                RandevuTarihi = dto.RandevuTarihi,
                BitisTarihi = bitisTarihi,
                SureDakika = hizmet.SureDakika,
                Ucret = hizmet.Ucret,
                Durum = RandevuDurumu.Bekliyor
            };

            _context.Randevular.Add(yeniRandevu);
            await _context.SaveChangesAsync();

            return new IslemSonucDto
            {
                Basarili = true,
                Mesaj = "Randevunuz 'Bekliyor' durumunda başarıyla oluşturuldu.",
                OlusturulanId = yeniRandevu.Id
            };
        }

        // 5. Hizmet türüne göre randevu sayısı ve toplam ciro raporu (LINQ GroupBy)
        public async Task<List<HizmetRaporDto>> HizmetCiroRaporuGetirAsync()
        {
            return await _context.Randevular
                .Include(r => r.Hizmet)
                .Where(r => r.Durum == RandevuDurumu.Onaylandi || r.Durum == RandevuDurumu.Tamamlandi)
                .GroupBy(r => r.Hizmet!.Ad)
                .Select(g => new HizmetRaporDto
                {
                    HizmetAdi = g.Key,
                    ToplamRandevuSayisi = g.Count(),
                    ToplamCiro = g.Sum(r => r.Ucret)
                })
                .ToListAsync();
        }
    }
}