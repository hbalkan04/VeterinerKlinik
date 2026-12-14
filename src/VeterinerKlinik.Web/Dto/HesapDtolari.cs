using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinik.Web.Dto;

public class TokenIstegiDto
{
    [Required(ErrorMessage = "E-posta zorunludur.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi girin.")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Şifre zorunludur.")]
    public string Sifre { get; set; } = string.Empty;
}

public record TokenCevabiDto(string Token, DateTime Bitis, string AdSoyad, IList<string> Roller);
