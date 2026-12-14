using System.ComponentModel;
using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using ModelContextProtocol;
using ModelContextProtocol.Server;
using VeterinerKlinik.Web.Data;
using VeterinerKlinik.Web.Dto;
using VeterinerKlinik.Web.Models;
using VeterinerKlinik.Web.Servisler;

namespace VeterinerKlinik.Web.Mcp;

// MCP araçları (/mcp). Yapay zekâ istemcisi (Claude, MCP Inspector) bu araçlarla
// klinikteki verileri okur ve randevu talebi oluşturur. Uç JWT ile korunur; araçlar
// giriş yapan kullanıcı adına çalışır: üye sadece kendi hayvan ve randevularını görür.
// İş kuralları MVC ve REST API ile aynı servislerde (RandevuServisi, AktifKullanici).
[McpServerToolType]
public class KlinikAraclari
{
    // Araç sonuçları JSON metni olarak döner: Türkçe karakterler \u015F gibi kaçışlanmasın,
    // durumlar sayı değil ad olarak yazılsın
    public static readonly JsonSerializerOptions JsonAyarlari = new(JsonSerializerDefaults.Web)
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        Converters = { new JsonStringEnumConverter() },
        TypeInfoResolver = new System.Text.Json.Serialization.Metadata.DefaultJsonTypeInfoResolver()
    };

    private readonly VeterinerKlinikDbContext _db;
    private readonly AktifKullanici _aktif;
    private readonly RandevuServisi _randevuServisi;

    public KlinikAraclari(VeterinerKlinikDbContext db, AktifKullanici aktif, RandevuServisi randevuServisi)
    {
        _db = db;
        _aktif = aktif;
        _randevuServisi = randevuServisi;
    }

    [McpServerTool(Name = "veterinerleri_listele", ReadOnly = true)]
    [Description("Klinikteki veterinerleri uzmanlıkları ve haftalık çalışma saatleriyle listeler.")]
    public async Task<List<VeterinerDto>> VeterinerleriListele(
        [Description("Uzmanlığa göre filtre, ör. 'cerrahi'. Boş bırakılırsa hepsi.")] string? uzmanlik = null)
    {
        var sorgu = _db.Veterinerler.AsNoTracking().Include(v => v.Musaitlikler).AsQueryable();
        if (!string.IsNullOrWhiteSpace(uzmanlik))
        {
            var u = uzmanlik.Trim().ToLower();
            sorgu = sorgu.Where(v => v.Uzmanlik != null && v.Uzmanlik.ToLower().Contains(u));
        }
        var veterinerler = await sorgu.OrderBy(v => v.AdSoyad).ToListAsync();
        return veterinerler.Select(v => v.ToDto()).ToList();
    }

    [McpServerTool(Name = "hizmetleri_listele", ReadOnly = true)]
    [Description("Klinik hizmetlerini süre (dakika) ve ücretleriyle listeler. Randevu için hizmetId buradan alınır.")]
    public async Task<List<HizmetDto>> HizmetleriListele()
    {
        var hizmetler = await _db.Hizmetler.AsNoTracking().OrderBy(h => h.Ad).ToListAsync();
        return hizmetler.Select(h => h.ToDto()).ToList();
    }

    [McpServerTool(Name = "bos_saatleri_getir", ReadOnly = true)]
    [Description("Bir veterinerin seçilen gün ve hizmet için randevu alınabilecek boş başlangıç saatlerini döndürür.")]
    public async Task<BosSaatlerDto> BosSaatleriGetir(
        [Description("Veteriner id")] int veterinerId,
        [Description("Hizmet id (süre hizmete göre değişir)")] int hizmetId,
        [Description("Gün, yyyy-MM-dd biçiminde, ör. 2026-12-15")] string gun)
    {
        var tarih = GunuCoz(gun);
        if (!await _db.Veterinerler.AnyAsync(v => v.Id == veterinerId))
            throw new McpException("Veteriner bulunamadı.");
        if (!await _db.Hizmetler.AnyAsync(h => h.Id == hizmetId))
            throw new McpException("Hizmet bulunamadı.");

        var saatler = await _randevuServisi.BosSaatlerAsync(veterinerId, hizmetId, tarih);
        return new BosSaatlerDto(veterinerId, hizmetId, tarih, saatler.Select(s => s.ToString("HH:mm")).ToList());
    }

    [McpServerTool(Name = "hayvanlarimi_listele", ReadOnly = true)]
    [Description("Giriş yapan kullanıcının evcil hayvanlarını listeler (personel için tüm hayvanlar).")]
    public async Task<List<HayvanDto>> HayvanlarimiListele()
    {
        return await _aktif.ErisilebilirHayvanlar()
            .AsNoTracking()
            .OrderBy(h => h.Ad)
            .DtoyaCevir()
            .ToListAsync();
    }

    [McpServerTool(Name = "asi_gecmisi", ReadOnly = true)]
    [Description("Bir hayvanın aşı geçmişini (yeniden eskiye) ve sıradaki aşı dozunu döndürür.")]
    public async Task<AsiGecmisiDto> AsiGecmisi([Description("Hayvan id")] int hayvanId)
    {
        var hayvan = await _db.Hayvanlar
            .AsNoTracking()
            .Include(h => h.AsiKayitlari)
            .FirstOrDefaultAsync(h => h.Id == hayvanId);
        // Başkasının hayvanı da "bulunamadı" der, var olup olmadığı sızmasın
        if (hayvan is null || !await _aktif.HayvanaErisebilirMiAsync(hayvan))
            throw new McpException("Hayvan bulunamadı.");

        var bugun = DateTime.Today;
        var asilar = hayvan.AsiKayitlari.OrderByDescending(a => a.YapilmaTarihi).Select(a => a.ToDto()).ToList();
        var siradaki = asilar.Where(a => a.SonrakiDozTarihi >= bugun).OrderBy(a => a.SonrakiDozTarihi).FirstOrDefault();
        return new AsiGecmisiDto(hayvan.Id, hayvan.Ad, asilar, siradaki);
    }

    [McpServerTool(Name = "randevularimi_listele", ReadOnly = true)]
    [Description("Giriş yapan kullanıcının randevularını listeler. Durum: Bekliyor, Onaylandi, Reddedildi, Tamamlandi, IptalEdildi.")]
    public async Task<List<RandevuDto>> RandevularimiListele(
        [Description("Duruma göre filtre (isteğe bağlı)")] RandevuDurumu? durum = null,
        [Description("true ise sadece bugünden sonraki randevular")] bool sadeceYaklasan = false)
    {
        var sorgu = _aktif.ErisilebilirRandevular().AsNoTracking();
        if (durum is not null)
            sorgu = sorgu.Where(r => r.Durum == durum);
        if (sadeceYaklasan)
        {
            var simdi = DateTime.Now;
            sorgu = sorgu.Where(r => r.Tarih >= simdi);
        }
        return await sorgu.OrderBy(r => r.Tarih).DtoyaCevir().ToListAsync();
    }

    [McpServerTool(Name = "randevu_olustur", Destructive = false, Idempotent = false)]
    [Description("Kullanıcının hayvanı için randevu talebi oluşturur. Randevu 'Bekliyor' durumunda açılır, " +
                 "veteriner veya yönetici onaylar. Önce bos_saatleri_getir ile uygun saati bulun.")]
    [Authorize(Roles = Roller.Admin + "," + Roller.Uye)]
    public async Task<RandevuDto> RandevuOlustur(
        [Description("Hayvan id (hayvanlarimi_listele)")] int hayvanId,
        [Description("Veteriner id (veterinerleri_listele)")] int veterinerId,
        [Description("Hizmet id (hizmetleri_listele)")] int hizmetId,
        [Description("Randevu başlangıcı, yyyy-MM-ddTHH:mm biçiminde, ör. 2026-12-15T10:30")] string tarih,
        [Description("Şikâyet / açıklama (isteğe bağlı, en fazla 500 karakter)")] string? aciklama = null)
    {
        if (!DateTime.TryParseExact(tarih, new[] { "yyyy-MM-ddTHH:mm", "yyyy-MM-dd HH:mm", "yyyy-MM-ddTHH:mm:ss" },
                CultureInfo.InvariantCulture, DateTimeStyles.None, out var baslangic))
            throw new McpException("tarih yyyy-MM-ddTHH:mm biçiminde olmalı, ör. 2026-12-15T10:30.");
        if (aciklama?.Length > 500)
            throw new McpException("Açıklama en fazla 500 karakter olabilir.");

        var hayvan = await _db.Hayvanlar.AsNoTracking().FirstOrDefaultAsync(h => h.Id == hayvanId);
        if (hayvan is null || !await _aktif.HayvanaErisebilirMiAsync(hayvan))
            throw new McpException("Hayvan bulunamadı.");

        var sonuc = await _randevuServisi.OlusturAsync(new RandevuTalebi(hayvan.Id, veterinerId, hizmetId, baslangic, aciklama));
        if (!sonuc.Basarili)
            throw new McpException(sonuc.Hata!);

        return await _db.Randevular.Where(r => r.Id == sonuc.Randevu!.Id).DtoyaCevir().FirstAsync();
    }

    private static DateOnly GunuCoz(string gun) =>
        DateOnly.TryParseExact(gun, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var t)
            ? t
            : throw new McpException("gun yyyy-MM-dd biçiminde olmalı, ör. 2026-12-15.");
}
