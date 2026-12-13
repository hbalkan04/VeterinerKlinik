using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinik.Web.ViewModels;

public class MuayeneNotuViewModel
{
    public int RandevuId { get; set; }

    [Required(ErrorMessage = "Muayene notu boş olamaz.")]
    [StringLength(2000, ErrorMessage = "Muayene notu en fazla 2000 karakter olabilir.")]
    [Display(Name = "Muayene Notu")]
    public string Not { get; set; } = string.Empty;
}
