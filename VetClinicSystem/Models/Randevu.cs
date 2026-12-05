using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace VetClinicSystem.Models
{
        public enum RandevuDurumu
        {
        Bekliyor = 0,
        Onaylandi,
        Reddedildi,
        Tamamlandi
        }
    public class Randevu
    {
     public int Id { get; set; }

        [Required(ErrorMessage = "Randevu tarih ve saati zorunludur")]
        public DateTime RandevuTarihi { get; set;  }

        public DateTime BitisTarihi { get; set; }

        public RandevuDurumu Durum { get; set; } = RandevuDurumu.Bekliyor;

        [StringLength(1000)]
        public string? MuayeneNotu { get; set; }

        [Column(TypeName= "decimal(10,2)")]
        public decimal Ucret {  get; set; }
        public int SureDakika { get; set; }

        public int EvcilHayvanId { get; set; }
        public EvcilHayvan? EvcilHayvan { get; set; }

        public int VeterinerId { get; set; }
        public Veteriner? Veteriner { get; set; }

        public int HizmetId { get; set; }
        public Hizmet?Hizmet { get; set; }

    }
}
