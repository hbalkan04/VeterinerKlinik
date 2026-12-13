using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinik.Web.ViewModels;

public class RandevuEkleViewModel
{
    [Required(ErrorMessage = "Hayvan seçimi zorunludur.")]
    [Display(Name = "Hayvan")]
    public int? HayvanId { get; set; }

    [Required(ErrorMessage = "Hizmet seçimi zorunludur.")]
    [Display(Name = "Hizmet")]
    public int? HizmetId { get; set; }

    [Required(ErrorMessage = "Veteriner seçimi zorunludur.")]
    [Display(Name = "Veteriner")]
    public int? VeterinerId { get; set; }

    [Required(ErrorMessage = "Gün seçimi zorunludur.")]
    [DataType(DataType.Date)]
    [Display(Name = "Gün")]
    public DateTime? Gun { get; set; }

    [Required(ErrorMessage = "Saat seçimi zorunludur.")]
    [RegularExpression(@"^([01]\d|2[0-3]):[0-5]\d$", ErrorMessage = "Saat SS:dd biçiminde olmalıdır.")]
    [Display(Name = "Saat")]
    public string? Saat { get; set; }

    [StringLength(500, ErrorMessage = "Açıklama en fazla 500 karakter olabilir.")]
    [Display(Name = "Şikayet / Açıklama")]
    public string? Aciklama { get; set; }
}
