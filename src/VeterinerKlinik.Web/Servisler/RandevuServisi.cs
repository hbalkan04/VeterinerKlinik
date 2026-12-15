using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using VeterinerKlinik.Web.Ayarlar;
using VeterinerKlinik.Web.Data;
using VeterinerKlinik.Web.Models;

namespace VeterinerKlinik.Web.Servisler;

public record RandevuTalebi(int HayvanId, int VeterinerId, int HizmetId, DateTime Tarih, string? Aciklama);

public record IslemSonucu(bool Basarili, string? Hata = null, Randevu? Randevu = null)
{
    public static IslemSonucu Tamam(Randevu randevu) => new(true, null, randevu);
    public static IslemSonucu Hatali(string hata) => new(false, hata);
}

// Randevu iş kuralları tek yerde: MVC sayfaları, REST API ve MCP araçları bu servisi kullanır.
// Kimin hangi randevuya erişebileceği (yetki) çağıran tarafta kontrol edilir.
public class RandevuServisi
{
    // Henüz gerçekleşmemiş randevular (iptal edilebilir)
    public static readonly RandevuDurumu[] AktifDurumlar = { RandevuDurumu.Bekliyor, RandevuDurumu.Onaylandi };

    // Bu durumdaki randevular veterinerin takviminde yer kaplar (tamamlanan muayene de o saati doldurmuştur)
    public static readonly RandevuDurumu[] TakvimDurumlari = { RandevuDurumu.Bekliyor, RandevuDurumu.Onaylandi, RandevuDurumu.Tamamlandi };

    private readonly VeterinerKlinikDbContext _db;
    private readonly KlinikAyarlari _klinik;
    private readonly TimeProvider _saat;

    public RandevuServisi(VeterinerKlinikDbContext db, IOptions<KlinikAyarlari> klinik, TimeProvider saat)
    {
        _db = db;
        _klinik = klinik.Value;
        _saat = saat;
    }

    private DateTime Simdi => _saat.GetLocalNow().DateTime;

    public async Task<IslemSonucu> OlusturAsync(RandevuTalebi talep)
    {
        var hayvan = await _db.Hayvanlar.FindAsync(talep.HayvanId);
        if (hayvan is null)
            return IslemSonucu.Hatali("Hayvan bulunamadı.");

        var veteriner = await _db.Veterinerler.FindAsync(talep.VeterinerId);
        if (veteriner is null)
            return IslemSonucu.Hatali("Veteriner bulunamadı.");

        var hizmet = await _db.Hizmetler.FindAsync(talep.HizmetId);
        if (hizmet is null)
            return IslemSonucu.Hatali("Hizmet bulunamadı.");

        var tarih = SaniyeleriAt(talep.Tarih);
        var hata = await UygunlukHatasiAsync(veteriner.Id, hizmet, tarih, hayvan.Id);
        if (hata is not null)
            return IslemSonucu.Hatali(hata);

        var randevu = new Randevu
        {
            HayvanId = hayvan.Id,
            VeterinerId = veteriner.Id,
            HizmetId = hizmet.Id,
            Tarih = tarih,
            Aciklama = string.IsNullOrWhiteSpace(talep.Aciklama) ? null : talep.Aciklama.Trim(),
            Durum = RandevuDurumu.Bekliyor
        };
        _db.Randevular.Add(randevu);
        await _db.SaveChangesAsync();
        return IslemSonucu.Tamam(randevu);
    }

    // Randevu alınabiliyorsa null, alınamıyorsa nedenini döndürür
    public async Task<string?> UygunlukHatasiAsync(int veterinerId, Hizmet hizmet, DateTime baslangic, int? hayvanId = null)
    {
        var bitis = baslangic.AddMinutes(hizmet.SureDakika);

        if (baslangic <= Simdi)
            return "Geçmiş bir saate randevu alınamaz.";

        if (baslangic.Minute % _klinik.RandevuAraligiDakika != 0)
            return $"Randevu saati {_klinik.RandevuAraligiDakika} dakikalık aralıklarla seçilmelidir.";

        if (!_klinik.AcikMi(baslangic.DayOfWeek))
            return "Klinik bu gün kapalı.";

        if (bitis.Date != baslangic.Date || baslangic.TimeOfDay < _klinik.Acilis || bitis.TimeOfDay > _klinik.Kapanis)
            return $"Randevu klinik çalışma saatleri ({_klinik.Acilis:hh\\:mm}-{_klinik.Kapanis:hh\\:mm}) içinde bitmelidir.";

        // Hizmetin tamamı veterinerin çalışma aralıklarından birinin içinde olmalı
        var araliklar = await _db.VeterinerMusaitlikleri
            .AsNoTracking()
            .Where(m => m.VeterinerId == veterinerId && m.Gun == baslangic.DayOfWeek)
            .ToListAsync();
        if (!araliklar.Any(m => m.Baslangic <= baslangic.TimeOfDay && bitis.TimeOfDay <= m.Bitis))
            return "Veteriner bu saatte çalışmıyor.";

        // Aynı gündeki aktif randevularla çakışma (süre hizmete göre değiştiği için bellekte bakılıyor)
        var gunBasi = baslangic.Date;
        var gunSonu = gunBasi.AddDays(1);
        var gunRandevulari = await _db.Randevular
            .AsNoTracking()
            .Include(r => r.Hizmet)
            .Where(r => r.Tarih >= gunBasi && r.Tarih < gunSonu && TakvimDurumlari.Contains(r.Durum))
            .Where(r => r.VeterinerId == veterinerId || (hayvanId != null && r.HayvanId == hayvanId))
            .ToListAsync();

        foreach (var r in gunRandevulari)
        {
            var rBitis = r.Tarih.AddMinutes(r.Hizmet!.SureDakika);
            if (baslangic < rBitis && r.Tarih < bitis)
            {
                return r.VeterinerId == veterinerId
                    ? $"Veterinerin {r.Tarih:HH:mm}-{rBitis:HH:mm} arasında başka bir randevusu var."
                    : $"Hayvanın {r.Tarih:HH:mm}-{rBitis:HH:mm} arasında başka bir randevusu var.";
            }
        }

        return null;
    }

