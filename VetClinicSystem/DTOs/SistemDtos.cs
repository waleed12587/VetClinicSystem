namespace VetClinicSystem.DTOs
{
    // REST API ve MCP üzerinden veteriner bilgilerini güvenli şekilde döndürmek için
    public class VeterinerDto
    {
        public int Id { get; set; }
        public string AdSoyad { get; set; } = string.Empty;
        public string UzmanlikAlani { get; set; } = string.Empty;
        public string MesaiSaatleri { get; set; } = string.Empty;
        public List<string> VerebildigiHizmetler { get; set; } = new();
    }

    // Belirli bir tarih ve hizmet için boş saatleri listelemek için
    public class UygunSaatDto
    {
        public int VeterinerId { get; set; }
        public string VeterinerAdSoyad { get; set; } = string.Empty;
        public string UzmanlikAlani { get; set; } = string.Empty;
        public List<string> MusaitSaatler { get; set; } = new();
    }

    // Evcil hayvanın geçmiş ve yaklaşan aşılarını döndürmek için
    public class AsiTakvimiDto
    {
        public string HayvanAdi { get; set; } = string.Empty;
        public string AsiAdi { get; set; } = string.Empty;
        public DateTime YapildigiTarih { get; set; }
        public DateTime? SonrakiDozTarihi { get; set; }
        public string Durum { get; set; } = string.Empty; // "Tamamlandı" veya "Yaklaşıyor"
    }

    // Yeni randevu oluşturma isteği için (MVC, API ve MCP ortak kullanır)
    public class RandevuOlusturDto
    {
        public int EvcilHayvanId { get; set; }
        public int VeterinerId { get; set; }
        public int HizmetId { get; set; }
        public DateTime RandevuTarihi { get; set; }
    }

    // Randevu oluşturma sonucunu ve varsa çakışma nedenini döndürmek için
    public class IslemSonucDto
    {
        public bool Basarili { get; set; }
        public string Mesaj { get; set; } = string.Empty;
        public int? OlusturulanId { get; set; }
    }

    // Hizmet türüne göre randevu sayısı ve ciro raporu (REST API LINQ raporu için)
    public class HizmetRaporDto
    {
        public string HizmetAdi { get; set; } = string.Empty;
        public int ToplamRandevuSayisi { get; set; }
        public decimal ToplamCiro { get; set; }
    }
}