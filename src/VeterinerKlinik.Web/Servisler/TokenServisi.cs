using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using VeterinerKlinik.Web.Ayarlar;
using VeterinerKlinik.Web.Models;

namespace VeterinerKlinik.Web.Servisler;

// Giriş yapan kullanıcı için JWT üretir. Token'daki claim'ler çerezdekilerle aynı
// (NameIdentifier, Name, Role), böylece AktifKullanici iki girişte de aynı çalışır.
public class TokenServisi
{
    private readonly JwtAyarlari _ayarlar;
    private readonly TimeProvider _saat;

    public TokenServisi(IOptions<JwtAyarlari> ayarlar, TimeProvider saat)
    {
        _ayarlar = ayarlar.Value;
        _saat = saat;
    }

    public static SymmetricSecurityKey ImzaAnahtari(JwtAyarlari ayarlar) =>
        new(Encoding.UTF8.GetBytes(ayarlar.Anahtar));

    public (string Token, DateTime Bitis) Uret(Kullanici kullanici, IEnumerable<string> roller)
    {
        var bitis = _saat.GetUtcNow().UtcDateTime.AddHours(_ayarlar.GecerlilikSaat);

        var claimler = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, kullanici.Id),
            new(ClaimTypes.Name, kullanici.Email ?? kullanici.UserName ?? kullanici.Id),
            new("ad_soyad", kullanici.AdSoyad)
        };
        claimler.AddRange(roller.Select(r => new Claim(ClaimTypes.Role, r)));

        var tanim = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(claimler),
            Issuer = _ayarlar.Yayinci,
            Audience = _ayarlar.Hedef,
            Expires = bitis,
            SigningCredentials = new SigningCredentials(ImzaAnahtari(_ayarlar), SecurityAlgorithms.HmacSha256)
        };

        return (new JsonWebTokenHandler().CreateToken(tanim), bitis);
    }
}
