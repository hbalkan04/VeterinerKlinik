# Yol Haritası

Proje yapısı:

```
src/
  VeterinerKlinik.Web/      ASP.NET Core MVC (.NET 10) web uygulaması
    Models/                 Sahip, Hayvan, Veteriner, Randevu
    Controllers/            (sonraki adım)
    Views/                  (sonraki adım)
    Data/                   EF Core DbContext (sonraki adım)
  VeterinerKlinik.Mcp/      MCP sunucusu (sonraki adım)
```

## Adımlar
- [x] Proje iskeleti ve .editorconfig
- [x] Model taslakları
- [ ] EF Core DbContext, ilişkiler ve ilk migration
- [ ] Sahip / Hayvan / Veteriner CRUD sayfaları
- [ ] Randevu oluşturma, çakışma kontrolü ve durum yönetimi
- [ ] Kimlik doğrulama ve admin paneli
- [ ] MCP sunucusu (randevu sorgulama/oluşturma araçları)
- [ ] Arayüz düzenlemeleri ve son testler
