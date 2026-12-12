using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinik.Web.Models;

public class Hayvan
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Hayvan adı zorunludur.")]
    [StringLength(50)]
    public string Ad { get; set; } = string.Empty;

    [Required(ErrorMessage = "Tür zorunludur.")]
    [StringLength(50)]
    [Display(Name = "Tür")]
    public string Tur { get; set; } = string.Empty;

    [StringLength(50)]
    [Display(Name = "Irk")]
    public string? Irk { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "Doğum Tarihi")]
    public DateTime? DogumTarihi { get; set; }

    [Range(0.01, 200, ErrorMessage = "Kilo 0,01 ile 200 kg arasında olmalıdır.")]
    [Display(Name = "Kilo (kg)")]
    public decimal? Kilo { get; set; }

    [Required(ErrorMessage = "Sahip seçimi zorunludur.")]
    [Display(Name = "Sahip")]
    public int SahipId { get; set; }
    public Sahip? Sahip { get; set; }

    public ICollection<Randevu> Randevular { get; set; } = new List<Randevu>();
    public ICollection<AsiKaydi> AsiKayitlari { get; set; } = new List<AsiKaydi>();
}
