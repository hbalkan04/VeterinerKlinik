using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Web.Data;
using VeterinerKlinik.Web.Models;
using VeterinerKlinik.Web.Servisler;

namespace VeterinerKlinik.Web.Controllers;

// Üye kendi hayvanlarını yönetir; başkasının hayvanının id'sini yazarsa 403 alır.
// Admin tüm hayvanları yönetir, veteriner sadece görüntüler.
[Authorize]
public class HayvanlarController : Controller
{
    private readonly VeterinerKlinikDbContext _db;
    private readonly AktifKullanici _aktif;

    public HayvanlarController(VeterinerKlinikDbContext db, AktifKullanici aktif)
    {
        _db = db;
        _aktif = aktif;
    }

    public async Task<IActionResult> Index(string? ara)
    {
        var sorgu = _aktif.ErisilebilirHayvanlar()
            .AsNoTracking()
            .Include(h => h.Sahip)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(ara))
        {
            ara = ara.Trim();
            sorgu = sorgu.Where(h => h.Ad.Contains(ara) || h.Tur.Contains(ara) || h.Sahip!.AdSoyad.Contains(ara));
        }

        ViewData["Ara"] = ara;
        var hayvanlar = await sorgu.OrderBy(h => h.Ad).ToListAsync();
        return View(hayvanlar);
    }

    public async Task<IActionResult> Detay(int id)
    {
        var hayvan = await _db.Hayvanlar
            .AsNoTracking()
            .Include(h => h.Sahip)
            .Include(h => h.AsiKayitlari.OrderByDescending(a => a.YapilmaTarihi))
            .FirstOrDefaultAsync(h => h.Id == id);

        if (hayvan is null)
            return NotFound();
        if (!await _aktif.HayvanaErisebilirMiAsync(hayvan))
            return Forbid();

        ViewData["Yonetebilir"] = await _aktif.HayvaniYonetebilirMiAsync(hayvan);
        return View(hayvan);
    }

    [HttpGet]
    [Authorize(Roles = Roller.Admin + "," + Roller.Uye)]
    public async Task<IActionResult> Ekle()
    {
        await SahipListesiHazirlaAsync(null);
        return View(new Hayvan());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roller.Admin + "," + Roller.Uye)]
    public async Task<IActionResult> Ekle([Bind("Ad,Tur,Irk,DogumTarihi,Kilo,SahipId")] Hayvan hayvan)
    {
        await SahipAta(hayvan);
        DogumTarihiniKontrolEt(hayvan);

        if (!ModelState.IsValid)
        {
            await SahipListesiHazirlaAsync(hayvan.SahipId);
            return View(hayvan);
        }

        _db.Hayvanlar.Add(hayvan);
        await _db.SaveChangesAsync();
        TempData["Mesaj"] = $"{hayvan.Ad} kaydedildi.";
        return RedirectToAction(nameof(Detay), new { id = hayvan.Id });
    }

    [HttpGet]
    public async Task<IActionResult> Duzenle(int id)
    {
        var hayvan = await _db.Hayvanlar.AsNoTracking().FirstOrDefaultAsync(h => h.Id == id);
        if (hayvan is null)
            return NotFound();
        if (!await _aktif.HayvaniYonetebilirMiAsync(hayvan))
            return Forbid();

        await SahipListesiHazirlaAsync(hayvan.SahipId);
        return View(hayvan);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(int id, [Bind("Id,Ad,Tur,Irk,DogumTarihi,Kilo,SahipId")] Hayvan form)
    {
        if (id != form.Id)
            return BadRequest();

        var hayvan = await _db.Hayvanlar.FirstOrDefaultAsync(h => h.Id == id);
        if (hayvan is null)
            return NotFound();
        if (!await _aktif.HayvaniYonetebilirMiAsync(hayvan))
            return Forbid();

        // Üye hayvanın sahibini değiştiremez
        if (!_aktif.AdminMi)
            form.SahipId = hayvan.SahipId;
        else if (!await _db.Sahipler.AnyAsync(s => s.Id == form.SahipId))
            ModelState.AddModelError(nameof(Hayvan.SahipId), "Geçerli bir sahip seçin.");

        DogumTarihiniKontrolEt(form);

        if (!ModelState.IsValid)
        {
            await SahipListesiHazirlaAsync(form.SahipId);
            return View(form);
        }

        hayvan.Ad = form.Ad;
        hayvan.Tur = form.Tur;
        hayvan.Irk = form.Irk;
        hayvan.DogumTarihi = form.DogumTarihi;
        hayvan.Kilo = form.Kilo;
        hayvan.SahipId = form.SahipId;
        await _db.SaveChangesAsync();

        TempData["Mesaj"] = "Hayvan bilgileri güncellendi.";
        return RedirectToAction(nameof(Detay), new { id });
    }

    [HttpGet]
    public async Task<IActionResult> Sil(int id)
    {
        var hayvan = await _db.Hayvanlar
            .AsNoTracking()
            .Include(h => h.Sahip)
            .FirstOrDefaultAsync(h => h.Id == id);
        if (hayvan is null)
            return NotFound();
        if (!await _aktif.HayvaniYonetebilirMiAsync(hayvan))
            return Forbid();

        return View(hayvan);
    }

    [HttpPost, ActionName("Sil")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SilOnay(int id)
    {
        var hayvan = await _db.Hayvanlar.FindAsync(id);
        if (hayvan is null)
            return NotFound();
        if (!await _aktif.HayvaniYonetebilirMiAsync(hayvan))
            return Forbid();

        // Randevu ve aşı kayıtları cascade ile birlikte silinir
        _db.Hayvanlar.Remove(hayvan);
        await _db.SaveChangesAsync();
        TempData["Mesaj"] = $"{hayvan.Ad} silindi.";
        return RedirectToAction(nameof(Index));
    }

    // Üye eklerken sahip her zaman kendisi olur, formdan gelen değere güvenilmez
    private async Task SahipAta(Hayvan hayvan)
    {
        if (_aktif.AdminMi)
        {
            if (!await _db.Sahipler.AnyAsync(s => s.Id == hayvan.SahipId))
                ModelState.AddModelError(nameof(Hayvan.SahipId), "Geçerli bir sahip seçin.");
            return;
        }

        var sahipId = await _aktif.SahipIdAsync();
        if (sahipId is null)
        {
            ModelState.AddModelError(string.Empty, "Hesabınıza bağlı sahip kaydı bulunamadı.");
            return;
        }
        hayvan.SahipId = sahipId.Value;
    }

    private void DogumTarihiniKontrolEt(Hayvan hayvan)
    {
        if (hayvan.DogumTarihi > DateTime.Today)
            ModelState.AddModelError(nameof(Hayvan.DogumTarihi), "Doğum tarihi ileri bir tarih olamaz.");
    }

    private async Task SahipListesiHazirlaAsync(int? seciliSahipId)
    {
        if (!_aktif.AdminMi)
            return;

        var sahipler = await _db.Sahipler
            .AsNoTracking()
            .OrderBy(s => s.AdSoyad)
            .Select(s => new { s.Id, Metin = s.AdSoyad + " (" + s.Telefon + ")" })
            .ToListAsync();
        ViewBag.Sahipler = new SelectList(sahipler, "Id", "Metin", seciliSahipId);
    }
}
