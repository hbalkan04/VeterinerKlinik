using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Web.Data;
using VeterinerKlinik.Web.Dto;
using VeterinerKlinik.Web.Models;

namespace VeterinerKlinik.Web.Servisler;

// Admin paneli ve REST API'nin ortak kullandığı raporlar
public class RaporServisi
{
    private readonly VeterinerKlinikDbContext _db;

    public RaporServisi(VeterinerKlinikDbContext db)
    {
        _db = db;
    }

    // Tamamlanan randevulardan hizmete göre ciro. Tarih aralığı verilmezse tüm zamanlar.
    public async Task<List<HizmetCiroDto>> HizmetCirolariAsync(DateTime? baslangic = null, DateTime? bitis = null)
    {
        var sorgu = _db.Randevular
            .AsNoTracking()
            .Where(r => r.Durum == RandevuDurumu.Tamamlandi);

        if (baslangic is not null)
            sorgu = sorgu.Where(r => r.Tarih >= baslangic);
        if (bitis is not null)
            sorgu = sorgu.Where(r => r.Tarih < bitis);

        // SQLite decimal toplamayı SQL'de yapamadığı için gruplama bellekte
        var tamamlananlar = await sorgu
            .Select(r => new { r.HizmetId, r.Hizmet!.Ad, r.Hizmet.Ucret })
            .ToListAsync();

        return tamamlananlar
            .GroupBy(r => new { r.HizmetId, r.Ad })
            .Select(g => new HizmetCiroDto(g.Key.HizmetId, g.Key.Ad, g.Count(), g.Sum(r => r.Ucret)))
            .OrderByDescending(h => h.Ciro)
            .ToList();
    }
}
