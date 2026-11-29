using System.ComponentModel.DataAnnotations;

namespace VetClinicSystem.Models
{
    public class EvcilHayvan
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Evcil hayvan adı zorunludur.")]
        [StringLength(50)]
        public string Ad { get; set; } = string.Empty;

        [Required(ErrorMessage = "Tür bilgisi zorunludur.")]
        [StringLength(50)]
        public string Tur { get; set; } = string.Empty; // Örn: Kedi, Köpek, Kuş

        [Required(ErrorMessage = "Irk bilgisi zorunludur.")]
        [StringLength(50)]
        public string Irk { get; set; } = string.Empty; // Örn: Tekir, Golden Retriever

        [Required(ErrorMessage = "Doğum tarihi zorunludur.")]
        [DataType(DataType.Date)]
        public DateTime DogumTarihi { get; set; }

        [Required(ErrorMessage = "Kilo bilgisi zorunludur.")]
        [Range(0.05, 200.0, ErrorMessage = "Geçerli bir kilo giriniz.")]
        public double Kilo { get; set; }

        // İsteğe bağlı fotoğraf dosya yolu
        public string? FotografYolu { get; set; }

        // Hayvan sahibinin Identity User ID'si (Yetkilendirme kontrolü için kritik)
        [Required]
        public string SahipId { get; set; } = string.Empty;
        public ApplicationUser? Sahip { get; set; }

        // İlişkiler: Aşı geçmişi ve randevular
        public ICollection<AsiKaydi> AsiKayitlari { get; set; } = new List<AsiKaydi>();
        public ICollection<Randevu> Randevular { get; set; } = new List<Randevu>();
    }
}