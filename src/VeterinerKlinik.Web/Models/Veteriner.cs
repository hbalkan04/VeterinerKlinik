namespace VeterinerKlinik.Web.Models;

public class Veteriner
{
    public int Id { get; set; }
    public string AdSoyad { get; set; } = string.Empty;
    public string? Uzmanlik { get; set; }

    public ICollection<Randevu> Randevular { get; set; } = new List<Randevu>();
}
