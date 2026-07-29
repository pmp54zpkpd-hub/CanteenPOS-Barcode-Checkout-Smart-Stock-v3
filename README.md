# KantinOtomasyon

Kantin / bakkaliye için barkodlu POS, stok ve alış takip otomasyonu.

## Özellikler

- Barkod ile satış (PC + telefon kamerası)
- Mal kabul, tedarikçi ve alış fiyat geçmişi
- Parti bazlı stok (FIFO / SKT)
- Reçeteli ürün (tost vb.) — hammadde düşümü
- Günlük ciro / kazanç özeti (tarih seçimli)
- Nakit / kart ödeme

## Teknoloji

ASP.NET Core (API + MVC), EF Core, SQLite, Bootstrap, JavaScript, YARP

## Çalıştırma

1. `Baslat.bat` (veya masaüstündeki **Kantin Baslat**)
2. Tarayıcı: http://localhost:5011/Pos
3. Durdurmak için: `Durdur.bat`

> Yerel veritabanı (`*.db`) ve HTTPS sertifikası Git’e eklenmez.
