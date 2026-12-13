using UnityEngine;

namespace Kirvana
{
    /// <summary>
    /// ZipMarket: telefona yuklenen uygulamalar. Bazilari normal (hesap makinesi, not defteri, zar, kronometre, hava durumu),
    /// bazilari dolandirici: "paranı katlarız" der, Cenox gonderirsen para gider, uygulama bir daha acilmaz ("Bağlantı hatası").
    /// Ekran kilitlenmez; amac oyuncuya gercek hayatta bu tuzaklara dusmemeyi ogretmek.
    /// </summary>
    public static class ZipMarket
    {
        public class App
        {
            public string id, name, glyph, desc;
            public Color color;
            public float stars;
            public bool scam;
            public int ask;        // dolandiricinin istedigi tutar
            public string pitch;   // dolandiricinin vaadi
        }

        public static readonly App[] Apps =
        {
            new App { id = "hesap", name = "Hesap Makinesi", glyph = "±", desc = "Toplama, çıkarma, çarpma, bölme.", color = new Color(0.3f, 0.32f, 0.38f), stars = 4.6f },
            new App { id = "not", name = "Not Defteri", glyph = "✎", desc = "Kısa notlarını kaydet.", color = new Color(0.95f, 0.75f, 0.2f), stars = 4.5f },
            new App { id = "zar", name = "Zar At", glyph = "⚄", desc = "Arkadaşlarınla zar at.", color = new Color(0.2f, 0.6f, 0.4f), stars = 4.2f },
            new App { id = "krono", name = "Kronometre", glyph = "◷", desc = "Tur zamanı ölç.", color = new Color(0.25f, 0.45f, 0.85f), stars = 4.4f },
            new App { id = "hava", name = "Hava Durumu", glyph = "☀", desc = "Şehrin havası ve saati.", color = new Color(0.2f, 0.65f, 0.95f), stars = 4.3f },
            new App { id = "katla", name = "Cenox Katlayıcı PRO", glyph = "×2", desc = "Gönder, 2 katını anında geri al! %100 garantili.", color = new Color(0.1f, 0.75f, 0.35f), stars = 4.9f, scam = true, ask = 10000, pitch = "Bize 10.000 Cenox gönder, 1 dakika içinde 20.000 Cenox hesabına geri yatırılsın! Bugüne kadar 50.000 kişi kazandı!" },
            new App { id = "hile", name = "Bedava Süper Araba", glyph = "★", desc = "Tüm arabaları aç! Gizli hile, kimse bilmiyor.", color = new Color(0.9f, 0.2f, 0.3f), stars = 4.8f, scam = true, ask = 5000, pitch = "Sadece 5.000 Cenox kurulum ücreti öde, oyundaki tüm süper arabalar garajına gelsin!" },
            new App { id = "piyango", name = "ZıpŞans Piyango", glyph = "₵", desc = "TEBRİKLER! 1.000.000 Cenox kazandın!", color = new Color(0.95f, 0.6f, 0.1f), stars = 4.7f, scam = true, ask = 7500, pitch = "1.000.000 Cenox ödülünü almak için önce 7.500 Cenox vergi ve işlem ücreti gönder." },
        };

        public static bool Installed(string id) { return PlayerPrefs.GetInt("app_" + id, 0) == 1; }
        public static void Install(string id) { PlayerPrefs.SetInt("app_" + id, 1); PlayerPrefs.Save(); }
        public static void Uninstall(string id) { PlayerPrefs.DeleteKey("app_" + id); PlayerPrefs.Save(); }
        static bool Dead(string id) { return PlayerPrefs.GetInt("app_" + id + "_olu", 0) == 1; }

        static string calc = "0", calcOp = ""; static double calcAcc; static bool calcNew = true;
        static float diceT; static int dice1 = 1, dice2 = 1;
        static float kronoStart = -1f, kronoStop; static System.Collections.Generic.List<float> laps = new System.Collections.Generic.List<float>();
        static string scamWait = ""; static float scamT;

