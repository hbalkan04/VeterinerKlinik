using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Web.Data;
using VeterinerKlinik.Web.Models;
using VeterinerKlinik.Web.ViewModels;

namespace VeterinerKlinik.Web.Controllers;

// Yönetici paneli: özet sayılar, onay bekleyen ve bugünkü randevular, hizmete göre ciro
[Authorize(Roles = Roller.Admin)]
public class AdminController : Controller
{
    private readonly VeterinerKlinikDbContext _db;

    public AdminController(VeterinerKlinikDbContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index()
    {
        var bugun = DateTime.Today;
        var yarin = bugun.AddDays(1);

        var randevular = _db.Randevular
            .AsNoTracking()
            .Include(r => r.Hayvan).ThenInclude(h => h!.Sahip)
            .Include(r => r.Veteriner)
            .Include(r => r.Hizmet);

        var model = new AdminPaneliViewModel
        {
            SahipSayisi = await _db.Sahipler.CountAsync(),
            HayvanSayisi = await _db.Hayvanlar.CountAsync(),
            VeterinerSayisi = await _db.Veterinerler.CountAsync(),
            BekleyenRandevuSayisi = await _db.Randevular.CountAsync(r => r.Durum == RandevuDurumu.Bekliyor),

            BekleyenRandevular = await randevular
                .Where(r => r.Durum == RandevuDurumu.Bekliyor)
                .OrderBy(r => r.Tarih)
                .Take(10)
                .ToListAsync(),

            BugunkuRandevular = await randevular
                .Where(r => r.Tarih >= bugun && r.Tarih < yarin)
                .Where(r => r.Durum == RandevuDurumu.Onaylandi || r.Durum == RandevuDurumu.Tamamlandi)
                .OrderBy(r => r.Tarih)
                .ToListAsync(),

            YaklasanAsilar = await _db.AsiKayitlari
                .AsNoTracking()
                .Where(a => a.SonrakiDozTarihi != null && a.SonrakiDozTarihi >= bugun && a.SonrakiDozTarihi < bugun.AddDays(30))
                .OrderBy(a => a.SonrakiDozTarihi)
                .Select(a => new YaklasanAsi(a.HayvanId, a.Hayvan!.Ad, a.AsiAdi, a.SonrakiDozTarihi!.Value))
                .ToListAsync()
        };

        // SQLite decimal toplamayı SQL'de yapamadığı için gruplama bellekte
        var tamamlananlar = await _db.Randevular
            .AsNoTracking()
            .Where(r => r.Durum == RandevuDurumu.Tamamlandi)
            .Select(r => new { r.Hizmet!.Ad, r.Hizmet.Ucret })
            .ToListAsync();
        model.HizmetCirolari = tamamlananlar
            .GroupBy(r => r.Ad)
            .Select(g => new HizmetCirosu(g.Key, g.Count(), g.Sum(r => r.Ucret)))
            .OrderByDescending(h => h.Ciro)
            .ToList();

        return View(model);
    }
}
