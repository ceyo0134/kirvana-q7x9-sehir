using System.Collections.Generic;
using UnityEngine;

namespace Kirvana
{
    /// <summary>Telefon > Yenilikler: 90 yeni ozelligin acma/kapama dugmeleri, GPS'leri ve etkinlikleri.</summary>
    public partial class Hud
    {
        public static int yTab;
        Vector2 yScroll;
        float yContentH = 2000f;

        void YeniPage(Game g, float x, float y, float w, Rect a)
        {
            string[] tabs = { "MEKANİK", "HARİTA", "ONLINE" };
            float tw = w / 3f;
            for (int i = 0; i < 3; i++)
            {
                Rect tr = new Rect(x + i * tw + 2 * S, y, tw - 4 * S, 40 * S);
                if (yTab == i) RoundBox(new Rect(tr.x - 2 * S, tr.y - 2 * S, tr.width + 4 * S, tr.height + 4 * S), new Color(0.2f, 0.75f, 0.9f));
                if (Btn(tr, tabs[i], St(sBtn, 14))) { yTab = i; yScroll = Vector2.zero; }
            }
            y += 48 * S;
            Rect view = new Rect(x, y, w, Bottom(a) - y);
            float cw = w - 20 * S;
            Rect content = new Rect(0, 0, cw, yContentH);
            yScroll = DragScroll(view, yScroll, content);
            float cy = 0f;
            if (yTab == 0) YMech(g, cw, ref cy);
            else if (yTab == 1) YMap(g, cw, ref cy);
            else YOnline(g, cw, ref cy);
            GUI.EndScrollView();
            yContentH = cy + 20 * S;
        }

        // satir: baslik + aciklama + sagda en fazla 2 dugme
        bool YRow(ref float cy, float cw, string title, string desc, string b1, string b2, out bool p2, bool? on = null)
        {
            float h = 66 * S;
            Rect row = new Rect(0, cy, cw, h - 6 * S);
            RoundBox(row, on.HasValue ? (on.Value ? new Color(0.3f, 0.9f, 0.5f, 0.16f) : new Color(1, 1, 1, 0.05f)) : new Color(0.3f, 0.6f, 1f, 0.1f));
            float bw = 110 * S;
            int nb = (b1 != null ? 1 : 0) + (b2 != null ? 1 : 0);
            float tx = cw - nb * (bw + 6 * S) - 8 * S;
            Shadow(new Rect(row.x + 10 * S, row.y + 2 * S, tx - 10 * S, 28 * S), title, St(sLeft, 16, -1, -1, 0), on.HasValue && on.Value ? new Color(0.6f, 1f, 0.7f) : Color.white);
            Shadow(new Rect(row.x + 10 * S, row.y + 28 * S, tx - 10 * S, 30 * S), desc, St(sLeft, 12, -1, (int)FontStyle.Normal, 1), new Color(1, 1, 1, 0.65f));
            bool p1 = false; p2 = false;
            float bx = cw - 8 * S;
            if (b2 != null) { bx -= bw; p2 = Btn(new Rect(bx, row.y + 8 * S, bw, h - 22 * S), b2, St(sBtn, 13)); bx -= 6 * S; }
            if (b1 != null) { bx -= bw; p1 = Btn(new Rect(bx, row.y + 8 * S, bw, h - 22 * S), b1, St(sBtn, 13)); }
            cy += h;
            return p1;
        }
        bool YRow(ref float cy, float cw, string title, string desc, string b1) { bool p2; return YRow(ref cy, cw, title, desc, b1, null, out p2); }
        void YToggle(ref float cy, float cw, string title, string desc, string key, bool def)
        {
            bool on = Yeni.Flag(key, def);
            bool p2;
            if (YRow(ref cy, cw, title, desc, on ? "AÇIK" : "KAPALI", null, out p2, on)) Yeni.Toggle(key, def);
        }
        void YHead(ref float cy, float cw, string t)
        {
            Shadow(new Rect(4 * S, cy + 6 * S, cw, 30 * S), t, St(sLeft, 18), new Color(1f, 0.75f, 0.35f));
            cy += 38 * S;
        }