    // Seçilen gün için veterinerin bu hizmete uygun boş başlangıç saatleri
    public async Task<List<DateTime>> BosSaatlerAsync(int veterinerId, int hizmetId, DateOnly gun)
    {
        var hizmet = await _db.Hizmetler.FindAsync(hizmetId);
        var sonuc = new List<DateTime>();
        if (hizmet is null)
            return sonuc;

        var adim = TimeSpan.FromMinutes(_klinik.RandevuAraligiDakika);
        for (var saat = _klinik.Acilis; saat < _klinik.Kapanis; saat += adim)
        {
            var aday = gun.ToDateTime(TimeOnly.FromTimeSpan(saat));
            if (await UygunlukHatasiAsync(veterinerId, hizmet, aday) is null)
                sonuc.Add(aday);
        }
        return sonuc;
    }

    // Verilen saatte bu hizmeti verebilecek veterinerler
    public async Task<List<Veteriner>> UygunVeterinerlerAsync(int hizmetId, DateTime tarih)
    {
        var hizmet = await _db.Hizmetler.FindAsync(hizmetId);
        if (hizmet is null)
            return new List<Veteriner>();

        var veterinerler = await _db.Veterinerler.AsNoTracking().OrderBy(v => v.AdSoyad).ToListAsync();
        var uygunlar = new List<Veteriner>();
        foreach (var v in veterinerler)
        {
            if (await UygunlukHatasiAsync(v.Id, hizmet, SaniyeleriAt(tarih)) is null)
                uygunlar.Add(v);
        }
        return uygunlar;
    }

    public Task<IslemSonucu> OnaylaAsync(int randevuId) =>
        DurumDegistirAsync(randevuId, RandevuDurumu.Onaylandi, RandevuDurumu.Bekliyor);

    public Task<IslemSonucu> ReddetAsync(int randevuId) =>
        DurumDegistirAsync(randevuId, RandevuDurumu.Reddedildi, RandevuDurumu.Bekliyor);

    public async Task<IslemSonucu> IptalEtAsync(int randevuId)
    {
        var randevu = await _db.Randevular.FindAsync(randevuId);
        if (randevu is null)
            return IslemSonucu.Hatali("Randevu bulunamadı.");
        if (randevu.Tarih <= Simdi)
            return IslemSonucu.Hatali("Saati geçmiş randevu iptal edilemez.");
        return await DurumDegistirAsync(randevuId, RandevuDurumu.IptalEdildi, AktifDurumlar);
    }

    // Veteriner muayeneyi bitirince notunu yazar, randevu tamamlanır
    public async Task<IslemSonucu> MuayeneNotuYazAsync(int randevuId, string not)
    {
        if (string.IsNullOrWhiteSpace(not))
            return IslemSonucu.Hatali("Muayene notu boş olamaz.");
        if (not.Length > 2000)
            return IslemSonucu.Hatali("Muayene notu en fazla 2000 karakter olabilir.");

        var randevu = await _db.Randevular.FindAsync(randevuId);
        if (randevu is null)
            return IslemSonucu.Hatali("Randevu bulunamadı.");
        if (randevu.Durum is not (RandevuDurumu.Onaylandi or RandevuDurumu.Tamamlandi))
            return IslemSonucu.Hatali("Muayene notu sadece onaylanmış randevuya yazılabilir.");
        if (randevu.Tarih > Simdi)
            return IslemSonucu.Hatali("Muayene notu randevu saati geldikten sonra yazılabilir.");

        randevu.MuayeneNotu = not.Trim();
        randevu.Durum = RandevuDurumu.Tamamlandi;
        await _db.SaveChangesAsync();
        return IslemSonucu.Tamam(randevu);
    }

    private async Task<IslemSonucu> DurumDegistirAsync(int randevuId, RandevuDurumu yeni, params RandevuDurumu[] izinliDurumlar)
    {
        var randevu = await _db.Randevular.FindAsync(randevuId);
        if (randevu is null)
            return IslemSonucu.Hatali("Randevu bulunamadı.");
        if (!izinliDurumlar.Contains(randevu.Durum))
            return IslemSonucu.Hatali($"Bu randevu \"{randevu.Durum}\" durumunda, işlem yapılamaz.");

        randevu.Durum = yeni;
        await _db.SaveChangesAsync();
        return IslemSonucu.Tamam(randevu);
    }

    private static DateTime SaniyeleriAt(DateTime t) => new(t.Year, t.Month, t.Day, t.Hour, t.Minute, 0);
}
