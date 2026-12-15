using System.Globalization;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Localization;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using VeterinerKlinik.Web.Ayarlar;
using VeterinerKlinik.Web.Data;
using VeterinerKlinik.Web.Mcp;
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
    .AddErrorDescriber<TurkceIdentityHatalari>()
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

// Tarayıcı Identity çerezi ile, API/MCP istemcileri JWT (Authorization: Bearer) ile giriş yapar.
// "Authorization: Bearer" başlığı varsa JWT, yoksa çerez kullanılır.
const string CerezVeyaJwt = "CerezVeyaJwt";
var jwtAyarlari = builder.Configuration.GetSection(JwtAyarlari.Bolum).Get<JwtAyarlari>() ?? new JwtAyarlari();
// İmza anahtarı depoda tutulmaz: user-secrets (dotnet user-secrets set "Jwt:Anahtar" "...")
// ya da ortam değişkeni (Jwt__Anahtar) ile verilir. Verilmemişse her açılışta rastgele
// geçici bir anahtar üretilir; bu durumda uygulama yeniden başlayınca eski token'lar geçersiz olur.
if (string.IsNullOrWhiteSpace(jwtAyarlari.Anahtar))
{
    jwtAyarlari.Anahtar = Convert.ToBase64String(RandomNumberGenerator.GetBytes(48));
    builder.Configuration[$"{JwtAyarlari.Bolum}:{nameof(JwtAyarlari.Anahtar)}"] = jwtAyarlari.Anahtar;
    Console.WriteLine("Uyarı: Jwt:Anahtar ayarlanmamış, geçici bir anahtar üretildi.");
}
else if (jwtAyarlari.Anahtar.Length < 32)
{
    throw new InvalidOperationException("Jwt:Anahtar ayarı en az 32 karakter olmalı.");
}

builder.Services.Configure<JwtAyarlari>(builder.Configuration.GetSection(JwtAyarlari.Bolum));
builder.Services.AddAuthentication(options =>
    {
        options.DefaultScheme = CerezVeyaJwt;
        options.DefaultAuthenticateScheme = CerezVeyaJwt;
        options.DefaultChallengeScheme = CerezVeyaJwt;
        options.DefaultForbidScheme = CerezVeyaJwt;
    })
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false; // claim adları token'dakiyle aynı kalsın (ClaimTypes.*)
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidIssuer = jwtAyarlari.Yayinci,
            ValidAudience = jwtAyarlari.Hedef,
            IssuerSigningKey = TokenServisi.ImzaAnahtari(jwtAyarlari),
            NameClaimType = ClaimTypes.Name,
            RoleClaimType = ClaimTypes.Role
        };
    })
    .AddPolicyScheme(CerezVeyaJwt, "Çerez veya JWT", options =>
    {
        options.ForwardDefaultSelector = context =>
        {
            string? baslik = context.Request.Headers.Authorization;
            return baslik?.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase) == true
                ? JwtBearerDefaults.AuthenticationScheme
                : IdentityConstants.ApplicationScheme;
        };
    });

builder.Services.Configure<KlinikAyarlari>(builder.Configuration.GetSection(KlinikAyarlari.Bolum));

builder.Services.AddControllersWithViews()
    // API'de enum'lar sayı yerine ad olarak yazılır: "durum": "Bekliyor"
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<AktifKullanici>();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<RandevuServisi>();
builder.Services.AddScoped<RaporServisi>();
builder.Services.AddSingleton<TokenServisi>();

// MCP sunucusu: Streamable HTTP, oturumsuz (her istek kendi HttpContext'i ve DbContext'i ile çalışır)
builder.Services.AddMcpServer()
    .WithHttpTransport(options => options.Stateless = true)
    .AddAuthorizationFilters()
    .WithTools<KlinikAraclari>(KlinikAraclari.JsonAyarlari);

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

// MCP ucu: giriş zorunlu (JWT: Authorization: Bearer <api/hesap/token'dan alınan token>)
app.MapMcp("/mcp").RequireAuthorization();

app.Run();

static bool ApiIstegiMi(HttpRequest istek) =>
    istek.Path.StartsWithSegments("/api") || istek.Path.StartsWithSegments("/mcp");
