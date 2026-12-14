using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Web.Data;
using VeterinerKlinik.Web.Dto;
using VeterinerKlinik.Web.Servisler;

namespace VeterinerKlinik.Web.Controllers.Api;

// Veteriner listesi, uygun hekimler ve boş saatler. Giriş gerektirmez:
// randevu almadan önce herkes hekimleri ve boş saatleri görebilir.
[ApiController]
[Route("api/veterinerler")]
[Produces("application/json")]
public class VeterinerlerApiController : ControllerBase
{
    private readonly VeterinerKlinikDbContext _db;
    private readonly RandevuServisi _randevuServisi;

    public VeterinerlerApiController(VeterinerKlinikDbContext db, RandevuServisi randevuServisi)
    {
        _db = db;
        _randevuServisi = randevuServisi;
    }

    // GET api/veterinerler?uzmanlik=cerrahi&ara=ayşe&gun=Monday
    [HttpGet]
    public async Task<ActionResult<List<VeterinerDto>>> Listele(string? uzmanlik, string? ara, DayOfWeek? gun)
    {
        var sorgu = _db.Veterinerler
            .AsNoTracking()
            .Include(v => v.Musaitlikler)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(uzmanlik))
        {
            var u = uzmanlik.Trim().ToLower();
            sorgu = sorgu.Where(v => v.Uzmanlik != null && v.Uzmanlik.ToLower().Contains(u));
        }
        if (!string.IsNullOrWhiteSpace(ara))
        {
            var a = ara.Trim().ToLower();
            sorgu = sorgu.Where(v => v.AdSoyad.ToLower().Contains(a));
        }
        // Sadece o gün çalışan hekimler
        if (gun is not null)
            sorgu = sorgu.Where(v => v.Musaitlikler.Any(m => m.Gun == gun));

        var veterinerler = await sorgu.OrderBy(v => v.AdSoyad).ToListAsync();
        return veterinerler.Select(v => v.ToDto()).ToList();
    }

    // GET api/veterinerler/5
    [HttpGet("{id:int}")]
    public async Task<ActionResult<VeterinerDto>> Getir(int id)
    {
        var veteriner = await _db.Veterinerler
            .AsNoTracking()
            .Include(v => v.Musaitlikler)
            .FirstOrDefaultAsync(v => v.Id == id);

        if (veteriner is null)
            return NotFound(new ProblemDetails { Title = "Veteriner bulunamadı.", Status = 404 });
        return veteriner.ToDto();
    }

    // GET api/veterinerler/uygun?hizmetId=1&tarih=2026-12-15T10:30
    // Verilen saatte bu hizmeti verebilecek (çalışan ve boş olan) hekimler
    [HttpGet("uygun")]
    public async Task<ActionResult<List<VeterinerDto>>> Uygunlar(int hizmetId, DateTime? tarih)
    {
        if (tarih is null)
            return BadRequest(new ProblemDetails { Title = "tarih parametresi zorunludur (ör. 2026-12-15T10:30).", Status = 400 });
        if (!await _db.Hizmetler.AnyAsync(h => h.Id == hizmetId))
            return NotFound(new ProblemDetails { Title = "Hizmet bulunamadı.", Status = 404 });

        var uygunlar = await _randevuServisi.UygunVeterinerlerAsync(hizmetId, tarih.Value);
        var idler = uygunlar.Select(v => v.Id).ToList();
        var veterinerler = await _db.Veterinerler
            .AsNoTracking()
            .Include(v => v.Musaitlikler)
            .Where(v => idler.Contains(v.Id))
            .OrderBy(v => v.AdSoyad)
            .ToListAsync();
        return veterinerler.Select(v => v.ToDto()).ToList();
    }

    // GET api/veterinerler/5/bos-saatler?hizmetId=1&gun=2026-12-15
    [HttpGet("{id:int}/bos-saatler")]
    public async Task<ActionResult<BosSaatlerDto>> BosSaatler(int id, int hizmetId, DateOnly? gun)
    {
        if (gun is null)
            return BadRequest(new ProblemDetails { Title = "gun parametresi zorunludur (ör. 2026-12-15).", Status = 400 });
        if (!await _db.Veterinerler.AnyAsync(v => v.Id == id))
            return NotFound(new ProblemDetails { Title = "Veteriner bulunamadı.", Status = 404 });
        if (!await _db.Hizmetler.AnyAsync(h => h.Id == hizmetId))
            return NotFound(new ProblemDetails { Title = "Hizmet bulunamadı.", Status = 404 });

        var saatler = await _randevuServisi.BosSaatlerAsync(id, hizmetId, gun.Value);
        return new BosSaatlerDto(id, hizmetId, gun.Value, saatler.Select(s => s.ToString("HH:mm")).ToList());
    }
}
