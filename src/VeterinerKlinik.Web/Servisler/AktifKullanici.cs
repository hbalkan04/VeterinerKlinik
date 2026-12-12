using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Web.Data;
using VeterinerKlinik.Web.Models;

namespace VeterinerKlinik.Web.Servisler;

// Giriş yapan kullanıcının kim olduğunu ve hangi kayıtlara erişebileceğini söyler.
// Üye sadece kendi hayvanlarını görür; Admin ve Veteriner hepsini görür.
public class AktifKullanici
{
    private readonly ClaimsPrincipal _kullanici;
    private readonly VeterinerKlinikDbContext _db;
    private int? _sahipId;
    private bool _sahipYuklendi;

    public AktifKullanici(IHttpContextAccessor httpContext, VeterinerKlinikDbContext db)
    {
        _kullanici = httpContext.HttpContext?.User ?? new ClaimsPrincipal();
        _db = db;
    }

    public string? Id => _kullanici.FindFirstValue(ClaimTypes.NameIdentifier);

    public bool AdminMi => _kullanici.IsInRole(Roller.Admin);

    public bool VeterinerMi => _kullanici.IsInRole(Roller.Veteriner);

    // Admin ve veteriner tüm hayvanların kayıtlarını görebilir
    public bool PersonelMi => AdminMi || VeterinerMi;

    public async Task<int?> SahipIdAsync()
    {
        if (!_sahipYuklendi)
        {
            _sahipId = Id is null
                ? null
                : await _db.Sahipler
                    .Where(s => s.KullaniciId == Id)
                    .Select(s => (int?)s.Id)
                    .FirstOrDefaultAsync();
            _sahipYuklendi = true;
        }
        return _sahipId;
    }

    // Kullanıcının görebileceği hayvanlar (listeleme sorgularında kullanılır)
    public IQueryable<Hayvan> ErisilebilirHayvanlar()
    {
        var sorgu = _db.Hayvanlar.AsQueryable();
        if (PersonelMi)
            return sorgu;

        var id = Id;
        return sorgu.Where(h => h.Sahip!.KullaniciId == id);
    }

    public async Task<bool> HayvanaErisebilirMiAsync(Hayvan hayvan)
    {
        if (PersonelMi)
            return true;
        var sahipId = await SahipIdAsync();
        return sahipId is not null && hayvan.SahipId == sahipId;
    }

    // Hayvan ekleme/düzenleme/silme: Admin her hayvanı, üye sadece kendi hayvanını
    public async Task<bool> HayvaniYonetebilirMiAsync(Hayvan hayvan)
    {
        if (AdminMi)
            return true;
        if (VeterinerMi)
            return false;
        return await HayvanaErisebilirMiAsync(hayvan);
    }
}
