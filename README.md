# VeterinerKlinik

- Öğrenci No: B231200011
- Ad Soyad: Hasan Basri Alkan
- Grup: A Grubu, BSMT 3. Sınıf
- GitHub: https://github.com/hbalkan04/VeterinerKlinik

ASP.NET Core MVC ile Veteriner Kliniği Randevu Sistemi (Web Programlama Proje Ödevi)

## İçindekiler

1. [Proje tanıtımı](#1-proje-tanıtımı)
2. [Kullanılan teknolojiler](#2-kullanılan-teknolojiler)
3. [Kurulum ve çalıştırma](#3-kurulum-ve-çalıştırma)
4. [Roller ve hazır hesaplar](#4-roller-ve-hazır-hesaplar)
5. [Veri modeli ve ER diyagramı](#5-veri-modeli-ve-er-diyagramı)
6. [Randevu iş kuralları](#6-randevu-iş-kuralları)
7. [Yetkilendirme ve doğrulama](#7-yetkilendirme-ve-doğrulama)
8. [REST API](#8-rest-api)
9. [MCP sunucusu](#9-mcp-sunucusu)
10. [Ekran görüntüleri](#10-ekran-görüntüleri)
11. [Proje yapısı](#11-proje-yapısı)

## 1. Proje tanıtımı

Bir veteriner kliniğinin randevu ve hasta takibini yapan web uygulaması. Hayvan sahipleri siteye üye olup
evcil hayvanlarını kaydeder, hizmet ve veteriner seçerek boş saatlerden randevu talep eder. Talep
"Bekliyor" durumunda açılır; yönetici ya da ilgili veteriner onaylar veya reddeder. Muayene saati gelince
veteriner muayene notunu yazar ve randevu "Tamamlandı" olur. Aşı kayıtları tutulur, sıradaki doz tarihi
takip edilir.

Aynı iş kuralları üç yerden kullanılır:

- **MVC arayüzü** (Bootstrap 5): üye, veteriner ve yönetici sayfaları, yönetim paneli
- **REST API** (`/api/...`): DTO döndüren, LINQ ile filtrelenen uçlar, JWT ile giriş
- **MCP sunucusu** (`/mcp`): yapay zekâ istemcilerinin (Claude, MCP Inspector) kullanabildiği 7 araç

Randevu kuralları `Servisler/RandevuServisi.cs` içinde tek yerde durur; MVC controller'ları, API ve MCP
araçları bu servisi çağırır. Böylece çakışma ve müsaitlik kontrolü her kanalda aynı çalışır.

**Başlıca özellikler**

| Modül | Açıklama |
|---|---|
| Üyelik | Kayıt, giriş, çıkış (ASP.NET Core Identity). Kayıt olan kullanıcı "Üye" rolü alır ve sahip kaydı açılır. |
| Hizmetler | Ad, süre (dk), ücret. Listeleme herkese açık, ekleme/düzenleme/silme yöneticide. |
| Veterinerler | Uzmanlık ve haftalık çalışma saatleri. Yeni veteriner eklenince ona giriş hesabı açılır. |
| Evcil hayvanlar | Tür, ırk, doğum tarihi, kilo. Üye sadece kendi hayvanlarını görür ve düzenler. |
| Aşı kayıtları | Aşı adı, yapılma tarihi, sonraki doz. Hayvan detayında aşı geçmişi. |
| Randevular | Boş saat listesiyle randevu alma, onay/red, iptal, muayene notu. |
| Yönetim paneli | Özet sayılar, onay bekleyen ve bugünkü randevular, hizmete göre ciro, yaklaşan aşılar. |

## 2. Kullanılan teknolojiler

- .NET 10, ASP.NET Core MVC
- Entity Framework Core 10 (Code First, SQLite, migration'lar `Data/Migrations` altında)
- ASP.NET Core Identity (çerez ile giriş, 3 rol)
- JWT Bearer (API ve MCP istemcileri için)
- ModelContextProtocol.AspNetCore 2.4.1 (Streamable HTTP MCP sunucusu)
- Bootstrap 5.3, jQuery Validation + Unobtrusive (istemci tarafı doğrulama)

## 3. Kurulum ve çalıştırma

Gerekenler: [.NET 10 SDK](https://dotnet.microsoft.com/download).

```bash
git clone https://github.com/hbalkan04/VeterinerKlinik.git
cd VeterinerKlinik
dotnet run --project src/VeterinerKlinik.Web
```

- Veritabanı (`veterinerklinik.db`, SQLite) ilk açılışta migration'larla oluşturulur ve başlangıç verisi
  (roller, yönetici, 2 veteriner, 4 hizmet, çalışma saatleri) eklenir. Ayrı bir kurulum adımı yoktur.
- Adres konsolda yazar (ör. `http://localhost:5xxx`).
- **JWT imza anahtarı depoda tutulmaz.** Verilmezse uygulama her açılışta geçici bir anahtar üretir
  (uygulama yeniden başlayınca eski token'lar geçersiz olur). Kalıcı anahtar için:

  ```bash
  cd src/VeterinerKlinik.Web
  dotnet user-secrets set "Jwt:Anahtar" "en-az-32-karakterlik-gizli-bir-anahtar-yazin"
  ```

  ya da ortam değişkeni: `Jwt__Anahtar=...`

Klinik çalışma saatleri `appsettings.json` içindeki `Klinik` bölümündedir (09:00-18:00, Pazar kapalı,
randevu aralığı 15 dk).

## 4. Roller ve hazır hesaplar

| Rol | E-posta | Şifre | Yapabildikleri |
|---|---|---|---|
| Admin | `b231200011@sakarya.edu.tr` | `sau` | Her şey: hizmet ve veteriner yönetimi, tüm hayvan ve randevular, onay/red, yönetim paneli, ciro |
| Veteriner | `ayse.yilmaz@veterinerklinik.local` | `vet123` | Kendi randevularını onaylar/reddeder, muayene notu yazar, aşı kaydı girer |
| Veteriner | `mehmet.kaya@veterinerklinik.local` | `vet123` | (aynı) |
| Üye | Siteden kayıt olunur | | Kendi hayvanlarını ve randevularını yönetir, randevu talep eder |

Admin şifresi ödev yönergesinde istendiği için kısa tutuldu; Identity şifre kuralları bu yüzden gevşetildi.

## 5. Veri modeli ve ER diyagramı

```mermaid
erDiagram
    Kullanici ||--o| Sahip : "hesabı"
    Kullanici ||--o| Veteriner : "hesabı"
    Sahip ||--o{ Hayvan : "sahibi"
    Hayvan ||--o{ AsiKaydi : "aşıları"
    Hayvan ||--o{ Randevu : "randevuları"
    Veteriner ||--o{ Randevu : "yürütür"
    Veteriner ||--o{ VeterinerMusaitlik : "çalışma saatleri"
    Hizmet ||--o{ Randevu : "hizmeti"

    Kullanici {
        string Id PK
        string AdSoyad
        string Email
        string PasswordHash
    }
    Sahip {
        int Id PK
        string AdSoyad
        string Telefon
        string Email
        string KullaniciId FK
    }
    Hayvan {
        int Id PK
        string Ad
        string Tur
        string Irk
        date DogumTarihi
        decimal Kilo
        int SahipId FK
    }
    Veteriner {
        int Id PK
        string AdSoyad
        string Uzmanlik
        string KullaniciId FK
    }
    VeterinerMusaitlik {
        int Id PK
        int VeterinerId FK
        DayOfWeek Gun
        time Baslangic
        time Bitis
    }
    Hizmet {
        int Id PK
        string Ad
        int SureDakika
        decimal Ucret
    }
    AsiKaydi {
        int Id PK
        int HayvanId FK
        string AsiAdi
        date YapilmaTarihi
        date SonrakiDozTarihi
    }
    Randevu {
        int Id PK
        int HayvanId FK
        int VeterinerId FK
        int HizmetId FK
        datetime Tarih
        string Aciklama
        string MuayeneNotu
        string Durum
    }
```

- `Kullanici`, Identity'nin `IdentityUser` sınıfından türer; roller Identity'nin `AspNetRoles` /
  `AspNetUserRoles` tablolarında tutulur (Admin, Veteriner, Uye).
- `Randevu.Durum`: `Bekliyor`, `Onaylandi`, `Reddedildi`, `Tamamlandi`, `IptalEdildi` (veritabanında metin).
- Silme kuralları: hayvan silinince aşı kayıtları ve randevuları da silinir (cascade); randevusu olan hizmet
  ya da veteriner silinemez (Restrict, kullanıcıya uyarı gösterilir).

## 6. Randevu iş kuralları

`RandevuServisi` şu kontrolleri yapar (MVC, API ve MCP için aynı):

1. Tarih geçmişte olamaz, klinik açık gün ve saatte olmalı (Pazar kapalı, 09:00-18:00).
2. Başlangıç saati 15 dakikalık aralıklarda olmalı.
3. Randevu, hizmetin süresi boyunca (ör. 30 dk muayene, 120 dk operasyon) veterinerin o günkü çalışma
   aralıklarından birinin içinde kalmalı (öğle arası 12:30-13:30).
4. Veterinerin aynı saatlere denk gelen başka bir randevusu olmamalı. Bekleyen, onaylanan ve tamamlanan
   randevular takvimde yer kaplar; reddedilen ve iptal edilenler kaplamaz.
5. Aynı hayvanın aynı saatte başka bir randevusu olmamalı.
6. Durum geçişleri: `Bekliyor → Onaylandi / Reddedildi`, `Bekliyor/Onaylandi → IptalEdildi`,
   `Onaylandi → Tamamlandi` (muayene notu yazılınca, randevu saati geldikten sonra).

Boş saatler (`BosSaatlerAsync`) ve uygun hekimler (`UygunVeterinerlerAsync`) aynı kurallarla hesaplanır;
randevu formundaki saat listesi bu sonuçla doldurulur.

## 7. Yetkilendirme ve doğrulama

- Sayfa ve uçlarda `[Authorize(Roles = ...)]` kullanılır.
- Üye, adres çubuğundan id değiştirerek başkasının kaydını açamaz: başkasının hayvanı/randevusu için
  `403` (Erişim engellendi sayfası), olmayan kayıt için `404` döner (`Servisler/AktifKullanici.cs`).
- Veteriner sadece kendisine ait randevuları onaylayabilir ve not yazabilir.
- Doğrulama hem sunucuda (Data Annotations + `ModelState`, servis kuralları) hem istemcide (jQuery
  Unobtrusive Validation) yapılır. Ör. doğum tarihi ve aşının yapıldığı tarih ileri bir tarih olamaz, kilo
  0,01-200 kg, sonraki doz yapıldığı tarihten sonra olmalı.
- Formlar `[ValidateAntiForgeryToken]` ile korunur.

## 8. REST API

API çerezle (tarayıcıda giriş yapılmışsa) ya da JWT ile çalışır. Hatalar `ProblemDetails` biçimindedir.

| Metot | Adres | Yetki | Açıklama |
|---|---|---|---|
| POST | `/api/hesap/token` | herkes | E-posta + şifre ile JWT alır |
| GET | `/api/veterinerler?uzmanlik=&ara=&gun=Monday` | herkes | Veterinerler ve çalışma saatleri (LINQ filtreleri) |
| GET | `/api/veterinerler/{id}` | herkes | Tek veteriner, yoksa `404` |
| GET | `/api/veterinerler/uygun?hizmetId=1&tarih=2026-12-16T10:30` | herkes | O saatte boş olan hekimler |
| GET | `/api/veterinerler/{id}/bos-saatler?hizmetId=1&gun=2026-12-16` | herkes | Boş başlangıç saatleri |
| GET | `/api/hizmetler?enFazlaUcret=&enFazlaSure=&sirala=ucret` | herkes | Hizmetler |
| GET | `/api/hizmetler/ciro?baslangic=&bitis=` | Admin | Hizmete göre ciro (tamamlanan randevular) |
| GET | `/api/hayvanlar?tur=` | giriş | Üye kendi hayvanlarını, personel hepsini görür |
| GET | `/api/hayvanlar/{id}/asilar` | giriş | Aşı geçmişi ve sıradaki doz |
| GET | `/api/randevular?durum=&baslangic=&bitis=&veterinerId=` | giriş | Randevular |
| POST | `/api/randevular` | Admin, Üye | Randevu talebi, başarılıysa `201 Created` |
| POST | `/api/randevular/{id}/onayla`, `/reddet` | Admin, randevunun veterineri | Onay / red |

Durum kodları: `200` başarılı, `201` oluşturuldu, `400` doğrulama ya da kural hatası, `401` giriş yok,
`403` yetki yok, `404` kayıt yok.

Aşağıdaki örnekler uygulama çalışırken alınmış gerçek cevaplardır.

**Token alma**

```http
POST /api/hesap/token
Content-Type: application/json

{ "email": "zeynep@ornek.com", "sifre": "zeynep123" }
```

```json
HTTP/1.1 200 OK

{ "token": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...", "bitis": "2026-12-16T04:20:00Z",
  "adSoyad": "Zeynep Demir", "roller": ["Uye"] }
```

Yanlış şifre: `401 Unauthorized`. Sonraki isteklerde başlık: `Authorization: Bearer <token>`.

**LINQ filtresi: 600 ₺ altı hizmetler, ücrete göre sıralı**

```http
GET /api/hizmetler?enFazlaUcret=600&sirala=ucret
```

```json
[ { "id": 2, "ad": "Aşı Uygulaması", "sureDakika": 15, "ucret": 350.0 },
  { "id": 1, "ad": "Genel Muayene",  "sureDakika": 30, "ucret": 500.0 } ]
```

**Boş saatler** (Dr. Ayşe Yılmaz'ın 09:30-10:00 arası dolu olduğu gün)

```http
GET /api/veterinerler/1/bos-saatler?hizmetId=1&gun=2026-12-16
```

```json
{ "veterinerId": 1, "hizmetId": 1, "gun": "2026-12-16",
  "saatler": ["09:00", "10:00", "10:15", "10:30", "...", "12:00", "13:30", "...", "17:00"] }
```

**Aşı geçmişi** (üye token'ı ile kendi hayvanı)

```http
GET /api/hayvanlar/1/asilar
Authorization: Bearer <üye token'ı>
```

```json
{ "hayvanId": 1, "hayvanAdi": "Pamuk",
  "asilar": [
    { "id": 2, "asiAdi": "Karma Aşı", "yapilmaTarihi": "2026-11-20T00:00:00", "sonrakiDozTarihi": "2027-11-20T00:00:00" },
    { "id": 1, "asiAdi": "Kuduz", "yapilmaTarihi": "2025-12-28T00:00:00", "sonrakiDozTarihi": "2026-12-28T00:00:00" } ],
  "siradakiDoz": { "id": 1, "asiAdi": "Kuduz", "yapilmaTarihi": "2025-12-28T00:00:00", "sonrakiDozTarihi": "2026-12-28T00:00:00" } }
```

**Randevu oluşturma**

```http
POST /api/randevular
Authorization: Bearer <üye token'ı>
Content-Type: application/json

{ "hayvanId": 2, "veterinerId": 2, "hizmetId": 1, "tarih": "2026-12-16T11:00", "aciklama": "Topallama" }
```

```json
HTTP/1.1 201 Created
Location: http://localhost:5080/api/randevular/4

{ "id": 4, "tarih": "2026-12-16T11:00:00", "bitis": "2026-12-16T11:30:00", "durum": "Bekliyor",
  "hayvanId": 2, "hayvanAdi": "Karabaş", "veterinerId": 2, "veterinerAdi": "Dr. Mehmet Kaya",
  "hizmetId": 1, "hizmetAdi": "Genel Muayene", "ucret": 500.0, "aciklama": "Topallama", "muayeneNotu": null }
```

**Çakışan randevu** (aynı veterinere 11:15)

```json
HTTP/1.1 400 Bad Request

{ "title": "Veterinerin 11:00-11:30 arasında başka bir randevusu var.", "status": 400 }
```

**Yetki örnekleri**

| İstek | Sonuç |
|---|---|
| `GET /api/hayvanlar` (token yok) | `401 Unauthorized` |
| `GET /api/hizmetler/ciro` (üye token'ı) | `403 Forbidden` |
| `GET /api/hizmetler/ciro?baslangic=2026-12-01&bitis=2026-12-31` (admin) | `200 [{ "hizmetId": 1, "hizmet": "Genel Muayene", "randevuSayisi": 1, "ciro": 500.0 }]` |
| `GET /api/veterinerler/99` | `404 Not Found` |

Ayrıntılı uç listesi: [docs/API-ve-MCP.md](docs/API-ve-MCP.md)

## 9. MCP sunucusu

Uygulama aynı zamanda bir **Model Context Protocol** sunucusudur. Adres `/mcp` (Streamable HTTP,
oturumsuz). JWT zorunludur; araçlar token sahibinin adına ve yetkisiyle çalışır, yani üye sadece kendi
hayvan ve randevularını görür. Araçlar `Mcp/KlinikAraclari.cs` içindedir ve `RandevuServisi`'ni kullanır.

| Araç | Tür | Ne yapar |
|---|---|---|
| `veterinerleri_listele` | okuma | Veterinerler, uzmanlık filtresi, çalışma saatleri |
| `hizmetleri_listele` | okuma | Hizmetler, süre ve ücret |
| `bos_saatleri_getir` | okuma | Veteriner + hizmet + gün için boş saatler |
| `hayvanlarimi_listele` | okuma | Kullanıcının hayvanları |
| `asi_gecmisi` | okuma | Bir hayvanın aşı geçmişi ve sıradaki doz |
| `randevularimi_listele` | okuma | Kullanıcının randevuları (durum filtresi) |
| `randevu_olustur` | **yazma** | Randevu talebi oluşturur (sadece Admin ve Üye) |

### MCP Inspector ile test

```bash
dotnet run --project src/VeterinerKlinik.Web     # uygulama
npx @modelcontextprotocol/inspector              # ayrı terminalde
```

1. Üye hesabıyla `POST /api/hesap/token` çağrılıp token alınır.
2. Inspector'da **Add Servers → Add manually**: Transport `streamable-http`, URL `http://localhost:5xxx/mcp`.
3. Sunucunun **Settings → Custom Headers** kısmına `Authorization: Bearer <token>` eklenir, bağlanılır.
4. **Tools** sekmesinde 7 araç listelenir; `hayvanlarimi_listele` ve `randevu_olustur` çalıştırılır.

![MCP Inspector: randevu_olustur](docs/ekran-goruntuleri/15-mcp-inspector.png)

Denenen durumlar:

- Token olmadan `/mcp` isteği `401` döner.
- Başka üyenin hayvanı için `asi_gecmisi` "Hayvan bulunamadı." hatası verir.
- Veteriner token'ı ile `randevu_olustur` yetki hatası verir (veri yazan araç sadece Admin ve Üye için).
- Dolu bir saate `randevu_olustur` çağrılınca API'deki çakışma mesajı döner.

Aynı araç curl ile (JSON-RPC):

```bash
curl -X POST http://localhost:5xxx/mcp \
  -H "Authorization: Bearer <token>" \
  -H "Content-Type: application/json" -H "Accept: application/json, text/event-stream" \
  -d '{"jsonrpc":"2.0","id":3,"method":"tools/call","params":{"name":"randevu_olustur",
       "arguments":{"hayvanId":2,"veterinerId":2,"hizmetId":2,"tarih":"2026-12-19T10:30","aciklama":"Kuduz aşısı"}}}'
```

```text
event: message
data: {"result":{"content":[{"type":"text","text":"{\"id\":5,\"tarih\":\"2026-12-19T10:30:00\",
      \"bitis\":\"2026-12-19T10:45:00\",\"durum\":\"Bekliyor\",\"hayvanAdi\":\"Karabaş\",
      \"veterinerAdi\":\"Dr. Mehmet Kaya\",\"hizmetAdi\":\"Aşı Uygulaması\",\"ucret\":350.0, ...}"}]},
      "id":3,"jsonrpc":"2.0"}
```

## 10. Ekran görüntüleri

| | |
|---|---|
| **Ana sayfa**<br>![Ana sayfa](docs/ekran-goruntuleri/01-ana-sayfa.png) | **Hizmetler (yönetici)**<br>![Hizmetler](docs/ekran-goruntuleri/02-hizmetler.png) |
| **Üye: hayvanlarım**<br>![Hayvanlarım](docs/ekran-goruntuleri/03-hayvanlarim.png) | **İstemci tarafı doğrulama**<br>![Doğrulama](docs/ekran-goruntuleri/04-dogrulama.png) |
| **Randevu alma (boş saatler)**<br>![Randevu al](docs/ekran-goruntuleri/05-randevu-al.png) | **Üye: randevularım**<br>![Randevularım](docs/ekran-goruntuleri/06-randevularim.png) |
| **Veterinerler ve çalışma saatleri**<br>![Veterinerler](docs/ekran-goruntuleri/07-veterinerler.png) | **Randevu detayı: onay / red**<br>![Randevu detayı](docs/ekran-goruntuleri/08-randevu-detay-admin.png) |
| **Yönetim paneli**<br>![Yönetim paneli](docs/ekran-goruntuleri/09-admin-paneli.png) | **Veteriner: randevular**<br>![Veteriner randevuları](docs/ekran-goruntuleri/10-veteriner-randevular.png) |
| **Hayvan detayı ve aşı geçmişi**<br>![Hayvan detayı](docs/ekran-goruntuleri/11-hayvan-detay-asi.png) | **Muayene notu (tamamlanan randevu)**<br>![Muayene notu](docs/ekran-goruntuleri/13-muayene-notu.png) |
| **Başka üyenin hayvanını açma denemesi**<br>![Erişim engellendi](docs/ekran-goruntuleri/14-erisim-engellendi.png) | |

## 11. Proje yapısı

```text
src/VeterinerKlinik.Web/
├── Ayarlar/            KlinikAyarlari (çalışma saatleri), JwtAyarlari
├── Controllers/        MVC controller'ları (Hesap, Hizmetler, Veterinerler, Hayvanlar, AsiKayitlari, Randevular, Admin)
│   └── Api/            REST API controller'ları
├── Data/               DbContext, başlangıç verisi (VeriTohumu), Migrations
├── Dto/                API ve MCP'nin döndürdüğü DTO'lar
├── Mcp/                MCP araçları (KlinikAraclari)
├── Models/             Varlıklar (Hayvan, Randevu, ...) ve roller
├── Servisler/          RandevuServisi, RaporServisi, TokenServisi, AktifKullanici, Türkçe Identity hataları
├── ViewModels/         Form modelleri
└── Views/              Razor sayfaları (Bootstrap 5)
docs/                   Ekran görüntüleri, API/MCP dokümanı, veri modeli notları
```
