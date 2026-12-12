using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Web.Data;
using VeterinerKlinik.Web.Models;

namespace VeterinerKlinik.Web.Controllers;

// Hizmet listesini herkes görebilir, ekleme/düzenleme/silme sadece Admin'e açık.
[Authorize(Roles = Roller.Admin)]
public class HizmetlerController : Controller
{
    private readonly VeterinerKlinikDbContext _db;

    public HizmetlerController(VeterinerKlinikDbContext db)
    {
        _db = db;
    }

    [AllowAnonymous]
    public async Task<IActionResult> Index()
    {
        var hizmetler = await _db.Hizmetler
            .AsNoTracking()
            .OrderBy(h => h.Ad)
            .ToListAsync();
        return View(hizmetler);
    }

    [HttpGet]
    public IActionResult Ekle() => View(new Hizmet { SureDakika = 30 });

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Ekle([Bind("Ad,SureDakika,Ucret")] Hizmet hizmet)
    {
        if (await _db.Hizmetler.AnyAsync(h => h.Ad == hizmet.Ad))
            ModelState.AddModelError(nameof(Hizmet.Ad), "Bu isimde bir hizmet zaten var.");

        if (!ModelState.IsValid)
            return View(hizmet);

        _db.Hizmetler.Add(hizmet);
        await _db.SaveChangesAsync();
        TempData["Mesaj"] = $"\"{hizmet.Ad}\" hizmeti eklendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Duzenle(int id)
    {
        var hizmet = await _db.Hizmetler.FindAsync(id);
        if (hizmet is null)
            return NotFound();
        return View(hizmet);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(int id, [Bind("Id,Ad,SureDakika,Ucret")] Hizmet hizmet)
    {
        if (id != hizmet.Id)
            return BadRequest();

        if (await _db.Hizmetler.AnyAsync(h => h.Ad == hizmet.Ad && h.Id != id))
            ModelState.AddModelError(nameof(Hizmet.Ad), "Bu isimde bir hizmet zaten var.");

        if (!ModelState.IsValid)
            return View(hizmet);

        var kayit = await _db.Hizmetler.FindAsync(id);
        if (kayit is null)
            return NotFound();

        kayit.Ad = hizmet.Ad;
        kayit.SureDakika = hizmet.SureDakika;
        kayit.Ucret = hizmet.Ucret;
        await _db.SaveChangesAsync();
        TempData["Mesaj"] = "Hizmet güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Sil(int id)
    {
        var hizmet = await _db.Hizmetler.AsNoTracking().FirstOrDefaultAsync(h => h.Id == id);
        if (hizmet is null)
            return NotFound();

        ViewBag.RandevuSayisi = await _db.Randevular.CountAsync(r => r.HizmetId == id);
        return View(hizmet);
    }

    [HttpPost, ActionName("Sil")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SilOnay(int id)
    {
        var hizmet = await _db.Hizmetler.FindAsync(id);
        if (hizmet is null)
            return NotFound();

        // Randevuda kullanılan hizmet silinemez (DbContext'te Restrict)
        if (await _db.Randevular.AnyAsync(r => r.HizmetId == id))
        {
            TempData["Hata"] = "Bu hizmete ait randevular olduğu için silinemez.";
            return RedirectToAction(nameof(Index));
        }

        _db.Hizmetler.Remove(hizmet);
        await _db.SaveChangesAsync();
        TempData["Mesaj"] = $"\"{hizmet.Ad}\" hizmeti silindi.";
        return RedirectToAction(nameof(Index));
    }
}
