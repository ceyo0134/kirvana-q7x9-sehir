# Kirvana City

GTA tarzı, telefonda oynanan açık dünya oyunu (Unity 2019.4, Android).

**APK indir:** [Releases → KirvanaCity.apk](../../releases/latest/download/KirvanaCity.apk)

## Oyunda neler var
- 7x7 bloklu şehir: 4 şeritli yollar, kavşaklar, yaya geçitleri, kaldırımlar, gökdelenler, parklar (atlama rampaları), otoparklar, polis merkezi, hastane
- Arabaya bin/in, trafikteki arabaları çal (sürücü dışarı atılır)
- Gerçekçi süspansiyonlu araç fiziği, el freniyle drift, kırılan sokak lambaları ve koniler
- Trafik yapay zekâsı (şerit takibi, kavşakta dönüş, korna), kaldırımda yürüyen ve karşıya geçen yayalar
- 1–5 yıldız aranma seviyesi, polis kovalamacası, siren, arama alanı, YAKALANDIN / ÖLDÜN
- Görevler: Teslimat, Sokak Yarışı, Taksi, Polisten Kaçış; yerde para toplama
- Mini harita, hız göstergesi, para, can, saat; dokunmatik joystick ve butonlar
- Grafik ayarı (Düşük/Orta/Yüksek)

## Araçlar
Oyundaki markalar uydurmadır, araç logoları siyaha boyanmıştır. Modeller CC-BY 4.0 lisanslıdır
(ayrıntı ve sahipler için oyundaki **Menü → Emeği Geçenler**):

| Oyundaki ad | Kaynak model | Sahibi |
|---|---|---|
| Taurino Furia | Lamborghini Aventador | BlackCube |
| Corvallo Rosso | Ferrari 458 Italia | vicent091036 |
| Nisora Kaze GT | Nissan Skyline GTR r35 | Black Snow |
| Bavaro M-Spor | 2027 BMW M3 CS Handschalter | BMW'S Lost Proxy |
| Arrow Strale | McLaren 720s Spider | Mpgs Studios |
| Merk Kurier | 2005 Mercedes-Benz Sprinter | Res1n |
| Trafik araçları | Generic passenger car pack | Comrade1280 |
| Şehir Otobüsü | City Bus - rigged (RoAZ-5236) | Yo.Ri |
| Yol konisi | Yol Konisi | keremturkn |
| Yol dokusu | Road [Free] | VX-Designs |

Lisans: https://creativecommons.org/licenses/by/4.0/ — modeller sadeleştirildi, logoları karartıldı, yeniden adlandırıldı.

## Derleme
GitHub Actions (`.github/workflows/build-apk.yml`) Unity 2019.4.15f1 ile `KirvanaBuild.Android` metodunu çalıştırır.
Gerekli secret'lar: `UNITY_EMAIL`, `UNITY_PASSWORD` (ya da `UNITY_LICENSE`).
`tools/` klasöründe modelleri dönüştüren Python betikleri vardır.
