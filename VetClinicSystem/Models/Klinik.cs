using System.ComponentModel.DataAnnotations;


namespace VetClinicSystem.Models
{
    public class Klinik
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Kilinik adi zorunludur.")]
        [StringLength(150)]
        public string Ad { get; set; } = string.Empty;

        [EmailAddress(ErrorMessage = "Mail adresi ugun degil.")]
        public string Adress { get; set;  } = string.Empty;

        [Phone]
        public string? Telefon { get; set; }

        [Required]
        public TimeSpan AcilisSaaati { get; set; } = new TimeSpan(9, 0, 0);

        [Required]
        public TimeSpan KapanisSaati { get; set; } = new TimeSpan(18,0, 0);

        public ICollection<Veteriner> Veterinerler { get; set; } = new List<Veteriner>();
        public ICollection<Hizmet> HIzmetler{ get; set; } = new List<Hizmet>();

    }

}
