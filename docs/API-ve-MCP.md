# REST API ve MCP sunucusu

Uygulama `dotnet run --project src/VeterinerKlinik.Web` ile çalıştırılır; adres (`http://localhost:5xxx`) konsol çıktısında yazar.

## Giriş (JWT)

Tarayıcıda giriş yapılmışsa API çerezle de çalışır. Postman, curl ve MCP istemcileri için token alınır:

```http
POST /api/hesap/token
Content-Type: application/json

{ "email": "b231200011@sakarya.edu.tr", "sifre": "sau" }
```

```json
{ "token": "eyJhbGciOi...", "bitis": "2026-12-15T04:00:00Z", "adSoyad": "Sistem Yöneticisi", "roller": ["Admin"] }
```

Sonraki isteklerde başlık: `Authorization: Bearer <token>`. Yanlış şifre `401` döner.

## Uçlar

| Metot | Adres | Yetki | Açıklama |
|---|---|---|---|
| GET | `/api/veterinerler?uzmanlik=&ara=&gun=Monday` | herkes | Veterinerler ve çalışma saatleri (LINQ filtreleri) |
| GET | `/api/veterinerler/{id}` | herkes | Tek veteriner, yoksa `404` |
| GET | `/api/veterinerler/uygun?hizmetId=1&tarih=2026-12-15T10:30` | herkes | O saatte boş olan hekimler |
| GET | `/api/veterinerler/{id}/bos-saatler?hizmetId=1&gun=2026-12-15` | herkes | Boş başlangıç saatleri |
| GET | `/api/hizmetler?enFazlaUcret=500&enFazlaSure=30&sirala=ucret` | herkes | Hizmetler |
| GET | `/api/hizmetler/ciro?baslangic=2026-12-01&bitis=2026-12-31` | Admin | Hizmete göre ciro (tamamlanan randevular) |
| GET | `/api/hayvanlar?tur=kedi` | giriş | Üye kendi hayvanlarını, personel hepsini görür |
| GET | `/api/hayvanlar/{id}/asilar` | giriş | Aşı geçmişi + sıradaki doz; başkasının hayvanı `403` |
| GET | `/api/randevular?durum=Bekliyor&baslangic=&bitis=&veterinerId=` | giriş | Randevular |
| POST | `/api/randevular` | Admin, Üye | Randevu talebi, başarılıysa `201` |
| POST | `/api/randevular/{id}/onayla` · `/reddet` | Admin, randevunun veterineri | Onay / red |

Durum kodları: `200` başarılı, `201` oluşturuldu, `400` doğrulama ya da kural hatası (çakışma, kapalı saat),
`401` giriş yok, `403` yetki yok, `404` kayıt yok. Hata gövdesi `ProblemDetails` biçimindedir.

Örnek randevu isteği:

```http
POST /api/randevular
Authorization: Bearer <üye token'ı>
Content-Type: application/json

{ "hayvanId": 1, "veterinerId": 1, "hizmetId": 1, "tarih": "2026-12-15T10:30", "aciklama": "Kontrol" }
```

```json
HTTP/1.1 201 Created
Location: /api/randevular/1

{ "id": 1, "tarih": "2026-12-15T10:30:00", "bitis": "2026-12-15T11:00:00", "durum": "Bekliyor",
  "hayvanId": 1, "hayvanAdi": "Pamuk", "veterinerId": 1, "veterinerAdi": "Dr. Ayşe Yılmaz",
  "hizmetId": 1, "hizmetAdi": "Genel Muayene", "ucret": 500.0, "aciklama": "Kontrol", "muayeneNotu": null }
```

Aynı saate ikinci istek: `400 { "title": "Veterinerin 10:30-11:00 arasında başka bir randevusu var." }`

## MCP sunucusu

Adres: `/mcp` (Streamable HTTP). JWT zorunludur, araçlar token sahibinin adına çalışır.

| Araç | Ne yapar |
|---|---|
| `veterinerleri_listele` | Veterinerler, uzmanlık filtresi |
| `hizmetleri_listele` | Hizmetler, süre ve ücret |
| `bos_saatleri_getir` | Veteriner + hizmet + gün için boş saatler |
| `hayvanlarimi_listele` | Kullanıcının hayvanları |
| `asi_gecmisi` | Bir hayvanın aşı geçmişi ve sıradaki doz |
| `randevularimi_listele` | Kullanıcının randevuları (durum filtresi) |
| `randevu_olustur` | Randevu talebi oluşturur (veri yazan araç, sadece Admin ve Üye) |

### MCP Inspector ile test

```bash
npx @modelcontextprotocol/inspector
```

1. **Add Servers → Add manually**: Transport `streamable-http`, URL `http://localhost:5xxx/mcp`
2. Sunucunun **Settings → Custom Headers** kısmına `Authorization: Bearer <token>` (üye hesabıyla alınan token)
3. Bağlan → **Tools** sekmesinde 7 araç listelenir, `hayvanlarimi_listele` ve `randevu_olustur` çalıştırılır.

Başka üyenin hayvanı için `asi_gecmisi` çağrılırsa araç "Hayvan bulunamadı." hatası döner;
veteriner token'ı ile `randevu_olustur` yetki hatası verir.
