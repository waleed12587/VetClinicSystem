using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace VetClinicSystem.Models
{
    public class Hizmet
    {
        public int Id { get; set;  }

        [Required(ErrorMessage = "Hizmet adi zorunludur.")]
        [StringLength(100)]
        public string Ad { get; set; } = string.Empty;

        [StringLength(500)]
        public string? Aciklama { get; set; }

        [Required(ErrorMessage ="Himet suresi zorunludur.")]
        [Range(10,40,ErrorMessage ="sure 10 480 dakika arasinda olmalidir.")]
        public int SureDakika { get; set; }

        [Required(ErrorMessage = "Ücret bilgisi zorunludur.")]
        [Column(TypeName = "decimal(10,2)")]
        [Range(0, 100000)]
        public decimal Ucret { get; set; }

        public int KlinikId { get; set; }
        public Klinik? Klinik { get; set; }

        public ICollection<Veteriner> Veterinerler { get; set; } = new List<Veteriner>();
    }
}
