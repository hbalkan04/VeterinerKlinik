using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinik.Web.Models;

public class AsiKaydi
{
    public int Id { get; set; }

    [Display(Name = "Hayvan")]
    public int HayvanId { get; set; }
    public Hayvan? Hayvan { get; set; }

    [Required(ErrorMessage = "Aşı adı zorunludur.")]
    [StringLength(100)]
    [Display(Name = "Aşı Adı")]
    public string AsiAdi { get; set; } = string.Empty;

    [DataType(DataType.Date)]
    [Display(Name = "Yapıldığı Tarih")]
    public DateTime YapilmaTarihi { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "Sonraki Doz")]
    public DateTime? SonrakiDozTarihi { get; set; }
}
