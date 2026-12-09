namespace VeterinerKlinik.Web.Models;

public class Sahip
{
    public int Id { get; set; }
    public string AdSoyad { get; set; } = string.Empty;
    public string Telefon { get; set; } = string.Empty;
    public string? Email { get; set; }

    public ICollection<Hayvan> Hayvanlar { get; set; } = new List<Hayvan>();
}
