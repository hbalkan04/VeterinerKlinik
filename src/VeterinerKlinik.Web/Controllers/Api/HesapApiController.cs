using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinik.Web.Dto;
using VeterinerKlinik.Web.Models;
using VeterinerKlinik.Web.Servisler;

namespace VeterinerKlinik.Web.Controllers.Api;

// API ve MCP istemcileri için giriş: e-posta + şifre karşılığında JWT verir.
// Sonraki isteklerde "Authorization: Bearer <token>" başlığı gönderilir.
[ApiController]
[Route("api/hesap")]
[Produces("application/json")]
public class HesapApiController : ControllerBase
{
    private readonly UserManager<Kullanici> _kullaniciYonetici;
    private readonly SignInManager<Kullanici> _girisYonetici;
    private readonly TokenServisi _tokenServisi;

    public HesapApiController(UserManager<Kullanici> kullaniciYonetici, SignInManager<Kullanici> girisYonetici, TokenServisi tokenServisi)
    {
        _kullaniciYonetici = kullaniciYonetici;
        _girisYonetici = girisYonetici;
        _tokenServisi = tokenServisi;
    }

    // POST api/hesap/token  { "email": "...", "sifre": "..." }
    [HttpPost("token")]
    public async Task<ActionResult<TokenCevabiDto>> Token(TokenIstegiDto istek)
    {
        var kullanici = await _kullaniciYonetici.FindByEmailAsync(istek.Email);
        if (kullanici is null)
            return Unauthorized(new ProblemDetails { Title = "E-posta veya şifre hatalı.", Status = 401 });

        var sonuc = await _girisYonetici.CheckPasswordSignInAsync(kullanici, istek.Sifre, lockoutOnFailure: false);
        if (!sonuc.Succeeded)
            return Unauthorized(new ProblemDetails { Title = "E-posta veya şifre hatalı.", Status = 401 });

        var roller = await _kullaniciYonetici.GetRolesAsync(kullanici);
        var (token, bitis) = _tokenServisi.Uret(kullanici, roller);
        return new TokenCevabiDto(token, bitis, kullanici.AdSoyad, roller);
    }
}
