namespace VeterinerKlinik.Web.Ayarlar;

// appsettings.json'daki "Jwt" bölümü. REST API ve MCP istemcileri (Postman, MCP Inspector)
// tarayıcı çerezi kullanamadığı için api/hesap/token ile alınan JWT ile giriş yapar.
public class JwtAyarlari
{
    public const string Bolum = "Jwt";

    public string Yayinci { get; set; } = "VeterinerKlinik";

    public string Hedef { get; set; } = "VeterinerKlinik";

    // En az 32 karakter. Gerçek ortamda ayar dosyası yerine ortam değişkeninden verilmeli (Jwt__Anahtar).
    public string Anahtar { get; set; } = string.Empty;

    public int GecerlilikSaat { get; set; } = 8;
}
