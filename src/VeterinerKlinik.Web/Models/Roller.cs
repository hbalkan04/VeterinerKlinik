namespace VeterinerKlinik.Web.Models;

public static class Roller
{
    public const string Admin = "Admin";
    public const string Veteriner = "Veteriner";
    public const string Uye = "Uye";

    // [Authorize(Roles = Roller.Personel)] için: Admin veya Veteriner
    public const string Personel = Admin + "," + Veteriner;

    public static readonly string[] Hepsi = { Admin, Veteriner, Uye };
}
