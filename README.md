# Ceyo City

GTA tarzı, telefonda oynanan açık dünya oyunu (Unity 2019.4, Android).

**Geliştirici:** ceyo0134

**APK indir:** [Releases → CeyoCity.apk](../../releases/latest/download/CeyoCity.apk)

## Hikâye
Ceyo yıllar sonra şehre döner, cebinde 500 lira ve eski dostu Baran'ın garajı vardır.
Selin, Kemal Reis ve Komiser Demir'le yolları kesişir; 8 bağlantılı görevle şehrin hâkimi olur:

1. Yeni Başlangıç: borçlunun Kasırga'sını otoparktan al, polisten kurtul
2. Paket: kuryeyle buluş, 2 yıldızla kaç, paketi teslim et
3. Borç Tahsilatı: ilk silah, Liman Çetesi'yle çatışma, para çantası
4. Hırsız: çalıntı Fiamma'yı kovala, durdur, geri getir
5. Gece Yarışı: Tolga ve ekibiyle 10 kontrol noktalı sokak yarışı
6. Zırhlı Minibüs: minibüsü bul, durdur, 3 yıldızla kaç, depoya teslim et
7. Pusu: Komiser Demir'in uyarısı, 5 kişilik tuzaktan sağ çık
8. Son Hesap: malikane baskını, kaçan Kemal Reis'i durdur

## Oyunda neler var
- Para sistemi: başta sıradan bir sedanla başlarsın, süper arabalar pahalıdır ($90.000 – $250.000)
- Galeri (araba al / çağır), Tamirci (tamir + boya = aranma silinir), Silahçı (tabanca, mermi, çelik yelek), Hurdacı (araba sat)
- Yan görevler: Teslimat, Sokak Yarışı, Taksi, Polisten Kaçış; dublör atlayışı ve drift parası
- Büyük harita: mini haritaya dokun, lejant, haritaya dokunarak GPS hedefi
- Araç kontrolleri: ◀ ▶ yön tuşları, GAZ, FREN/geri, EL FRENİ, NİTRO, KORNA
- Yaya: joystick, KOŞ, ZIPLA, VUR, ATEŞ (otomatik nişan)
- 1–5 yıldız polis: araçla kovalama, 3+ yıldızda ateş, yaya polisler, kelepçe
- Araçlar hasar alır, duman çıkarır ve patlar
- Animasyonlu insan modelleri (yürüme, koşma, yumruk, ateş, ölme)

## Varlıklar
- İnsan modelleri: Quaternius "Ultimate Modular Men/Women" (CC0)
- `g_*` araçları: proje sahibinin eklediği modeller (logolar karartıldı, isimler değiştirildi)
- Diğer araçlar CC-BY 4.0 lisanslıdır; oyundaki markalar uydurmadır, logolar siyaha boyanmıştır:

| Oyundaki ad | Kaynak model | Sahibi |
|---|---|---|
| Taurino Furia | Lamborghini Aventador | BlackCube |
| Corvallo Rosso | Ferrari 458 Italia | vicent091036 |
| Nisora Kaze GT | Nissan Skyline GTR r35 | Black Snow |
| Bavaro M-Spor | BMW M3 (G80) | Sketchfab, CC Attribution (BMW logoları siyaha boyandı) |
| Arrow Strale | McLaren 720s Spider | Mpgs Studios |
| Ulak Van | 2005 Mercedes-Benz Sprinter | Res1n |
| Trafik araçları | Generic passenger car pack | Comrade1280 |
| Şehir Otobüsü | City Bus - rigged (RoAZ-5236) | Yo.Ri |
| Yol konisi | Yol Konisi | keremturkn |
| Yol dokusu | Road [Free] | VX-Designs |

Lisans: https://creativecommons.org/licenses/by/4.0/ — modeller sadeleştirildi, logoları karartıldı, yeniden adlandırıldı.

## Derleme
GitHub Actions (`.github/workflows/build-apk.yml`) Unity 2019.4.15f1 ile `KirvanaBuild.Android` metodunu çalıştırır.
Gerekli secret'lar: `UNITY_EMAIL`, `UNITY_PASSWORD` (ya da `UNITY_LICENSE`).
`tools/` klasöründe modelleri dönüştüren Python betikleri vardır.
