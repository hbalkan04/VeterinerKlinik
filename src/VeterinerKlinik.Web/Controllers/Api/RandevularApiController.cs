using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Web.Data;
using VeterinerKlinik.Web.Dto;
using VeterinerKlinik.Web.Models;
using VeterinerKlinik.Web.Servisler;

namespace VeterinerKlinik.Web.Controllers.Api;

// Randevu kuralları (çakışma, müsaitlik, durum geçişleri) RandevuServisi'nde;
// burada sadece yetki kontrolü ve HTTP durum kodları var.
[ApiController]
[Route("api/randevular")]
[Produces("application/json")]
[Authorize]
public class RandevularApiController : ControllerBase
{
    private readonly VeterinerKlinikDbContext _db;
    private readonly AktifKullanici _aktif;
    private readonly RandevuServisi _randevuServisi;

    public RandevularApiController(VeterinerKlinikDbContext db, AktifKullanici aktif, RandevuServisi randevuServisi)
    {
        _db = db;
        _aktif = aktif;
        _randevuServisi = randevuServisi;
    }

    // GET api/randevular?durum=Bekliyor&baslangic=2026-12-14&bitis=2026-12-20&veterinerId=1
    // Üye kendi hayvanlarının randevularını, personel hepsini görür.
    [HttpGet]
    public async Task<ActionResult<List<RandevuDto>>> Listele(RandevuDurumu? durum, DateOnly? baslangic, DateOnly? bitis, int? veterinerId)
    {
        if (baslangic is not null && bitis is not null && bitis < baslangic)
            return BadRequest(new ProblemDetails { Title = "bitis, baslangic'tan önce olamaz.", Status = 400 });

        var sorgu = _aktif.ErisilebilirRandevular().AsNoTracking();
        if (durum is not null)
            sorgu = sorgu.Where(r => r.Durum == durum);
        if (baslangic is not null)
        {
            var b = baslangic.Value.ToDateTime(TimeOnly.MinValue);
            sorgu = sorgu.Where(r => r.Tarih >= b);
        }
        if (bitis is not null)
        {
            var s = bitis.Value.AddDays(1).ToDateTime(TimeOnly.MinValue);
            sorgu = sorgu.Where(r => r.Tarih < s);
        }
        if (veterinerId is not null)
            sorgu = sorgu.Where(r => r.VeterinerId == veterinerId);

        return await sorgu.OrderBy(r => r.Tarih).DtoyaCevir().ToListAsync();
    }

    // GET api/randevular/5
    [HttpGet("{id:int}")]
    public async Task<ActionResult<RandevuDto>> Getir(int id)
    {
        if (!await _db.Randevular.AnyAsync(r => r.Id == id))
            return NotFound(new ProblemDetails { Title = "Randevu bulunamadı.", Status = 404 });

        var randevu = await _aktif.ErisilebilirRandevular().Where(r => r.Id == id).DtoyaCevir().FirstOrDefaultAsync();
        if (randevu is null)
            return Forbid();
        return randevu;
    }

    // POST api/randevular  { "hayvanId": 1, "veterinerId": 1, "hizmetId": 1, "tarih": "2026-12-15T10:30" }
    // Başarılıysa 201 + Location başlığı; kural ihlalinde 400.
    [HttpPost]
    [Authorize(Roles = Roller.Admin + "," + Roller.Uye)]
    public async Task<ActionResult<RandevuDto>> Olustur(RandevuOlusturDto istek)
    {
        var hayvan = await _db.Hayvanlar.AsNoTracking().FirstOrDefaultAsync(h => h.Id == istek.HayvanId);
        if (hayvan is null)
            return NotFound(new ProblemDetails { Title = "Hayvan bulunamadı.", Status = 404 });
        // Üye başka birinin hayvanına randevu alamaz
        if (!await _aktif.HayvanaErisebilirMiAsync(hayvan))
            return Forbid();

        var sonuc = await _randevuServisi.OlusturAsync(new RandevuTalebi(
            hayvan.Id, istek.VeterinerId!.Value, istek.HizmetId!.Value, istek.Tarih!.Value, istek.Aciklama));
        if (!sonuc.Basarili)
            return BadRequest(new ProblemDetails { Title = sonuc.Hata, Status = 400 });

        var dto = await _db.Randevular.Where(r => r.Id == sonuc.Randevu!.Id).DtoyaCevir().FirstAsync();
        return CreatedAtAction(nameof(Getir), new { id = dto.Id }, dto);
    }

    // POST api/randevular/5/onayla   (Admin veya randevunun veterineri)
    [HttpPost("{id:int}/onayla")]
    [Authorize(Roles = Roller.Personel)]
    public Task<ActionResult<RandevuDto>> Onayla(int id) => DurumIslemiAsync(id, _randevuServisi.OnaylaAsync);

    // POST api/randevular/5/reddet   (Admin veya randevunun veterineri)
    [HttpPost("{id:int}/reddet")]
    [Authorize(Roles = Roller.Personel)]
    public Task<ActionResult<RandevuDto>> Reddet(int id) => DurumIslemiAsync(id, _randevuServisi.ReddetAsync);

    private async Task<ActionResult<RandevuDto>> DurumIslemiAsync(int id, Func<int, Task<IslemSonucu>> islem)
    {
        var randevu = await _db.Randevular.AsNoTracking().FirstOrDefaultAsync(r => r.Id == id);
        if (randevu is null)
            return NotFound(new ProblemDetails { Title = "Randevu bulunamadı.", Status = 404 });
        if (!await _aktif.RandevuyuYurutebilirMiAsync(randevu))
            return Forbid();

        var sonuc = await islem(id);
        if (!sonuc.Basarili)
            return BadRequest(new ProblemDetails { Title = sonuc.Hata, Status = 400 });

        return await _db.Randevular.Where(r => r.Id == id).DtoyaCevir().FirstAsync();
    }
}
