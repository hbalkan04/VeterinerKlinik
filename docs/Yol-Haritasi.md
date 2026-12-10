# Yol Haritası

Proje yapısı:

```
src/
  VeterinerKlinik.Web/      ASP.NET Core MVC (.NET 10) web uygulaması
    Models/                 Sahip, Hayvan, Veteriner, Randevu
    Controllers/            (sonraki adım)
    Views/                  (sonraki adım)
    Data/                   EF Core DbContext
  VeterinerKlinik.Mcp/      MCP sunucusu (sonraki adım)
```

## Adımlar
- [x] Proje iskeleti ve .editorconfig
- [x] Model taslakları
- [x] Model doğrulamaları, Hizmet ve AsiKaydi modelleri
- [x] EF Core (SQLite) DbContext ve ilişkiler
- [ ] Identity (Admin / Veteriner / Üye rolleri) ve ilk migration
- [ ] Sahip / Hayvan / Veteriner CRUD sayfaları
- [ ] Randevu oluşturma, çakışma kontrolü ve durum yönetimi
- [ ] Admin paneli
- [ ] REST API (DTO + LINQ filtreleme) ve servis katmanı
- [ ] MCP sunucusu (randevu sorgulama/oluşturma araçları)
- [ ] Arayüz düzenlemeleri, son testler ve README raporu
