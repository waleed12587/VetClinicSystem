using System.ComponentModel.DataAnnotations;
using System.Data;

namespace VetClinicSystem.Models
{
    public class AsiKaydi
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Asi adi zorunludur.")]
        [StringLength(100)]
        public string AsiAdi { get; set; } = string.Empty;

        [Required(ErrorMessage = "yapildi tarih zorunludeur.")]
        [DataType(DataType.Date)]
        public DateTime YapildiTarih { get; set; }

        [DataType(DataType.Date)]
        public DateTime? sonrakiDozTarihi { get; set; }

        public int EvcilHayvanId { get; set; }
        public EvcilHayvan? EvcilHayvan { get; set; }
    }
}
