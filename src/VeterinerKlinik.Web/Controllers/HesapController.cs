using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinik.Web.Data;
using VeterinerKlinik.Web.Models;
using VeterinerKlinik.Web.ViewModels;

namespace VeterinerKlinik.Web.Controllers;

public class HesapController : Controller
{
    private readonly UserManager<Kullanici> _kullaniciYonetici;
    private readonly SignInManager<Kullanici> _girisYonetici;
    private readonly VeterinerKlinikDbContext _db;

    public HesapController(
        UserManager<Kullanici> kullaniciYonetici,
        SignInManager<Kullanici> girisYonetici,
        VeterinerKlinikDbContext db)
    {
        _kullaniciYonetici = kullaniciYonetici;
        _girisYonetici = girisYonetici;
        _db = db;
    }

    [HttpGet]
    public IActionResult Kayit() => View();

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Kayit(KayitViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var kullanici = new Kullanici
        {
            UserName = model.Email,
            Email = model.Email,
            AdSoyad = model.AdSoyad,
            PhoneNumber = model.Telefon
        };

        var sonuc = await _kullaniciYonetici.CreateAsync(kullanici, model.Sifre);
        if (!sonuc.Succeeded)
        {
            foreach (var hata in sonuc.Errors)
                ModelState.AddModelError(string.Empty, hata.Description);
            return View(model);
        }

        await _kullaniciYonetici.AddToRoleAsync(kullanici, Roller.Uye);

        // Kayıt olan her üye aynı zamanda hayvan sahibidir
        _db.Sahipler.Add(new Sahip
        {
            AdSoyad = model.AdSoyad,
            Telefon = model.Telefon,
            Email = model.Email,
            KullaniciId = kullanici.Id
        });
        await _db.SaveChangesAsync();

        await _girisYonetici.SignInAsync(kullanici, isPersistent: false);
        TempData["Mesaj"] = "Kaydınız oluşturuldu, hoş geldiniz!";
        return RedirectToAction("Index", "Home");
    }

    [HttpGet]
    public IActionResult Giris(string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Giris(GirisViewModel model, string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        if (!ModelState.IsValid)
            return View(model);

        var sonuc = await _girisYonetici.PasswordSignInAsync(
            model.Email, model.Sifre, model.BeniHatirla, lockoutOnFailure: false);

        if (!sonuc.Succeeded)
        {
            ModelState.AddModelError(string.Empty, "E-posta veya şifre hatalı.");
            return View(model);
        }

        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            return Redirect(returnUrl);

        return RedirectToAction("Index", "Home");
    }

    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cikis()
    {
        await _girisYonetici.SignOutAsync();
        return RedirectToAction("Index", "Home");
    }

    [HttpGet]
    public IActionResult ErisimEngellendi() => View();
}
