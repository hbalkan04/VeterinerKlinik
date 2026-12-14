using System.ComponentModel.DataAnnotations;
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

public record HayvanDto(int Id, string Ad, string Tur, string? Irk, DateTime? DogumTarihi, decimal? Kilo, int SahipId, string SahipAdi);

public record AsiKaydiDto(int Id, string AsiAdi, DateTime YapilmaTarihi, DateTime? SonrakiDozTarihi);

public record AsiGecmisiDto(int HayvanId, string HayvanAdi, List<AsiKaydiDto> Asilar, AsiKaydiDto? SiradakiDoz);

public record RandevuDto(
    int Id,
    DateTime Tarih,
    DateTime Bitis,
    RandevuDurumu Durum,
    int HayvanId,
    string HayvanAdi,
    int VeterinerId,
    string VeterinerAdi,
    int HizmetId,
    string HizmetAdi,
    decimal Ucret,
    string? Aciklama,
    string? MuayeneNotu);

// POST api/randevular gövdesi. Saat/çakışma kuralları RandevuServisi'nde kontrol edilir.
public class RandevuOlusturDto
{
    [Required(ErrorMessage = "hayvanId zorunludur.")]
    [Range(1, int.MaxValue, ErrorMessage = "hayvanId geçersiz.")]
    public int? HayvanId { get; set; }

    [Required(ErrorMessage = "veterinerId zorunludur.")]
    [Range(1, int.MaxValue, ErrorMessage = "veterinerId geçersiz.")]
    public int? VeterinerId { get; set; }

    [Required(ErrorMessage = "hizmetId zorunludur.")]
    [Range(1, int.MaxValue, ErrorMessage = "hizmetId geçersiz.")]
    public int? HizmetId { get; set; }

    [Required(ErrorMessage = "tarih zorunludur (ör. 2026-12-15T10:30).")]
    public DateTime? Tarih { get; set; }

    [StringLength(500, ErrorMessage = "Açıklama en fazla 500 karakter olabilir.")]
    public string? Aciklama { get; set; }
}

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

    public static AsiKaydiDto ToDto(this AsiKaydi a) => new(a.Id, a.AsiAdi, a.YapilmaTarihi, a.SonrakiDozTarihi);

    // EF sorgusunda Select içinde kullanılır, SQL'e çevrilir
    public static IQueryable<RandevuDto> DtoyaCevir(this IQueryable<Randevu> sorgu) =>
        sorgu.Select(r => new RandevuDto(
            r.Id,
            r.Tarih,
            r.Tarih.AddMinutes(r.Hizmet!.SureDakika),
            r.Durum,
            r.HayvanId,
            r.Hayvan!.Ad,
            r.VeterinerId,
            r.Veteriner!.AdSoyad,
            r.HizmetId,
            r.Hizmet.Ad,
            r.Hizmet.Ucret,
            r.Aciklama,
            r.MuayeneNotu));

    public static IQueryable<HayvanDto> DtoyaCevir(this IQueryable<Hayvan> sorgu) =>
        sorgu.Select(h => new HayvanDto(h.Id, h.Ad, h.Tur, h.Irk, h.DogumTarihi, h.Kilo, h.SahipId, h.Sahip!.AdSoyad));
}
