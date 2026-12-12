using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Web.Data;
using VeterinerKlinik.Web.Models;
using VeterinerKlinik.Web.Servisler;

namespace VeterinerKlinik.Web.Controllers;

// Aşı kaydını Admin ve Veteriner girer; üye sadece kendi hayvanlarının aşılarını görür.
[Authorize]
public class AsiKayitlariController : Controller
{
    private readonly VeterinerKlinikDbContext _db;
    private readonly AktifKullanici _aktif;

    public AsiKayitlariController(VeterinerKlinikDbContext db, AktifKullanici aktif)
    {
        _db = db;
        _aktif = aktif;
    }

    // yaklasan=true: önümüzdeki 30 gün içinde sonraki dozu gelen aşılar
    public async Task<IActionResult> Index(bool yaklasan = false)
    {
        var erisilebilir = _aktif.ErisilebilirHayvanlar().Select(h => h.Id);

        var sorgu = _db.AsiKayitlari
            .AsNoTracking()
            .Include(a => a.Hayvan)!.ThenInclude(h => h!.Sahip)
            .Where(a => erisilebilir.Contains(a.HayvanId));

        if (yaklasan)
        {
            var bugun = DateTime.Today;
            var sinir = bugun.AddDays(30);
            sorgu = sorgu.Where(a => a.SonrakiDozTarihi != null
                                     && a.SonrakiDozTarihi >= bugun
                                     && a.SonrakiDozTarihi <= sinir)
                         .OrderBy(a => a.SonrakiDozTarihi);
        }
        else
        {
            sorgu = sorgu.OrderByDescending(a => a.YapilmaTarihi);
        }

        ViewData["Yaklasan"] = yaklasan;
        return View(await sorgu.ToListAsync());
    }

    [HttpGet]
    [Authorize(Roles = Roller.Personel)]
    public async Task<IActionResult> Ekle(int? hayvanId)
    {
        var kayit = new AsiKaydi { YapilmaTarihi = DateTime.Today };
        if (hayvanId is not null)
            kayit.HayvanId = hayvanId.Value;

        await HayvanListesiHazirlaAsync(hayvanId);
        return View(kayit);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roller.Personel)]
    public async Task<IActionResult> Ekle([Bind("HayvanId,AsiAdi,YapilmaTarihi,SonrakiDozTarihi")] AsiKaydi kayit)
    {
        if (!await _db.Hayvanlar.AnyAsync(h => h.Id == kayit.HayvanId))
            ModelState.AddModelError(nameof(AsiKaydi.HayvanId), "Geçerli bir hayvan seçin.");
        TarihleriKontrolEt(kayit);

        if (!ModelState.IsValid)
        {
            await HayvanListesiHazirlaAsync(kayit.HayvanId);
            return View(kayit);
        }

        _db.AsiKayitlari.Add(kayit);
        await _db.SaveChangesAsync();
        TempData["Mesaj"] = $"{kayit.AsiAdi} aşısı kaydedildi.";
        return RedirectToAction("Detay", "Hayvanlar", new { id = kayit.HayvanId });
    }

    [HttpGet]
    [Authorize(Roles = Roller.Personel)]
    public async Task<IActionResult> Duzenle(int id)
    {
        var kayit = await _db.AsiKayitlari
            .AsNoTracking()
            .Include(a => a.Hayvan)
            .FirstOrDefaultAsync(a => a.Id == id);
        if (kayit is null)
            return NotFound();
        return View(kayit);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roller.Personel)]
    public async Task<IActionResult> Duzenle(int id, [Bind("Id,AsiAdi,YapilmaTarihi,SonrakiDozTarihi")] AsiKaydi form)
    {
        if (id != form.Id)
            return BadRequest();

        var kayit = await _db.AsiKayitlari
            .Include(a => a.Hayvan)
            .FirstOrDefaultAsync(a => a.Id == id);
        if (kayit is null)
            return NotFound();

        // Hayvan değiştirilemez, formdaki değer yok sayılır
        form.HayvanId = kayit.HayvanId;
        ModelState.Remove(nameof(AsiKaydi.HayvanId));
        TarihleriKontrolEt(form);

        if (!ModelState.IsValid)
        {
            form.Hayvan = kayit.Hayvan;
            return View(form);
        }

        kayit.AsiAdi = form.AsiAdi;
        kayit.YapilmaTarihi = form.YapilmaTarihi;
        kayit.SonrakiDozTarihi = form.SonrakiDozTarihi;
        await _db.SaveChangesAsync();

        TempData["Mesaj"] = "Aşı kaydı güncellendi.";
        return RedirectToAction("Detay", "Hayvanlar", new { id = kayit.HayvanId });
    }

    [HttpGet]
    [Authorize(Roles = Roller.Personel)]
    public async Task<IActionResult> Sil(int id)
    {
        var kayit = await _db.AsiKayitlari
            .AsNoTracking()
            .Include(a => a.Hayvan)
            .FirstOrDefaultAsync(a => a.Id == id);
        if (kayit is null)
            return NotFound();
        return View(kayit);
    }

    [HttpPost, ActionName("Sil")]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roller.Personel)]
    public async Task<IActionResult> SilOnay(int id)
    {
        var kayit = await _db.AsiKayitlari.FindAsync(id);
        if (kayit is null)
            return NotFound();

        _db.AsiKayitlari.Remove(kayit);
        await _db.SaveChangesAsync();
        TempData["Mesaj"] = "Aşı kaydı silindi.";
        return RedirectToAction("Detay", "Hayvanlar", new { id = kayit.HayvanId });
    }

    private void TarihleriKontrolEt(AsiKaydi kayit)
    {
        if (kayit.YapilmaTarihi.Date > DateTime.Today)
            ModelState.AddModelError(nameof(AsiKaydi.YapilmaTarihi), "Yapıldığı tarih ileri bir tarih olamaz.");

        if (kayit.SonrakiDozTarihi is not null && kayit.SonrakiDozTarihi <= kayit.YapilmaTarihi)
            ModelState.AddModelError(nameof(AsiKaydi.SonrakiDozTarihi), "Sonraki doz, yapıldığı tarihten sonra olmalıdır.");
    }

    private async Task HayvanListesiHazirlaAsync(int? seciliHayvanId)
    {
        var hayvanlar = await _db.Hayvanlar
            .AsNoTracking()
            .OrderBy(h => h.Ad)
            .Select(h => new { h.Id, Metin = h.Ad + " (" + h.Tur + ") - " + h.Sahip!.AdSoyad })
            .ToListAsync();
        ViewBag.Hayvanlar = new SelectList(hayvanlar, "Id", "Metin", seciliHayvanId);
    }
}
