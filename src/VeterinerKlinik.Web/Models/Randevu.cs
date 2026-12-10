using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinik.Web.Models;

public enum RandevuDurumu
{
    Bekliyor,
    [Display(Name = "Onaylandı")]
    Onaylandi,
    [Display(Name = "Tamamlandı")]
    Tamamlandi,
    [Display(Name = "İptal Edildi")]
    IptalEdildi
}

public class Randevu
{
    public int Id { get; set; }

    [Display(Name = "Hayvan")]
    public int HayvanId { get; set; }
    public Hayvan? Hayvan { get; set; }

    [Display(Name = "Veteriner")]
    public int VeterinerId { get; set; }
    public Veteriner? Veteriner { get; set; }

    [Required(ErrorMessage = "Randevu tarihi zorunludur.")]
    [DataType(DataType.DateTime)]
    [Display(Name = "Randevu Tarihi")]
    public DateTime Tarih { get; set; }

    [StringLength(500)]
    [Display(Name = "Açıklama")]
    public string? Aciklama { get; set; }

    [Display(Name = "Durum")]
    public RandevuDurumu Durum { get; set; } = RandevuDurumu.Bekliyor;
}