        public static void Draw(Hud h, Game g, App ap, Rect r)
        {
            float S = h.Sc;
            float x = r.x, y = r.y, w = r.width;
            if (ap.scam && Dead(ap.id))
            {
                // dolandirici: para alindi, uygulama artik acilmiyor
                h.UiBox(new Rect(x, y + 40 * S, w, 220 * S), new Color(0.15f, 0.05f, 0.05f, 0.95f));
                h.UiCenter(new Rect(x, y + 60 * S, w, 60 * S), "⚠", 50, new Color(1f, 0.4f, 0.3f));
                h.UiCenter(new Rect(x, y + 130 * S, w, 40 * S), "Bağlantı hatası", 26, Color.white);
                h.UiCenter(new Rect(x, y + 175 * S, w, 60 * S), "Sunucuya ulaşılamıyor. Lütfen daha sonra tekrar deneyin. (Hata kodu: 0x0BYE)", 15, new Color(1, 1, 1, 0.6f));
                return;
            }
            switch (ap.id)
            {
                case "hesap": Calc(h, x, y, w, r, S); break;
                case "not":
                    {
                        string n = PlayerPrefs.GetString("not_defteri", "");
                        string nn = GUI.TextArea(new Rect(x, y, w, r.height - 20 * S), n, 2000, new GUIStyle(GUI.skin.textArea) { fontSize = (int)(19 * S), wordWrap = true });
                        if (nn != n) PlayerPrefs.SetString("not_defteri", nn);
                        break;
                    }
                case "zar":
                    {
                        if (diceT > 0f) { diceT -= Time.unscaledDeltaTime; dice1 = Random.Range(1, 7); dice2 = Random.Range(1, 7); }
                        float ds = Mathf.Min(w * 0.4f, 200 * S);
                        h.UiBox(new Rect(x + w * 0.25f - ds / 2, y + 30 * S, ds, ds), Color.white);
                        h.UiBox(new Rect(x + w * 0.75f - ds / 2, y + 30 * S, ds, ds), Color.white);
                        h.UiCenter(new Rect(x + w * 0.25f - ds / 2, y + 30 * S, ds, ds), dice1.ToString(), 70, Color.black);
                        h.UiCenter(new Rect(x + w * 0.75f - ds / 2, y + 30 * S, ds, ds), dice2.ToString(), 70, Color.black);
                        h.UiCenter(new Rect(x, y + 50 * S + ds, w, 40 * S), diceT > 0f ? "..." : "Toplam: " + (dice1 + dice2), 24, Color.white);
                        if (h.UiBtn(new Rect(x, y + 110 * S + ds, w, 70 * S), "ZAR AT", 24)) diceT = 0.8f;
                        break;
                    }
                case "krono":
                    {
                        bool run = kronoStart >= 0f;
                        float t = run ? Time.unscaledTime - kronoStart : kronoStop;
                        h.UiCenter(new Rect(x, y + 20 * S, w, 90 * S), ((int)(t / 60)).ToString("00") + ":" + (t % 60f).ToString("00.00"), 56, Color.white);
                        float bw = (w - 10 * S) / 2f;
                        if (h.UiBtn(new Rect(x, y + 130 * S, bw, 70 * S), run ? "DURDUR" : "BAŞLAT", 22)) { if (run) { kronoStop = t; kronoStart = -1f; } else kronoStart = Time.unscaledTime - kronoStop; }
                        if (h.UiBtn(new Rect(x + bw + 10 * S, y + 130 * S, bw, 70 * S), run ? "TUR" : "SIFIRLA", 22)) { if (run) laps.Insert(0, t); else { kronoStop = 0f; laps.Clear(); } }
                        for (int i = 0; i < laps.Count && i < 8; i++)
                            h.UiText(new Rect(x, y + 220 * S + i * 34 * S, w, 32 * S), "Tur " + (laps.Count - i) + ":  " + ((int)(laps[i] / 60)).ToString("00") + ":" + (laps[i] % 60f).ToString("00.00"), 18, Color.white);
                        break;
                    }
                case "hava":
                    {
                        h.UiCenter(new Rect(x, y + 10 * S, w, 80 * S), Hud.PhoneTime(), 60, Color.white);
                        h.UiCenter(new Rect(x, y + 100 * S, w, 50 * S), Game.I != null ? Game.I.WeatherText() : "", 26, new Color(1f, 0.85f, 0.4f));
                        h.UiText(new Rect(x, y + 170 * S, w, 80 * S), "Ceyo City · ZıpHat Hava Servisi", 15, new Color(1, 1, 1, 0.6f));
                        break;
                    }
                default: Scam(h, g, ap, x, y, w, S); break;
            }
        }