        // ---------------------------------------------------------------- MEKANIK
        void YMech(Game g, float cw, ref float cy)
        {
            YeniMekanik m = YeniMekanik.I;
            if (m == null) return;
            string[] N = YeniMekanik.Names;
            bool p2;
            YHead(ref cy, cw, "Sürüş");
            if (YRow(ref cy, cw, "1. " + N[0], Loc.T("Yakıt:") + " %" + Mathf.RoundToInt(m.fuel * 100f) + " · " + Loc.T("biterse gaz çalışmaz; benzinlikte dolar"), Yeni.Flag("yakit", false) ? "AÇIK" : "KAPALI", "ÇAĞIR 400", out p2, Yeni.Flag("yakit", false))) Yeni.Toggle("yakit", false);
            if (p2) m.Refuel(true);
            if (YRow(ref cy, cw, "2. " + N[1], m.cruise ? Loc.T("Açık:") + " " + Mathf.RoundToInt(m.cruiseKmh) + " km/s · " + Loc.T("frene basınca kapanır") : Loc.T("Arabadayken o anki hızı sabitler"), m.cruise ? "KAPAT" : "SABİTLE")) m.ToggleCruise();
            if (YRow(ref cy, cw, "3. " + N[2], m.limitKmh > 0 ? Loc.T("Sınır:") + " " + m.limitKmh + " km/s" : Loc.T("Kapalı (dokun: 50/90/120/160)"), "DEĞİŞTİR")) m.CycleLimit();
            YToggle(ref cy, cw, "4. " + N[3], "Dururken gaz + frene 1 sn bas, freni bırak: hızlı kalkış", "kalkis", true);
            YRow(ref cy, cw, "5. " + N[4], Loc.T("Toplam:") + " " + ((YeniMekanik.Odo + 0f) / 1000f).ToString("0.0") + " km · " + Loc.T("Bu yolculuk:") + " " + (m.odoTrip / 1000f).ToString("0.0") + " km", null);
            YToggle(ref cy, cw, "6. " + N[5], "Trafiğin çok yakınından hızla geç: Cenox + kombo", "yakin_gecis", true);
            YToggle(ref cy, cw, "7. " + N[6], "Ters şeritte 3 sn kalınca bonus", "ters_yon", true);
            YToggle(ref cy, cw, "8. " + N[7], "Arka arkaya driftler çarpan verir (drift pistinde daha fazla)", "drift_zincir", true);
            YToggle(ref cy, cw, "9. " + N[8], Loc.T("En iyi:") + " " + (PlayerPrefs.GetFloat("y_best0100", 99f) < 90f ? PlayerPrefs.GetFloat("y_best0100").ToString("0.00") + " sn" : "-") + (m.last0_100 != "" ? " · " + Loc.T("son") + " " + m.last0_100 : ""), "olcer", true);
            YRow(ref cy, cw, "10. " + N[9], Loc.T("En iyi:") + " " + (PlayerPrefs.GetFloat("y_bestq", 99f) < 90f ? PlayerPrefs.GetFloat("y_bestq").ToString("0.00") + " sn" : "-") + (m.lastQuarter != "" ? " · " + Loc.T("son") + " " + m.lastQuarter : ""), null);
            Vehicle cv = Yeni.Car;
            YRow(ref cy, cw, "11. " + N[10], cv != null && cv.def != null ? cv.def.name + ": " + Mathf.RoundToInt(PlayerPrefs.GetFloat("y_top_" + cv.def.model, 0f)) + " km/s" : Loc.T("Arabaya binince o arabanın rekoru görünür"), null);
            YToggle(ref cy, cw, "12. " + N[11], "Geri giderken arkada engel varsa bip sesi", "park", true);
            if (YRow(ref cy, cw, "13. " + N[12], "4 sn yavaş zaman (sadece offline, 25 sn bekleme)", "BAŞLAT")) { m.SlowMo(); g.SetState(GameState.Playing); }
            if (YRow(ref cy, cw, "14. " + N[13], "Arabayı havaya zıplat (sadece offline)", "ZIPLAT")) { m.Hop(); g.SetState(GameState.Playing); }
            YToggle(ref cy, cw, "15. " + N[14], Loc.T("Uzun süre son hızda motor ısınır, güç düşer") + (Yeni.Flag("isinma", false) ? " · %" + Mathf.RoundToInt(m.heat * 100f) : ""), "isinma", false);
            if (YRow(ref cy, cw, "16. " + N[15], "Devrilen arabayı tekerlerinin üstüne koy", "DÜZELT")) { m.Flip(); g.SetState(GameState.Playing); }
            YHead(ref cy, cw, "Görevler ve ödüller");
            int[] dg = YeniMekanik.DailyToday();
            string ds = "";
            foreach (int i in dg) ds += (YeniMekanik.DailyDone(i) ? "✓ " : "· ") + Loc.T(YeniMekanik.DailyNames[i]) + (YeniMekanik.DailyDone(i) ? "" : " (" + DailyProgText(i) + ")") + "\n";
            YToggle(ref cy, cw, "17. " + N[16], ds.TrimEnd('\n').Replace("\n", "  "), "gunluk", true);
            YToggle(ref cy, cw, "18. " + N[17], "Her 1 dakika kazasız sürüşte artan ödül", "temiz", true);
            YToggle(ref cy, cw, "19. " + N[18], "Ekranda yakıt, ısı, yolculuk ve hasar kutusu", "panel", false);
            YToggle(ref cy, cw, "20. " + N[19], "Gazı bırakınca egzozdan alev ve patlama", "egzoz", true);
            YToggle(ref cy, cw, "21. " + N[20], "Her 10 dakika oyunda: seviyene göre maaş", "maas", true);
            bool ins = PlayerPrefs.GetInt("y_sigorta", 0) == 1;
            if (YRow(ref cy, cw, "22. " + N[21], ins ? Loc.T("Sigortalısın: araban patlarsa 3.000 geri") : Loc.T("5.000 Cenox, bir kez öde"), ins ? null : "SATIN AL", null, out p2, ins)) m.BuyInsurance();
            YToggle(ref cy, cw, "23. " + N[22], "Gece her 1 km için +20 XP", "gece_xp", true);
            YToggle(ref cy, cw, "24. " + N[23], "150 km/s üstünde her 10 sn ödül", "hiz_tutkun", true);
            YToggle(ref cy, cw, "25. " + N[24], "Aranırken kaçmayı başarınca yıldız başına 1.000", "kacis", true);
            YHead(ref cy, cw, "Kamera ve diğer");
            YToggle(ref cy, cw, "26. " + N[25], "Çok hızlıyken hafif sarsıntı", "sarsinti", false);
            if (YRow(ref cy, cw, "27. " + N[26], "8 sn arabanın etrafında dönen kamera", "İZLE")) { g.SetState(GameState.Playing); m.Cinematic(); }
            YToggle(ref cy, cw, "28. " + N[27], "Her 50 km'de motor biraz tamir edilir", "yol_yardim", true);
            YRow(ref cy, cw, "29. " + N[28], Loc.T("Yakın geçiş") + " " + YeniMekanik.Stat("yakin") + " · " + Loc.T("Ters yön") + " " + YeniMekanik.Stat("ters") + " · " + Loc.T("Halka") + " " + YeniMekanik.Stat("halka") + " · " + Loc.T("Kaçış") + " " + YeniMekanik.Stat("kacis") + " · " + Loc.T("Temiz dk") + " " + YeniMekanik.Stat("temiz"), null);
            YToggle(ref cy, cw, "30. " + N[29], "Yağmurda yakın geçiş ve drift zinciri ödülü 2 kat", "yagmur", true);
        }

