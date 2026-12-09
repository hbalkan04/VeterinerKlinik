namespace VeterinerKlinik.Web.Models;

public enum RandevuDurumu
{
    Bekliyor,
    Onaylandi,
    Tamamlandi,
    IptalEdildi
}

public class Randevu
{
    public int Id { get; set; }

    public int HayvanId { get; set; }
    public Hayvan? Hayvan { get; set; }

    public int VeterinerId { get; set; }
    public Veteriner? Veteriner { get; set; }

    public DateTime Tarih { get; set; }
    public string? Aciklama { get; set; }
    public RandevuDurumu Durum { get; set; } = RandevuDurumu.Bekliyor;
}
