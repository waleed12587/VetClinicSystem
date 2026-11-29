using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;

namespace VetClinicSystem.Models
{
    public class ApplicationUser:IdentityUser
    {
        [Required(ErrorMessage = "Ad Soyad alani zorunludur.")]
        [StringLength(100)]
        public string AdSoyad { get; set; } = string.Empty;

        public ICollection<EvcilHayvan> EvcilHayvanlar { get; set; } = new List<EvcilHayvan>();
    }
}
