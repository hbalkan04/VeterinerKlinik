using System.Globalization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Localization;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Web.Ayarlar;
using VeterinerKlinik.Web.Data;
using VeterinerKlinik.Web.Models;
using VeterinerKlinik.Web.Servisler;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<VeterinerKlinikDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("VeterinerKlinik")));

builder.Services.AddIdentity<Kullanici, IdentityRole>(options =>
    {
        // Ödevde admin şifresi "sau" istendiği için kurallar gevşetildi
        options.Password.RequiredLength = 3;
        options.Password.RequireDigit = false;
        options.Password.RequireLowercase = false;
        options.Password.RequireUppercase = false;
        options.Password.RequireNonAlphanumeric = false;
        options.User.RequireUniqueEmail = true;
    })
    .AddEntityFrameworkStores<VeterinerKlinikDbContext>()
    .AddDefaultTokenProviders();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Hesap/Giris";
    options.LogoutPath = "/Hesap/Cikis";
    options.AccessDeniedPath = "/Hesap/ErisimEngellendi";

    // API isteklerinde giriş sayfasına yönlendirme yerine 401/403 dönülür
    options.Events.OnRedirectToLogin = context =>
    {
        if (ApiIstegiMi(context.Request))
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        else
            context.Response.Redirect(context.RedirectUri);
        return Task.CompletedTask;
    };
    options.Events.OnRedirectToAccessDenied = context =>
    {
        if (ApiIstegiMi(context.Request))
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
        else
            context.Response.Redirect(context.RedirectUri);
        return Task.CompletedTask;
    };
});

builder.Services.Configure<KlinikAyarlari>(builder.Configuration.GetSection(KlinikAyarlari.Bolum));

builder.Services.AddControllersWithViews();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<AktifKullanici>();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<RandevuServisi>();
builder.Services.AddScoped<RaporServisi>();

var app = builder.Build();

await VeriTohumu.YukleAsync(app.Services);

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
// Türkçe kültür, ama ondalık ayırıcı nokta: <input type="number"> ve
// jQuery Validation sayıyı "12.5" diye gönderiyor, virgül beklenirse 125 okunur.
var kultur = (CultureInfo)CultureInfo.GetCultureInfo("tr-TR").Clone();
kultur.NumberFormat.NumberDecimalSeparator = ".";
kultur.NumberFormat.NumberGroupSeparator = ",";
kultur.NumberFormat.CurrencyDecimalSeparator = ".";
kultur.NumberFormat.CurrencyGroupSeparator = ",";
app.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture(kultur),
    SupportedCultures = new[] { kultur },
    SupportedUICultures = new[] { kultur }
});

app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();

static bool ApiIstegiMi(HttpRequest istek) => istek.Path.StartsWithSegments("/api");
