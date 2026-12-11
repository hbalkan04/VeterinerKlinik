using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Web.Models;

namespace VeterinerKlinik.Web.Data;

// Uygulama ilk açıldığında veritabanını günceller ve başlangıç verilerini ekler.
public static class VeriTohumu
{
    public const string AdminEmail = "b231200011@sakarya.edu.tr";
    private const string AdminSifre = "sau";

    public static async Task YukleAsync(IServiceProvider servisler)
    {
        using var scope = servisler.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<VeterinerKlinikDbContext>();
        var rolYonetici = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var kullaniciYonetici = scope.ServiceProvider.GetRequiredService<UserManager<Kullanici>>();

        await db.Database.MigrateAsync();

        foreach (var rol in Roller.Hepsi)
        {
            if (!await rolYonetici.RoleExistsAsync(rol))
                await rolYonetici.CreateAsync(new IdentityRole(rol));
        }

        await KullaniciEkleAsync(kullaniciYonetici, AdminEmail, AdminSifre, "Sistem Yöneticisi", Roller.Admin);

        if (!await db.Hizmetler.AnyAsync())
        {
            db.Hizmetler.AddRange(
                new Hizmet { Ad = "Genel Muayene", SureDakika = 30, Ucret = 500 },
                new Hizmet { Ad = "Aşı Uygulaması", SureDakika = 15, Ucret = 350 },
                new Hizmet { Ad = "Diş Taşı Temizliği", SureDakika = 60, Ucret = 1500 },
                new Hizmet { Ad = "Kısırlaştırma Operasyonu", SureDakika = 120, Ucret = 4000 });
        }

        if (!await db.Veterinerler.AnyAsync())
        {
            var vet1 = await KullaniciEkleAsync(kullaniciYonetici, "ayse.yilmaz@veterinerklinik.local", "vet123", "Dr. Ayşe Yılmaz", Roller.Veteriner);
            var vet2 = await KullaniciEkleAsync(kullaniciYonetici, "mehmet.kaya@veterinerklinik.local", "vet123", "Dr. Mehmet Kaya", Roller.Veteriner);

            db.Veterinerler.AddRange(
                new Veteriner { AdSoyad = vet1.AdSoyad, Uzmanlik = "Küçük Hayvanlar", KullaniciId = vet1.Id },
                new Veteriner { AdSoyad = vet2.AdSoyad, Uzmanlik = "Cerrahi", KullaniciId = vet2.Id });
        }

        await db.SaveChangesAsync();
    }

    private static async Task<Kullanici> KullaniciEkleAsync(
        UserManager<Kullanici> yonetici, string email, string sifre, string adSoyad, string rol)
    {
        var kullanici = await yonetici.FindByEmailAsync(email);
        if (kullanici is null)
        {
            kullanici = new Kullanici
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                AdSoyad = adSoyad
            };

            var sonuc = await yonetici.CreateAsync(kullanici, sifre);
            if (!sonuc.Succeeded)
                throw new InvalidOperationException(
                    $"{email} oluşturulamadı: {string.Join(", ", sonuc.Errors.Select(e => e.Description))}");
        }

        if (!await yonetici.IsInRoleAsync(kullanici, rol))
            await yonetici.AddToRoleAsync(kullanici, rol);

        return kullanici;
    }
}
