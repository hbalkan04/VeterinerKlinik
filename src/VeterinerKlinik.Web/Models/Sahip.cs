using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinik.Web.Models;

public class Sahip
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Ad soyad zorunludur.")]
    [StringLength(100)]
    [Display(Name = "Ad Soyad")]
    public string AdSoyad { get; set; } = string.Empty;

    [Required(ErrorMessage = "Telefon zorunludur.")]
    [Phone(ErrorMessage = "Geçerli bir telefon numarası girin.")]
    [StringLength(20)]
    public string Telefon { get; set; } = string.Empty;

    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi girin.")]
    [StringLength(100)]
    [Display(Name = "E-posta")]
    public string? Email { get; set; }

    // Üye olarak kayıt olan kullanıcının hesabı
    public string? KullaniciId { get; set; }
    public Kullanici? Kullanici { get; set; }

    public ICollection<Hayvan> Hayvanlar { get; set; } = new List<Hayvan>();
}
