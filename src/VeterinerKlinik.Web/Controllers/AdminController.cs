using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Web.Data;
using VeterinerKlinik.Web.Models;
using VeterinerKlinik.Web.Servisler;
using VeterinerKlinik.Web.ViewModels;

namespace VeterinerKlinik.Web.Controllers;

// Yönetici paneli: özet sayılar, onay bekleyen ve bugünkü randevular, hizmete göre ciro
[Authorize(Roles = Roller.Admin)]
public class AdminController : Controller
{
    private readonly VeterinerKlinikDbContext _db;
    private readonly RaporServisi _rapor;

    public AdminController(VeterinerKlinikDbContext db, RaporServisi rapor)
    {
        _db = db;
        _rapor = rapor;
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

        model.HizmetCirolari = (await _rapor.HizmetCirolariAsync())
            .Select(h => new HizmetCirosu(h.Hizmet, h.RandevuSayisi, h.Ciro))
            .ToList();

        return View(model);
    }
}
