using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Web.Data;
using VeterinerKlinik.Web.Dto;
using VeterinerKlinik.Web.Servisler;

namespace VeterinerKlinik.Web.Controllers.Api;

// Üye sadece kendi hayvanlarını görür (başkasının hayvanı 403, olmayan 404).
// Admin ve veteriner tüm hayvanları görür.
[ApiController]
[Route("api/hayvanlar")]
[Produces("application/json")]
[Authorize]
public class HayvanlarApiController : ControllerBase
{
    private readonly VeterinerKlinikDbContext _db;
    private readonly AktifKullanici _aktif;

    public HayvanlarApiController(VeterinerKlinikDbContext db, AktifKullanici aktif)
    {
        _db = db;
        _aktif = aktif;
    }

    // GET api/hayvanlar?tur=kedi
    [HttpGet]
    public async Task<ActionResult<List<HayvanDto>>> Listele(string? tur)
    {
        var sorgu = _aktif.ErisilebilirHayvanlar().AsNoTracking();
        if (!string.IsNullOrWhiteSpace(tur))
        {
            var t = tur.Trim().ToLower();
            sorgu = sorgu.Where(h => h.Tur.ToLower().Contains(t));
        }
        return await sorgu.OrderBy(h => h.Ad).DtoyaCevir().ToListAsync();
    }

    // GET api/hayvanlar/5
    [HttpGet("{id:int}")]
    public async Task<ActionResult<HayvanDto>> Getir(int id)
    {
        var hayvan = await _db.Hayvanlar.AsNoTracking().FirstOrDefaultAsync(h => h.Id == id);
        if (hayvan is null)
            return NotFound(new ProblemDetails { Title = "Hayvan bulunamadı.", Status = 404 });
        if (!await _aktif.HayvanaErisebilirMiAsync(hayvan))
            return Forbid();

        return await _db.Hayvanlar.Where(h => h.Id == id).DtoyaCevir().FirstAsync();
    }

    // GET api/hayvanlar/5/asilar  — aşı geçmişi (yeniden eskiye) ve sıradaki doz
    [HttpGet("{id:int}/asilar")]
    public async Task<ActionResult<AsiGecmisiDto>> AsiGecmisi(int id)
    {
        var hayvan = await _db.Hayvanlar
            .AsNoTracking()
            .Include(h => h.AsiKayitlari)
            .FirstOrDefaultAsync(h => h.Id == id);
        if (hayvan is null)
            return NotFound(new ProblemDetails { Title = "Hayvan bulunamadı.", Status = 404 });
        if (!await _aktif.HayvanaErisebilirMiAsync(hayvan))
            return Forbid();

        var bugun = DateTime.Today;
        var asilar = hayvan.AsiKayitlari
            .OrderByDescending(a => a.YapilmaTarihi)
            .Select(a => a.ToDto())
            .ToList();
        var siradaki = asilar
            .Where(a => a.SonrakiDozTarihi >= bugun)
            .OrderBy(a => a.SonrakiDozTarihi)
            .FirstOrDefault();

        return new AsiGecmisiDto(hayvan.Id, hayvan.Ad, asilar, siradaki);
    }
}
