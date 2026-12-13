namespace VeterinerKlinik.Web.Ayarlar;

// appsettings.json'daki "Klinik" bölümü. Tek klinik olduğu için veritabanı yerine
// ayar dosyasında tutuluyor.
public class KlinikAyarlari
{
    public const string Bolum = "Klinik";

    public string Ad { get; set; } = "Veteriner Klinik";

    public TimeSpan Acilis { get; set; } = new(9, 0, 0);

    public TimeSpan Kapanis { get; set; } = new(18, 0, 0);

    public DayOfWeek[] KapaliGunler { get; set; } = { DayOfWeek.Sunday };

    // Randevu saatleri bu aralıkla başlar (09:00, 09:15, 09:30...)
    public int RandevuAraligiDakika { get; set; } = 15;

    public bool AcikMi(DayOfWeek gun) => !KapaliGunler.Contains(gun);
}