        static void Scam(Hud h, Game g, App ap, float x, float y, float w, float S)
        {
            h.UiBox(new Rect(x, y, w, 120 * S), new Color(ap.color.r, ap.color.g, ap.color.b, 0.35f));
            h.UiText(new Rect(x + 12 * S, y + 8 * S, w - 24 * S, 110 * S), ap.pitch, 18, Color.white, true);
            y += 130 * S;
            h.UiText(new Rect(x, y, w, 60 * S), "★★★★★  \"Gerçekten çalışıyor, 3 kere denedim!\" - zengin_adam_99", 14, new Color(1, 1, 1, 0.7f));
            y += 64 * S;
            if (scamWait == ap.id)
            {
                scamT -= Time.unscaledDeltaTime;
                h.UiCenter(new Rect(x, y, w, 60 * S), "Ödemen işleniyor... lütfen bekle", 20, new Color(1f, 0.85f, 0.4f));
                if (scamT <= 0f)
                {
                    PlayerPrefs.SetInt("app_" + ap.id + "_olu", 1);
                    PlayerPrefs.Save();
                    scamWait = "";
                }
                return;
            }
            if (h.UiBtn(new Rect(x, y, w, 80 * S), Util.Money(ap.ask) + " GÖNDER", 22))
            {
                if (g.money < ap.ask) { h.UiMsg(Loc.T("Cebinde o kadar Cenox yok.")); return; }
                g.money -= ap.ask;
                if (Account.I != null) Account.I.MarkDirty();
                scamWait = ap.id; scamT = 4f;
            }
        }

        static void Calc(Hud h, float x, float y, float w, Rect r, float S)
        {
            h.UiBox(new Rect(x, y, w, 80 * S), new Color(0, 0, 0, 0.4f));
            h.UiCenter(new Rect(x, y, w - 20 * S, 80 * S), calc, 40, Color.white);
            y += 90 * S;
            string[] keys = { "7", "8", "9", "÷", "4", "5", "6", "×", "1", "2", "3", "−", "C", "0", "=", "+" };
            float kw = (w - 30 * S) / 4f, kh = Mathf.Min(kw * 0.8f, (r.yMax - y - 20 * S) / 4f - 10 * S);
            for (int i = 0; i < 16; i++)
            {
                Rect kr = new Rect(x + (i % 4) * (kw + 10 * S), y + (i / 4) * (kh + 10 * S), kw, kh);
                if (!h.UiBtn(kr, keys[i], 28)) continue;
                string k = keys[i];
                if (char.IsDigit(k[0])) { if (calcNew || calc == "0") calc = k; else if (calc.Length < 12) calc += k; calcNew = false; }
                else if (k == "C") { calc = "0"; calcAcc = 0; calcOp = ""; calcNew = true; }
                else
                {
                    double v; double.TryParse(calc, out v);
                    if (calcOp == "") calcAcc = v;
                    else if (!calcNew)
                    {
                        if (calcOp == "+") calcAcc += v; else if (calcOp == "−") calcAcc -= v; else if (calcOp == "×") calcAcc *= v;
                        else if (calcOp == "÷") calcAcc = v == 0 ? 0 : calcAcc / v;
                    }
                    calc = System.Math.Round(calcAcc, 6).ToString();
                    calcOp = k == "=" ? "" : k;
                    calcNew = true;
                }
            }
        }
    }
}
