using System.ComponentModel.DataAnnotations;

namespace VetClinicSystem.Models
{
    public class Veteriner
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Veteriner hekim adi zorunludur.")]
        [StringLength(100)]
        public string AdSoyad { get; set; } = string.Empty;

        [StringLength(100)]
        public string UzmanlikAlani { get; set;  } = string.Empty;

        [Required]
        public TimeSpan MesaiBaslangic { get; set; } = new TimeSpan(9, 0, 0);

        [Required]
        public TimeSpan MesaiBitis { get; set; } = new TimeSpan(17, 0, 0);

        public int KlinikId { get; set; }
        public Klinik? Klinik { get; set; }

        public string? ApplicationUserId { get; set; }
        public ApplicationUser? ApplicationUser { get; set; }

        public ICollection<Hizmet> Hizmetler { get; set; } = new List<Hizmet>();

        public ICollection<Randevu> Randevular { get; set; } = new List<Randevu>();
    }
}
