using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Web.Data;
using VeterinerKlinik.Web.Models;
using VeterinerKlinik.Web.Servisler;
using VeterinerKlinik.Web.ViewModels;

namespace VeterinerKlinik.Web.Controllers;

// Üye kendi hayvanına randevu alır ve görür; veteriner kendi randevularını onaylar/reddeder
// ve muayene notu yazar; Admin hepsini yönetir. İş kuralları RandevuServisi'nde.
[Authorize]
public class RandevularController : Controller
{
    private readonly VeterinerKlinikDbContext _db;
    private readonly AktifKullanici _aktif;
    private readonly RandevuServisi _randevuServisi;

    public RandevularController(VeterinerKlinikDbContext db, AktifKullanici aktif, RandevuServisi randevuServisi)
    {
        _db = db;
        _aktif = aktif;
        _randevuServisi = randevuServisi;
    }

    public async Task<IActionResult> Index(RandevuDurumu? durum, bool benim = false)
    {
        var sorgu = _aktif.ErisilebilirRandevular()
            .AsNoTracking()
            .Include(r => r.Hayvan).ThenInclude(h => h!.Sahip)
            .Include(r => r.Veteriner)
            .Include(r => r.Hizmet)
            .AsQueryable();

        if (durum is not null)
            sorgu = sorgu.Where(r => r.Durum == durum);

        // Veteriner "sadece benim randevularım" filtresi
        if (benim && await _aktif.VeterinerIdAsync() is int veterinerId)
            sorgu = sorgu.Where(r => r.VeterinerId == veterinerId);

        ViewData["Durum"] = durum;
        ViewData["Benim"] = benim;
        var randevular = await sorgu.OrderByDescending(r => r.Tarih).ToListAsync();
        return View(randevular);
    }

    public async Task<IActionResult> Detay(int id)
    {
        var randevu = await RandevuGetirAsync(id);
        if (randevu is null)
            return NotFound();
        if (!await _aktif.HayvanaErisebilirMiAsync(randevu.Hayvan!))
            return Forbid();

        ViewData["Yurutebilir"] = await _aktif.RandevuyuYurutebilirMiAsync(randevu);
        ViewData["IptalEdebilir"] = _aktif.AdminMi || (!_aktif.PersonelMi && RandevuServisi.AktifDurumlar.Contains(randevu.Durum));
        return View(randevu);
    }