        static string DailyProgText(int i)
        {
            float p = YeniMekanik.DailyProg(i), goal = YeniMekanik.DailyGoalOf(i);
            if (i == 0) return (p / 1000f).ToString("0.0") + "/" + (goal / 1000f).ToString("0") + " km";
            return Mathf.FloorToInt(p) + "/" + Mathf.RoundToInt(goal);
        }

        // ---------------------------------------------------------------- HARITA
        void YMap(Game g, float cw, ref float cy)
        {
            YeniHarita h = YeniHarita.I;
            if (h == null) return;
            if (!h.built) { Shadow(new Rect(0, cy, cw, 60 * S), "Harita yerleri oyuna girince kurulur.", St(sLeft, 16, -1, -1, 1), Color.white); cy += 60 * S; return; }
            string[] N = YeniHarita.Names;
            bool p2;
            YeniHarita.K[] kinds = { YeniHarita.K.Benzin, YeniHarita.K.Kamera, YeniHarita.K.Teras, YeniHarita.K.Rampa, YeniHarita.K.Jeton, YeniHarita.K.Drift, YeniHarita.K.Anit, YeniHarita.K.Turbin, YeniHarita.K.Fener, YeniHarita.K.Heli, YeniHarita.K.Kamp, YeniHarita.K.Durak, YeniHarita.K.Simit, YeniHarita.K.Halka, YeniHarita.K.Sprint, YeniHarita.K.OrtHiz, YeniHarita.K.Zula, YeniHarita.K.Voleybol, YeniHarita.K.Dolap, YeniHarita.K.Kule, YeniHarita.K.Pano, YeniHarita.K.Piknik, YeniHarita.K.Harf, YeniHarita.K.Ucak };
            string[] desc = {
                "Yakıt + nitro doldur (150)", "Önünden hızlı geç: hız rekoru + ödül", "Manzara izle, sinematik kamera", "Atlayış rampaları", "",
                "İçinde drift zinciri ödülü artar", "Şehrin altın anıtı", "Dönen rüzgar türbinleri", "Sahilde dönen ışıklı fener", "Büyük H işaretli pist",
                "Ateşin başında dinlen: can dolar", "Otobüsle başka durağa git (50)", "Simit al: can +40", "Havadan halkanın içinden geç: 800", "",
                "Giriş ve çıkış kamerası arası ortalama hızın", "", "Kumsalda voleybol sahası", "Lunaparkın dönen dolabı", "Kırmızı ışığı yanıp sönen kule",
                "Renkli reklam panoları", "Masa + şemsiye: dinlen", "Tepede dev CEYO yazısı", "Düşmüş uçağın parçaları" };
            YHead(ref cy, cw, Loc.T("Keşif:") + " " + h.VisitedCount + "/" + h.VisitableCount + " · " + Loc.T("Jeton:") + " " + h.Coins + "/20");
            for (int i = 0; i < kinds.Length; i++)
            {
                List<YeniHarita.Poi> l = h.Of(kinds[i]);
                string d = desc[i];
                if (kinds[i] == YeniHarita.K.Jeton) d = Loc.T("Toplanan:") + " " + h.Coins + "/20 · " + Loc.T("hepsi = 50.000");
                if (kinds[i] == YeniHarita.K.Sprint)
                {
                    d = "";
                    for (int s = 0; s < l.Count; s++) { float b = PlayerPrefs.GetFloat("y_sprint_" + s, 9999f); d += (s + 1) + ": " + (b < 9000f ? b.ToString("0.0") + " sn  " : "-  "); }
                    d = Loc.T("Başlangıç bayrağına arabayla gel. Rekorlar:") + " " + d;
                }
                if (kinds[i] == YeniHarita.K.Zula) d = PlayerPrefs.GetInt("y_zula_gun", 0) == YeniMekanik.DayKey ? Loc.T("Bugünkü zula açıldı, yarın tekrar") : Loc.T("Her gün başka bir sandıkta para var");
                if (kinds[i] == YeniHarita.K.OrtHiz && PlayerPrefs.GetFloat("y_ortbest", 0f) > 0f) d += " · " + Loc.T("rekor") + " " + Mathf.RoundToInt(PlayerPrefs.GetFloat("y_ortbest")) + " km/s";
                int vis = 0; foreach (YeniHarita.Poi o in l) if (YeniHarita.Visited(o)) vis++;
                string title = (i + 1) + ". " + N[i] + " (" + l.Count + ")";
                bool kam = kinds[i] == YeniHarita.K.Kamera;
                if (YRow(ref cy, cw, title, d, l.Count > 0 ? "GPS" : null, kam ? (Yeni.Flag("kamera", true) ? "ÖDÜL AÇIK" : "ÖDÜL KAPALI") : null, out p2, kinds[i] == YeniHarita.K.Jeton ? (bool?)null : vis == l.Count && l.Count > 0))
                {
                    YeniHarita.Poi best = Nearest(g, l, kinds[i]);
                    if (kinds[i] == YeniHarita.K.Zula) { int z = h.TodayZula(); best = l.Find(pq => pq.idx == z) ?? best; }
                    h.Gps(best);
                }
                if (p2 && kam) Yeni.Toggle("kamera", true);
            }
            // 25 hazine avi, 26 simge turu, 27 mega rampa, 28 offroad, 29 pazar, 30 kesif
            if (YRow(ref cy, cw, "25. " + N[24], h.treasureOn ? Loc.T("Durum:") + " " + h.TreasureHint() : (PlayerPrefs.GetInt("y_hazine_gun", 0) == YeniMekanik.DayKey ? Loc.T("Bugünkü hazine bulundu") : Loc.T("Günde bir hazine: sıcak/soğuk ile bul (6.000)")), h.treasureOn ? null : "BAŞLAT")) { h.StartTreasure(); }
            int lm = 0, lmv = 0; foreach (YeniHarita.Poi o in h.pois) if (o.landmark) { lm++; if (YeniHarita.Visited(o)) lmv++; }
            YRow(ref cy, cw, "26. " + N[25], Loc.T("Simge yerleri:") + " " + lmv + "/" + lm + " · " + Loc.T("hepsi = 15.000"), null, null, out p2, lmv == lm && lm > 0);
            if (YRow(ref cy, cw, "27. " + N[26], "Dev atlama rampası", "GPS")) h.Gps(Nearest(g, h.Of(YeniHarita.K.MegaRampa), YeniHarita.K.MegaRampa));
            if (YRow(ref cy, cw, "28. " + N[27], "Tümsekli toprak parkur", "GPS")) h.Gps(Nearest(g, h.Of(YeniHarita.K.Offroad), YeniHarita.K.Offroad));
            if (YRow(ref cy, cw, "29. " + N[28], "Piyango bileti 100 · büyük ikramiye 50.000", "GPS")) h.Gps(Nearest(g, h.Of(YeniHarita.K.Pazar), YeniHarita.K.Pazar));
            YToggle(ref cy, cw, "30. " + N[29] + " %" + Mathf.RoundToInt(h.VisitableCount > 0 ? 100f * h.VisitedCount / h.VisitableCount : 0f), "Yeni bir yere ilk gidişte ödül · tamamı 25.000", "kesif", true);
        }

