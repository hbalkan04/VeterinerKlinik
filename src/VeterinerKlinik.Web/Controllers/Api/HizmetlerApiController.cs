using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Web.Data;
using VeterinerKlinik.Web.Dto;
using VeterinerKlinik.Web.Models;
using VeterinerKlinik.Web.Servisler;

namespace VeterinerKlinik.Web.Controllers.Api;

[ApiController]
[Route("api/hizmetler")]
[Produces("application/json")]
public class HizmetlerApiController : ControllerBase
{
    private readonly VeterinerKlinikDbContext _db;
    private readonly RaporServisi _rapor;

    public HizmetlerApiController(VeterinerKlinikDbContext db, RaporServisi rapor)
    {
        _db = db;
        _rapor = rapor;
    }

    // GET api/hizmetler?enFazlaUcret=500&enFazlaSure=30&sirala=ucret
    [HttpGet]
    public async Task<ActionResult<List<HizmetDto>>> Listele(decimal? enFazlaUcret, int? enFazlaSure, string? sirala)
    {
        if (enFazlaUcret < 0 || enFazlaSure < 0)
            return BadRequest(new ProblemDetails { Title = "Filtre değerleri negatif olamaz.", Status = 400 });
        sirala = string.IsNullOrWhiteSpace(sirala) ? "ad" : sirala.Trim().ToLowerInvariant();
        if (sirala is not ("ad" or "ucret" or "sure"))
            return BadRequest(new ProblemDetails { Title = "sirala: ad, ucret veya sure olmalı.", Status = 400 });

        var hizmetler = await _db.Hizmetler.AsNoTracking().ToListAsync();

        // SQLite decimal karşılaştırma/sıralamayı SQL'de yapamadığı için filtre bellekte
        IEnumerable<Hizmet> sonuc = hizmetler;
        if (enFazlaUcret is not null)
            sonuc = sonuc.Where(h => h.Ucret <= enFazlaUcret);
        if (enFazlaSure is not null)
            sonuc = sonuc.Where(h => h.SureDakika <= enFazlaSure);

        sonuc = sirala switch
        {
            "ucret" => sonuc.OrderBy(h => h.Ucret),
            "sure" => sonuc.OrderBy(h => h.SureDakika),
            _ => sonuc.OrderBy(h => h.Ad)
        };

        return sonuc.Select(h => h.ToDto()).ToList();
    }

    // GET api/hizmetler/3
    [HttpGet("{id:int}")]
    public async Task<ActionResult<HizmetDto>> Getir(int id)
    {
        var hizmet = await _db.Hizmetler.AsNoTracking().FirstOrDefaultAsync(h => h.Id == id);
        if (hizmet is null)
            return NotFound(new ProblemDetails { Title = "Hizmet bulunamadı.", Status = 404 });
        return hizmet.ToDto();
    }

    // GET api/hizmetler/ciro?baslangic=2026-12-01&bitis=2026-12-31  (sadece Admin)
    [HttpGet("ciro")]
    [Authorize(Roles = Roller.Admin)]
    public async Task<ActionResult<List<HizmetCiroDto>>> Ciro(DateOnly? baslangic, DateOnly? bitis)
    {
        if (baslangic is not null && bitis is not null && bitis < baslangic)
            return BadRequest(new ProblemDetails { Title = "bitis, baslangic'tan önce olamaz.", Status = 400 });

        // bitis günü de dahil
        return await _rapor.HizmetCirolariAsync(
            baslangic?.ToDateTime(TimeOnly.MinValue),
            bitis?.AddDays(1).ToDateTime(TimeOnly.MinValue));
    }
}