    [HttpGet]
    [Authorize(Roles = Roller.Admin + "," + Roller.Uye)]
    public async Task<IActionResult> Ekle(int? hayvanId)
    {
        var model = new RandevuEkleViewModel { HayvanId = hayvanId, Gun = DateTime.Today.AddDays(1) };
        await ListeleriHazirlaAsync(model);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roller.Admin + "," + Roller.Uye)]
    public async Task<IActionResult> Ekle(RandevuEkleViewModel model)
    {
        DateTime? tarih = null;
        if (model.Gun is not null && TimeSpan.TryParseExact(model.Saat, @"hh\:mm", CultureInfo.InvariantCulture, out var saat))
            tarih = model.Gun.Value.Date + saat;

        if (ModelState.IsValid && model.HayvanId is int hayvanId)
        {
            // Üye başka birinin hayvanına randevu alamaz
            var hayvan = await _db.Hayvanlar.AsNoTracking().FirstOrDefaultAsync(h => h.Id == hayvanId);
            if (hayvan is null || !await _aktif.HayvanaErisebilirMiAsync(hayvan))
                ModelState.AddModelError(nameof(model.HayvanId), "Geçerli bir hayvan seçin.");
        }

        if (ModelState.IsValid && tarih is not null)
        {
            var sonuc = await _randevuServisi.OlusturAsync(new RandevuTalebi(
                model.HayvanId!.Value, model.VeterinerId!.Value, model.HizmetId!.Value, tarih.Value, model.Aciklama));

            if (sonuc.Basarili)
            {
                TempData["Mesaj"] = "Randevu talebiniz alındı, onay bekliyor.";
                return RedirectToAction(nameof(Detay), new { id = sonuc.Randevu!.Id });
            }
            ModelState.AddModelError(string.Empty, sonuc.Hata!);
        }

        await ListeleriHazirlaAsync(model);
        return View(model);
    }

    // Randevu formundaki saat listesi için: seçilen gün, veteriner ve hizmete göre boş saatler
    [HttpGet]
    public async Task<IActionResult> BosSaatler(int veterinerId, int hizmetId, DateOnly gun)
    {
        var saatler = await _randevuServisi.BosSaatlerAsync(veterinerId, hizmetId, gun);
        return Json(saatler.Select(s => s.ToString("HH:mm")));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roller.Personel)]
    public async Task<IActionResult> Onayla(int id) =>
        await YurutAsync(id, () => _randevuServisi.OnaylaAsync(id), "Randevu onaylandı.");

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roller.Personel)]
    public async Task<IActionResult> Reddet(int id) =>
        await YurutAsync(id, () => _randevuServisi.ReddetAsync(id), "Randevu reddedildi.");

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roller.Personel)]
    public async Task<IActionResult> MuayeneNotu(MuayeneNotuViewModel model)
    {
        if (!ModelState.IsValid)
        {
            TempData["Hata"] = ModelState.Values.SelectMany(v => v.Errors).First().ErrorMessage;
            return RedirectToAction(nameof(Detay), new { id = model.RandevuId });
        }
        return await YurutAsync(model.RandevuId,
            () => _randevuServisi.MuayeneNotuYazAsync(model.RandevuId, model.Not),
            "Muayene notu kaydedildi, randevu tamamlandı.");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> IptalEt(int id)
    {
        var randevu = await RandevuGetirAsync(id);
        if (randevu is null)
            return NotFound();
        // Üye kendi randevusunu, Admin herkesinkini iptal edebilir; veteriner reddeder
        if (_aktif.VeterinerMi && !_aktif.AdminMi)
            return Forbid();
        if (!await _aktif.HayvanaErisebilirMiAsync(randevu.Hayvan!))
            return Forbid();

        var sonuc = await _randevuServisi.IptalEtAsync(id);
        Bildir(sonuc, "Randevu iptal edildi.");
        return RedirectToAction(nameof(Detay), new { id });
    }

    private async Task<IActionResult> YurutAsync(int id, Func<Task<IslemSonucu>> islem, string basariMesaji)
    {
        var randevu = await _db.Randevular.AsNoTracking().FirstOrDefaultAsync(r => r.Id == id);
        if (randevu is null)
            return NotFound();
        if (!await _aktif.RandevuyuYurutebilirMiAsync(randevu))
            return Forbid();

        Bildir(await islem(), basariMesaji);
        return RedirectToAction(nameof(Detay), new { id });
    }

    private void Bildir(IslemSonucu sonuc, string basariMesaji)
    {
        if (sonuc.Basarili)
            TempData["Mesaj"] = basariMesaji;
        else
            TempData["Hata"] = sonuc.Hata;
    }

    private Task<Randevu?> RandevuGetirAsync(int id) =>
        _db.Randevular
            .AsNoTracking()
            .Include(r => r.Hayvan).ThenInclude(h => h!.Sahip)
            .Include(r => r.Veteriner)
            .Include(r => r.Hizmet)
            .FirstOrDefaultAsync(r => r.Id == id);

    private async Task ListeleriHazirlaAsync(RandevuEkleViewModel model)
    {
        var hayvanlar = await _aktif.ErisilebilirHayvanlar()
            .AsNoTracking()
            .Include(h => h.Sahip)
            .OrderBy(h => h.Ad)
            .Select(h => new { h.Id, Metin = _aktif.AdminMi ? h.Ad + " (" + h.Sahip!.AdSoyad + ")" : h.Ad + " - " + h.Tur })
            .ToListAsync();
        var hizmetler = await _db.Hizmetler
            .AsNoTracking()
            .OrderBy(h => h.Ad)
            .Select(h => new { h.Id, Metin = h.Ad + " (" + h.SureDakika + " dk)" })
            .ToListAsync();
        var veterinerler = await _db.Veterinerler
            .AsNoTracking()
            .OrderBy(v => v.AdSoyad)
            .Select(v => new { v.Id, Metin = v.Uzmanlik == null ? v.AdSoyad : v.AdSoyad + " - " + v.Uzmanlik })
            .ToListAsync();

        ViewBag.Hayvanlar = new SelectList(hayvanlar, "Id", "Metin", model.HayvanId);
        ViewBag.Hizmetler = new SelectList(hizmetler, "Id", "Metin", model.HizmetId);
        ViewBag.Veterinerler = new SelectList(veterinerler, "Id", "Metin", model.VeterinerId);
    }
}
