namespace VeterinerKlinik.Web.Models;

public class Hayvan
{
    public int Id { get; set; }
    public string Ad { get; set; } = string.Empty;
    public string Tur { get; set; } = string.Empty;
    public string? Irk { get; set; }
    public DateTime? DogumTarihi { get; set; }

    public int SahipId { get; set; }
    public Sahip? Sahip { get; set; }

    public ICollection<Randevu> Randevular { get; set; } = new List<Randevu>();
}
