using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinik.Web.Models;

public class Veteriner
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Ad soyad zorunludur.")]
    [StringLength(100)]
    [Display(Name = "Ad Soyad")]
    public string AdSoyad { get; set; } = string.Empty;

    [StringLength(100)]
    [Display(Name = "Uzmanlık")]
    public string? Uzmanlik { get; set; }

    // Veterinerin giriş yaptığı hesap (Veteriner rolünde)
    public string? KullaniciId { get; set; }
    public Kullanici? Kullanici { get; set; }

    public ICollection<Randevu> Randevular { get; set; } = new List<Randevu>();
    public ICollection<VeterinerMusaitlik> Musaitlikler { get; set; } = new List<VeterinerMusaitlik>();
}
