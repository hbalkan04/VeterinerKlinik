using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace VeterinerKlinik.Web.Models;

// Uygulamaya giriş yapan herkes (Admin, Veteriner, Üye) bu tabloda tutulur.
public class Kullanici : IdentityUser
{
    [Required]
    [StringLength(100)]
    [Display(Name = "Ad Soyad")]
    public string AdSoyad { get; set; } = string.Empty;
}
