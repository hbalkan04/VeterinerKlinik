# Veri Modeli
- Sahip: Id, AdSoyad, Telefon, Email
- Hayvan: Id, Ad, Tur, Irk, DogumTarihi, Kilo, SahipId
- Veteriner: Id, AdSoyad, Uzmanlik
- Hizmet: Id, Ad, SureDakika, Ucret
- AsiKaydi: Id, HayvanId, AsiAdi, YapilmaTarihi, SonrakiDozTarihi
- Randevu: Id, HayvanId, VeterinerId, HizmetId, Tarih, Aciklama, MuayeneNotu, Durum

İlişkiler:
- Sahip 1 - N Hayvan
- Hayvan 1 - N AsiKaydi
- Hayvan 1 - N Randevu
- Veteriner 1 - N Randevu
- Hizmet 1 - N Randevu
