using VeterinerKlinik.Web.Models;

namespace VeterinerKlinik.Web.ViewModels;

public class AdminPaneliViewModel
{
    public int SahipSayisi { get; set; }
    public int HayvanSayisi { get; set; }
    public int VeterinerSayisi { get; set; }
    public int BekleyenRandevuSayisi { get; set; }

    public List<Randevu> BekleyenRandevular { get; set; } = new();
    public List<Randevu> BugunkuRandevular { get; set; } = new();
    public List<HizmetCirosu> HizmetCirolari { get; set; } = new();
    public List<YaklasanAsi> YaklasanAsilar { get; set; } = new();

    public decimal ToplamCiro => HizmetCirolari.Sum(h => h.Ciro);
}

public record HizmetCirosu(string Hizmet, int RandevuSayisi, decimal Ciro);

public record YaklasanAsi(int HayvanId, string HayvanAdi, string AsiAdi, DateTime Tarih);
