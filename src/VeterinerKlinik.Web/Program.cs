using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Web.Data;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<VeterinerKlinikDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("VeterinerKlinik")));

builder.Services.AddControllersWithViews();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
