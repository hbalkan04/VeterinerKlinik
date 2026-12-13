using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinik.Web.Models;

// Veterinerin haftalık çalışma saatleri. Bir gün için birden fazla aralık olabilir
// (ör. 09:00-12:00 ve 13:00-17:00, arada öğle arası).
public class VeterinerMusaitlik
{
    public int Id { get; set; }

    [Display(Name = "Veteriner")]
    public int VeterinerId { get; set; }
    public Veteriner? Veteriner { get; set; }

    [Display(Name = "Gün")]
    public DayOfWeek Gun { get; set; }

    [DataType(DataType.Time)]
    [Display(Name = "Başlangıç")]
    public TimeSpan Baslangic { get; set; }

    [DataType(DataType.Time)]
    [Display(Name = "Bitiş")]
    public TimeSpan Bitis { get; set; }
}
