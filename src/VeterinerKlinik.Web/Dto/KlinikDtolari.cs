using VeterinerKlinik.Web.Models;

namespace VeterinerKlinik.Web.Dto;

// REST API ve MCP araçlarının döndürdüğü veri yapıları. Entity'ler doğrudan dışarı
// verilmiyor: hem döngüsel ilişkiler (Hayvan -> Sahip -> Hayvanlar) JSON'u bozar,
// hem de KullaniciId gibi iç alanlar dışarı sızmamalı.

public record CalismaSaatiDto(string Gun, string Baslangic, string Bitis);

public record VeterinerDto(int Id, string AdSoyad, string? Uzmanlik, List<CalismaSaatiDto> CalismaSaatleri);

public record HizmetDto(int Id, string Ad, int SureDakika, decimal Ucret);

public record HizmetCiroDto(int HizmetId, string Hizmet, int RandevuSayisi, decimal Ciro);

public record BosSaatlerDto(int VeterinerId, int HizmetId, DateOnly Gun, List<string> Saatler);

public static class DtoDonusumleri
{
    private static readonly string[] GunAdlari =
        { "Pazar", "Pazartesi", "Salı", "Çarşamba", "Perşembe", "Cuma", "Cumartesi" };

    public static string GunAdi(DayOfWeek gun) => GunAdlari[(int)gun];

    public static VeterinerDto ToDto(this Veteriner v) => new(
        v.Id,
        v.AdSoyad,
        v.Uzmanlik,
        v.Musaitlikler
            .OrderBy(m => ((int)m.Gun + 6) % 7) // Pazartesi ilk sırada
            .ThenBy(m => m.Baslangic)
            .Select(m => new CalismaSaatiDto(GunAdi(m.Gun), m.Baslangic.ToString(@"hh\:mm"), m.Bitis.ToString(@"hh\:mm")))
            .ToList());

    public static HizmetDto ToDto(this Hizmet h) => new(h.Id, h.Ad, h.SureDakika, h.Ucret);
}
