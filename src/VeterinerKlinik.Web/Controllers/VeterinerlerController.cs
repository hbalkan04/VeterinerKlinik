using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Web.Data;
using VeterinerKlinik.Web.Models;
using VeterinerKlinik.Web.ViewModels;

namespace VeterinerKlinik.Web.Controllers;

// Veteriner listesini herkes görebilir, yönetim işlemleri Admin'e açık.
[Authorize(Roles = Roller.Admin)]
public class VeterinerlerController : Controller
{
    private readonly VeterinerKlinikDbContext _db;
    private readonly UserManager<Kullanici> _kullaniciYonetici;

    public VeterinerlerController(VeterinerKlinikDbContext db, UserManager<Kullanici> kullaniciYonetici)
    {
        _db = db;
        _kullaniciYonetici = kullaniciYonetici;
    }

    [AllowAnonymous]
    public async Task<IActionResult> Index()
    {
        var veterinerler = await _db.Veterinerler
            .AsNoTracking()
            .Include(v => v.Kullanici)
            .OrderBy(v => v.AdSoyad)
            .ToListAsync();
        return View(veterinerler);
    }

    [HttpGet]
    public IActionResult Ekle() => View(new VeterinerEkleViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Ekle(VeterinerEkleViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var kullanici = new Kullanici
        {
            UserName = model.Email,
            Email = model.Email,
            EmailConfirmed = true,
            AdSoyad = model.AdSoyad
        };

        var sonuc = await _kullaniciYonetici.CreateAsync(kullanici, model.Sifre);
        if (!sonuc.Succeeded)
        {
            foreach (var hata in sonuc.Errors)
                ModelState.AddModelError(string.Empty, hata.Description);
            return View(model);
        }

        await _kullaniciYonetici.AddToRoleAsync(kullanici, Roller.Veteriner);

        var veteriner = new Veteriner
        {
            AdSoyad = model.AdSoyad,
            Uzmanlik = model.Uzmanlik,
            KullaniciId = kullanici.Id
        };
        _db.Veterinerler.Add(veteriner);
        await _db.SaveChangesAsync();

        // Yeni veteriner varsayılan çalışma programıyla başlar
        _db.VeterinerMusaitlikleri.AddRange(VeriTohumu.VarsayilanProgram(veteriner.Id));
        await _db.SaveChangesAsync();

        TempData["Mesaj"] = $"{model.AdSoyad} eklendi. Giriş: {model.Email}";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Duzenle(int id)
    {
        var veteriner = await _db.Veterinerler
            .Include(v => v.Kullanici)
            .FirstOrDefaultAsync(v => v.Id == id);
        if (veteriner is null)
            return NotFound();
        return View(veteriner);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(int id, [Bind("Id,AdSoyad,Uzmanlik")] Veteriner form)
    {
        if (id != form.Id)
            return BadRequest();

        var veteriner = await _db.Veterinerler
            .Include(v => v.Kullanici)
            .FirstOrDefaultAsync(v => v.Id == id);
        if (veteriner is null)
            return NotFound();

        if (!ModelState.IsValid)
        {
            form.Kullanici = veteriner.Kullanici;
            return View(form);
        }

        veteriner.AdSoyad = form.AdSoyad;
        veteriner.Uzmanlik = form.Uzmanlik;
        // Menüde görünen isim de güncel kalsın
        if (veteriner.Kullanici is not null)
            veteriner.Kullanici.AdSoyad = form.AdSoyad;

        await _db.SaveChangesAsync();
        TempData["Mesaj"] = "Veteriner bilgileri güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Sil(int id)
    {
        var veteriner = await _db.Veterinerler
            .AsNoTracking()
            .Include(v => v.Kullanici)
            .FirstOrDefaultAsync(v => v.Id == id);
        if (veteriner is null)
            return NotFound();

        ViewBag.RandevuSayisi = await _db.Randevular.CountAsync(r => r.VeterinerId == id);
        return View(veteriner);
    }

    [HttpPost, ActionName("Sil")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SilOnay(int id)
    {
        var veteriner = await _db.Veterinerler.FindAsync(id);
        if (veteriner is null)
            return NotFound();

        if (await _db.Randevular.AnyAsync(r => r.VeterinerId == id))
        {
            TempData["Hata"] = "Randevusu olan veteriner silinemez.";
            return RedirectToAction(nameof(Index));
        }

        _db.Veterinerler.Remove(veteriner);
        await _db.SaveChangesAsync();

        // Veterinerin giriş hesabı da kaldırılır
        if (veteriner.KullaniciId is not null)
        {
            var kullanici = await _kullaniciYonetici.FindByIdAsync(veteriner.KullaniciId);
            if (kullanici is not null)
                await _kullaniciYonetici.DeleteAsync(kullanici);
        }

        TempData["Mesaj"] = $"{veteriner.AdSoyad} silindi.";
        return RedirectToAction(nameof(Index));
    }
}