        YeniHarita.Poi Nearest(Game g, List<YeniHarita.Poi> l, YeniHarita.K k)
        {
            YeniHarita.Poi best = null; float bd = 1e9f;
            foreach (YeniHarita.Poi o in l)
            {
                if (k == YeniHarita.K.Jeton && PlayerPrefs.GetInt("y_jeton_" + o.idx, 0) == 1) continue;
                float d = Util.FlatDist(o.pos, g.PlayerPos);
                if (d < bd) { bd = d; best = o; }
            }
            return best;
        }

        // ---------------------------------------------------------------- ONLINE
        int yAnnIdx;
        static readonly string[] AnnPresets = { "Herkes buluşma noktasına!", "Yarış 1 dakika sonra başlıyor!", "Drift saati başladı!", "Kurallara uyalım lütfen", "Teşekkürler, iyi oyunlar!" };

        void YOnline(Game g, float cw, ref float cy)
        {
            YeniOnline o = YeniOnline.I;
            if (o == null) return;
            string[] N = YeniOnline.Names;
            bool p2;
            if (!Online.InRoom) { Shadow(new Rect(0, cy, cw, 50 * S), "Bu özellikler için bir online odaya gir (Online uygulaması).", St(sLeft, 16, -1, -1, 1), new Color(1f, 0.85f, 0.4f)); cy += 54 * S; }
            YHead(ref cy, cw, "1. " + N[0]);
            float bw = (cw - 18 * S) / 4f;
            for (int i = 0; i < YeniOnline.Emotes.Length; i++)
                if (Btn(new Rect((i % 4) * (bw + 6 * S), cy + (i / 4) * 50 * S, bw, 44 * S), YeniOnline.Emotes[i], St(sBtn, 12))) o.Emote(i);
            cy += 104 * S;
            YToggle(ref cy, cw, "2. " + N[1], "Korna çalınca odadakiler de duyar", "o_korna", true);
            if (YRow(ref cy, cw, "3. " + N[2], o.HasPing ? Loc.T("Gelen ping var: GPS ile git") : Loc.T("Konumunu odaya gönder"), "PAYLAŞ", o.HasPing ? "GPS" : null, out p2)) o.Ping();
            if (p2) o.GoPing();
            if (YRow(ref cy, cw, "4. " + N[3], "Herkesin GPS'i sana ayarlanır", "ÇAĞIR")) o.Gather();
            bool redT = YRow(ref cy, cw, "5. " + N[4], o.myTeam == 0 ? Loc.T("Takımsız") : (o.myTeam == 1 ? Loc.T("Kırmızı takım") : Loc.T("Mavi takım")), "KIRMIZI", "MAVİ", out p2);
            if (redT) o.SetTeam(o.myTeam == 1 ? 0 : 1);
            if (p2) o.SetTeam(o.myTeam == 2 ? 0 : 2);
            YHead(ref cy, cw, "6/21/22/25/29. " + Loc.T("Odadakiler"));
            if (Online.I != null)
                foreach (RemotePlayer r in Online.I.remotes.Values)
                {
                    if (string.IsNullOrEmpty(r.pid)) continue;
                    float d = Util.FlatDist(r.drawPos, g.PlayerPos);
                    YeniOnline.Info inf; o.info.TryGetValue(r.pid, out inf);
                    Rect row = new Rect(0, cy, cw, 96 * S);
                    RoundBox(row, new Color(1, 1, 1, 0.06f));
                    Shadow(new Rect(10 * S, cy + 4 * S, cw - 20 * S, 26 * S), r.name + " · " + Mathf.RoundToInt(d) + " m" + (inf != null && inf.team > 0 ? (inf.team == 1 ? " · KIRMIZI" : " · MAVİ") : "") + (inf != null ? " · " + YeniOnline.Badge(inf.wins) : ""), St(sLeft, 15, -1, -1, 0), Color.white);
                    float b4 = (cw - 30 * S) / 4f;
                    if (Btn(new Rect(10 * S, cy + 38 * S, b4, 48 * S), o.followPid == r.pid ? "OK KAPAT" : "TAKİP OKU", St(sBtn, 12))) o.followPid = o.followPid == r.pid ? "" : r.pid;
                    if (Btn(new Rect(10 * S + (b4 + 3 * S), cy + 38 * S, b4, 48 * S), "IŞINLAN 200", St(sBtn, 12))) { o.TeleportTo(r.pid); g.SetState(GameState.Playing); }
                    if (Btn(new Rect(10 * S + 2 * (b4 + 3 * S), cy + 38 * S, b4, 48 * S), "YANIMA ÇAĞIR", St(sBtn, 12))) o.CallPlayer(r.pid);
                    if (Btn(new Rect(10 * S + 3 * (b4 + 3 * S), cy + 38 * S, b4, 48 * S), "♥ BEĞEN", St(sBtn, 12))) o.Like(r.pid);
                    cy += 102 * S;
                }
            YHead(ref cy, cw, "7. " + N[6]);
            List<YeniOnline.Info> board = new List<YeniOnline.Info>(o.info.Values);
            board.RemoveAll(bi => string.IsNullOrEmpty(bi.name) || (bi.top <= 0f && bi.km <= 0f && bi.nm == 0));
            board.Sort((p, q) => q.top.CompareTo(p.top));
            if (board.Count == 0) { Shadow(new Rect(10 * S, cy, cw, 26 * S), "Henüz veri yok (30 sn'de bir güncellenir).", St(sLeft, 14, -1, (int)FontStyle.Normal, 0), new Color(1, 1, 1, 0.6f)); cy += 30 * S; }
            foreach (YeniOnline.Info i in board) { Shadow(new Rect(10 * S, cy, cw, 26 * S), i.name + " · " + Mathf.RoundToInt(i.top) + " km/s · " + i.km.ToString("0.0") + " km · " + i.nm + " " + Loc.T("yakın geçiş"), St(sLeft, 14, -1, (int)FontStyle.Normal, 0), Color.white); cy += 28 * S; }
            YHead(ref cy, cw, "Etkinlikler");
            if (YRow(ref cy, cw, "8. " + N[7], o.flagOn ? Loc.T("Bayrak") + " " + o.flagRound + "/5" : Loc.T("5 bayrak, ilk ulaşan puan alır"), o.flagOn ? null : "BAŞLAT")) { o.StartFlag(); g.SetState(GameState.Playing); }
            if (YRow(ref cy, cw, "9. " + N[8], o.huntOn ? Loc.T("Sürüyor (sıcak/soğuk ekranda)") : Loc.T("Rastgele noktada hazine, ilk bulan 2.500"), o.huntOn ? null : "BAŞLAT")) { o.StartHunt(); g.SetState(GameState.Playing); }
            if (YRow(ref cy, cw, "10. " + N[9], o.potOn ? Loc.T("Açık:") + " " + Mathf.CeilToInt(Mathf.Max(0f, o.potT)) + " sn" : Loc.T("Herkes 500 atar, biri hepsini kazanır"), o.potOn ? (o.potJoined ? null : "KATIL 500") : "AÇ")) { if (o.potOn) o.JoinPot(); else o.StartPot(); }
            if (YRow(ref cy, cw, "11. " + N[10] + " / 12. " + N[11], string.IsNullOrEmpty(o.lastResult) ? Loc.T("Sonuç herkese görünür") : o.lastResult, "ZAR", "YAZI-TURA", out p2)) o.Dice();
            if (p2) o.Coin();
            if (YRow(ref cy, cw, "13. " + N[12], o.voteOn ? Loc.T("Oylama sürüyor") : Loc.T("Çoğunluk kazanır, odadaki saat değişir"), o.voteOn ? null : "OYLAMA")) o.StartVote();
            for (int k = 2; k <= 6; k++)
            {
                int idx = k == 2 ? 15 : k == 3 ? 13 : k == 4 ? 14 : k == 5 ? 16 : 17;
                if (YRow(ref cy, cw, (idx + 1) + ". " + N[idx], o.duel == k ? Loc.T("Sürüyor:") + " " + Mathf.CeilToInt(Mathf.Max(0f, o.duelT)) + " sn" : (k == 6 ? Loc.T("Sen lidersin: 2 dk boyunca seni 25 m yakından takip eden kazanır") : Loc.T("90 sn, en iyi puan 1.500 kazanır")), o.duel == 0 ? "BAŞLAT" : null)) { o.StartDuel(k); g.SetState(GameState.Playing); }
            }
            YHead(ref cy, cw, "Oda");
            if (YRow(ref cy, cw, "19. " + N[18], Loc.T(AnnPresets[yAnnIdx]), "DEĞİŞTİR", "DUYUR", out p2)) yAnnIdx = (yAnnIdx + 1) % AnnPresets.Length;
            if (p2) o.Announce(Loc.T(AnnPresets[yAnnIdx]));
            if (YRow(ref cy, cw, "20. " + N[19], o.rulesText == "" ? Loc.T("Kural yok (oda sahibi seçer)") : o.rulesText, "SEÇ")) o.SetRules((System.Array.IndexOf(YeniOnline.Rules, o.rulesText) + 1) % YeniOnline.Rules.Length);
            if (YRow(ref cy, cw, "23. " + N[22], o.hasMeet ? Loc.T("Belirleyen:") + " " + o.meetBy : Loc.T("Oda sahibi bulunduğu yeri buluşma noktası yapar"), "BURASI", o.hasMeet ? "GİT" : null, out p2)) o.SetMeet();
            if (p2) { o.GoMeet(); g.SetState(GameState.Playing); }
            int cnt = Online.I != null ? Online.I.remotes.Count : 0;
            YRow(ref cy, cw, "24. " + N[23], Loc.T("Odada") + " " + Mathf.FloorToInt(o.roomTime / 60f) + " dk · " + cnt + " " + Loc.T("oyuncu") + " · " + Loc.T("beğeni") + " " + PlayerPrefs.GetInt("y_begeni", 0), null);
            if (YRow(ref cy, cw, "26. " + N[25], "2.000 öde, odadan rastgele biri kazanır", "ÇEKİLİŞ")) o.Gift();
            YHead(ref cy, cw, "27. " + N[26]);
            float sw = (cw - 24 * S) / 5f;
            for (int i = 0; i < YeniOnline.Sounds.Length; i++) if (Btn(new Rect(i * (sw + 6 * S), cy, sw, 44 * S), YeniOnline.Sounds[i], St(sBtn, 12))) o.Sound(i);
            cy += 52 * S;
            YRow(ref cy, cw, "28. " + N[27], Loc.T("Rozetin:") + " " + YeniOnline.Badge(YeniOnline.Wins) + " · " + YeniOnline.Wins + " " + Loc.T("zafer"), null);
            YToggle(ref cy, cw, "30. " + N[29], "Bir oyuncu 40 m yakınına gelince haber ver", "o_yakin", true);
        }
    }
}
