using System.Collections.Generic;
using UnityEngine;

namespace Kirvana
{
    /// <summary>Harita Yap arayuzu: ana menu sayfasi (haritalarim / topluluk), editor ekrani ve harita icindeki cikis dugmesi.</summary>
    public partial class Hud
    {
        int harTab;
        List<HaritaYap.MapData> harMine, harIn;
        string harDelId = "";
        float harDelT;

        void HarReload() { harMine = null; harIn = null; }

        // ---------------------------------------------------------------- ana menu sayfasi
        void HarMenu(Game g)
        {
            HaritaYap hy = HaritaYap.I;
            if (hy == null) { menuPage = 0; return; }
            if (harMine == null) harMine = HaritaYap.ListMine();
            if (harIn == null) harIn = HaritaYap.ListIncoming();
            Rect p = new Rect(50 * S, 24 * S, Mathf.Min(900 * S, W * 0.66f), H - 48 * S);
            Box(p, new Color(0.04f, 0.07f, 0.1f, 0.95f));
            Shadow(new Rect(p.x + 24 * S, p.y + 12 * S, p.width, 44 * S), "HARİTALAR", St(sLeft, 32), new Color(0.45f, 0.9f, 1f));
            float x = p.x + 24 * S, w = p.width - 48 * S, y = p.y + 64 * S;
            float tw = w / 2f;
            string[] tabs = { "HARİTALARIM", "TOPLULUK (" + harIn.Count + ")" };
            for (int i = 0; i < 2; i++)
            {
                Rect tr = new Rect(x + i * tw + 2 * S, y, tw - 4 * S, 46 * S);
                if (harTab == i) RoundBox(new Rect(tr.x - 2 * S, tr.y - 2 * S, tr.width + 4 * S, tr.height + 4 * S), new Color(0.3f, 0.8f, 1f));
                if (Btn(tr, tabs[i], St(sBtn, 17))) { harTab = i; scrollP = Vector2.zero; }
            }
            y += 56 * S;
            float bottom = p.yMax - 150 * S;
            if (harTab == 0)
            {
                if (!HaritaYap.Unlocked)
                {
                    Shadow(new Rect(x, y, w, 120 * S), "Kendi haritanı yapmak için Harita Yap'ı bir kez açman gerekir. Açınca parçaları koyup haritanı kurar, arkadaşlarınla paylaşırsın.", St(sLeft, 19, -1, (int)FontStyle.Normal, 1), Color.white);
                    y += 130 * S;
                    if (Btn(new Rect(x, y, w, 70 * S), "AÇ  (" + Util.Money(HaritaYap.UnlockPrice) + ")", St(sBtn, 24))) { string r = HaritaYap.BuyUnlock(); if (r != null) Msg(r); }
                }
                else
                {
                    if (Btn(new Rect(x, y, w, 62 * S), "+ YENİ HARİTA", St(sBtn, 22)))
                    {
                        HaritaYap.MapData d = HaritaYap.NewMap();
                        string r = hy.OpenEditor(d);
                        if (r != null) Msg(r);
                        return;
                    }
                    y += 70 * S;
                    HarList(g, hy, harMine, true, new Rect(x, y, w, bottom - y));
                }
            }
            else
            {
                if (Btn(new Rect(x, y, w, 62 * S), "HARİTA DOSYASI EKLE (.ceyomap)", St(sBtn, 20))) hy.PickFile();
                y += 70 * S;
                HarList(g, hy, harIn, false, new Rect(x, y, w, bottom - y));
            }
            if (hy.statusT > 0f && !string.IsNullOrEmpty(hy.status))
            {
                Shadow(new Rect(x, p.yMax - 140 * S, w, 70 * S), hy.status, St(sLeft, 18, -1, (int)FontStyle.Normal, 1), new Color(1f, 0.85f, 0.35f));
                if (hy.status.StartsWith(Loc.T("Harita eklendi:")) || hy.status.StartsWith("Harita eklendi")) HarReload();
            }
            if (Btn(new Rect(x, p.yMax - 70 * S, w * 0.48f, 58 * S), "GERİ", sBtn)) { menuPage = 0; HarReload(); }
        }

        void HarList(Game g, HaritaYap hy, List<HaritaYap.MapData> list, bool mine, Rect view)
        {
            float rowH = 124 * S;
            Rect content = new Rect(0, 0, view.width - 20 * S, Mathf.Max(1, list.Count) * rowH);
            scrollP = DragScroll(view, scrollP, content);
            if (list.Count == 0)
                Shadow(new Rect(0, 0, content.width, 100 * S), mine ? "Henüz haritan yok. + YENİ HARİTA ile başla." : "Henüz harita yok. Arkadaşının gönderdiği .ceyomap dosyasını ekle.", St(sLeft, 17, -1, (int)FontStyle.Normal, 1), new Color(1, 1, 1, 0.7f));
            for (int i = 0; i < list.Count; i++)
            {
                HaritaYap.MapData d = list[i];
                Rect row = new Rect(0, i * rowH, content.width, rowH - 8 * S);
                RoundBox(row, new Color(1, 1, 1, 0.07f));
                Rect th = new Rect(row.x + 8 * S, row.y + 8 * S, 160 * S, 90 * S);
                Texture2D ct = HaritaYap.CoverTex(d);
                if (ct != null) GUI.DrawTexture(th, ct, ScaleMode.ScaleAndCrop); else Box(th, new Color(0.15f, 0.25f, 0.2f));
                Shadow(new Rect(th.xMax + 14 * S, row.y + 4 * S, row.width - th.width - 40 * S, 34 * S), d.name, St(sLeft, 22), Color.white);
                string sub = mine ? d.o.Count + " " + Loc.T("parça") + (d.police ? "  •  " + Loc.T("polis var") : "  •  " + Loc.T("polis yok")) : Loc.T("Yapan:") + " " + d.author + "  •  " + d.o.Count + " " + Loc.T("parça");
                Shadow(new Rect(th.xMax + 14 * S, row.y + 38 * S, row.width - th.width - 40 * S, 26 * S), sub, St(sLeft, 14, -1, (int)FontStyle.Normal), new Color(1, 1, 1, 0.65f));
                float bw = mine ? (row.width - th.width - 50 * S) / 4f : (row.width - th.width - 50 * S) / 2f, bx = th.xMax + 14 * S, by = row.y + row.height - 52 * S;
                GUIStyle bs = St(sBtn, 15);
                if (mine)
                {
                    if (Btn(new Rect(bx, by, bw - 4 * S, 44 * S), "DÜZENLE", bs)) { string r = hy.OpenEditor(d); if (r != null) Msg(r); else { GUI.EndScrollView(); return; } }
                    bx += bw; if (Btn(new Rect(bx, by, bw - 4 * S, 44 * S), "OYNA", bs)) { string r = hy.PlayMap(d); if (r != null) Msg(r); else { GUI.EndScrollView(); return; } }
                    bx += bw; if (Btn(new Rect(bx, by, bw - 4 * S, 44 * S), "PAYLAŞ", bs)) { string r = hy.Export(d); if (r != null) Msg(r); }
                    bx += bw;
                    bool conf = harDelId == d.id && Time.unscaledTime < harDelT;
                    if (Btn(new Rect(bx, by, bw - 4 * S, 44 * S), conf ? "EMİN MİSİN?" : "SİL", bs))
                    {
                        if (conf) { HaritaYap.DeleteMine(d); harDelId = ""; HarReload(); GUI.EndScrollView(); return; }
                        harDelId = d.id; harDelT = Time.unscaledTime + 3f;
                    }
                }
                else
                {
                    if (Btn(new Rect(bx, by, bw - 4 * S, 44 * S), "OYNA", bs)) { string r = hy.PlayMap(d); if (r != null) Msg(r); else { GUI.EndScrollView(); return; } }
                    bx += bw;
                    bool conf = harDelId == d.id && Time.unscaledTime < harDelT;
                    if (Btn(new Rect(bx, by, bw - 4 * S, 44 * S), conf ? "EMİN MİSİN?" : "SİL", bs))
                    {
                        if (conf) { HaritaYap.DeleteIncoming(d); harDelId = ""; HarReload(); GUI.EndScrollView(); return; }
                        harDelId = d.id; harDelT = Time.unscaledTime + 3f;
                    }
                }
            }
            GUI.EndScrollView();
        }

        // ---------------------------------------------------------------- editor
        Vector2 harPalScroll; bool cityOpen, cityConfirm;
        void HarEditor(Game g)
        {
            HaritaYap hy = HaritaYap.I;
            if (hy == null || hy.cur == null) return;
            if (Event.current.type == EventType.Layout) hy.uiRects.Clear();
            float topH = 74 * S;
            Rect top = new Rect(0, 0, W, topH);
            Box(top, new Color(0.03f, 0.04f, 0.06f, 0.88f));
            hy.uiRects.Add(top);
            float x = 10 * S, bh = 54 * S, y = 10 * S;
            GUIStyle bs = St(sBtn, 16);
            if (Btn(new Rect(x, y, 110 * S, bh), "ÇIK", bs)) { hy.Save(); HarReload(); hy.Leave(); return; }
            x += 118 * S;
            if (Btn(new Rect(x, y, 140 * S, bh), "KAYDET", bs)) { string r = hy.Save(); if (r != null) Msg(r); HarReload(); }
            x += 148 * S;
            hy.cur.name = GUI.TextField(new Rect(x, y, W * 0.22f, bh), hy.cur.name ?? "", 32, TF(20));
            x += W * 0.22f + 8 * S;
            if (Btn(new Rect(x, y, 170 * S, bh), hy.cur.police ? "POLİS: VAR" : "POLİS: YOK", bs)) hy.cur.police = !hy.cur.police;
            x += 178 * S;
            if (Btn(new Rect(x, y, 130 * S, bh), "KAPAK", bs)) hy.CaptureCoverAsync();
            x += 138 * S;
            if (Btn(new Rect(x, y, 140 * S, bh), "PAYLAŞ", bs)) { hy.Save(); string r = hy.Export(hy.cur); Msg(r ?? "Paylaşım ekranı açıldı."); }
            x += 148 * S;
            if (Btn(new Rect(x, y, 130 * S, bh), "OYNA", St(sBtn, 18))) { hy.Save(); hy.fromEditor = true; hy.TestPlay(); return; }

            // alt: parca paleti (2 satir)
            float palH = 128 * S;
            Rect pal = new Rect(0, H - palH, W, palH);
            Box(pal, new Color(0.03f, 0.04f, 0.06f, 0.88f));
            hy.uiRects.Add(pal);
            int n = HaritaYap.ItemCount + 1;
            int perRow = Mathf.CeilToInt(n / 2f);
            float cw = W / perRow;
            for (int i = 0; i < n; i++)
            {
                int id = i == 0 ? HaritaYap.StartId : i - 1;
                Rect r = new Rect((i % perRow) * cw + 3 * S, H - palH + 6 * S + (i / perRow) * 59 * S, cw - 6 * S, 54 * S);
                bool on = hy.armed == id;
                if (on) RoundBox(new Rect(r.x - 3 * S, r.y - 3 * S, r.width + 6 * S, r.height + 6 * S), new Color(1f, 0.75f, 0.15f));
                string nm = id == HaritaYap.StartId ? "BAŞLANGIÇ" : HaritaYap.Names[id];
                if (Btn(r, nm, St(sBtn, 14))) { hy.armed = on ? -1 : id; if (hy.armed >= 0) hy.Select(null); }
            }
            // ipucu
            string hint = hy.armed == HaritaYap.StartId ? "Başlangıç noktası için haritaya dokun" : hy.armed >= 0 ? HaritaYap.Names[hy.armed] + ": koymak için haritaya dokun (tekrar dokun, bırakmak için paletten tekrar seç)" : hy.sel != null ? "Seçili parçayı sürükleyerek taşı" : "Parça seç, sonra haritaya dokun. Kaydır: bir parmak. Yakınlaş/döndür: iki parmak.";
            Shadow(new Rect(12 * S, topH + 6 * S, W - 260 * S, 34 * S), hint, St(sLeft, 17, -1, (int)FontStyle.Normal), new Color(1, 1, 1, 0.9f));
            if (hy.statusT > 0f) Shadow(new Rect(12 * S, topH + 40 * S, W - 260 * S, 34 * S), hy.status, St(sLeft, 18), new Color(1f, 0.85f, 0.35f));
            Shadow(new Rect(W - 330 * S, topH + 6 * S, 320 * S, 30 * S), hy.cur.o.Count + "/" + HaritaYap.MaxObj, St(sLeft, 16, (int)TextAnchor.MiddleRight, (int)FontStyle.Normal), new Color(1, 1, 1, 0.7f));
            // otomatik sehir paneli
            float cy = topH + 80 * S;
            if (Btn(new Rect(12 * S, cy, 190 * S, 50 * S), cityOpen ? "ŞEHİR ▲" : "ŞEHİR KUR ▼", bs)) cityOpen = !cityOpen;
            Rect cityBox = new Rect(8 * S, cy - 4 * S, 198 * S, 58 * S);
            if (cityOpen)
            {
                cityBox = new Rect(8 * S, cy - 4 * S, 198 * S, 58 * S + 4 * 56 * S);
                Box(cityBox, new Color(0.03f, 0.04f, 0.06f, 0.55f));
                string[] nm2 = { "KÜÇÜK (4x4)", "ORTA (7x7)", "BÜYÜK (10x10)", "TEMİZLE" };
                int[] sz2 = { 5, 8, 11, 0 };
                for (int k = 0; k < 4; k++)
                {
                    if (Btn(new Rect(12 * S, cy + (k + 1) * 56 * S, 190 * S, 50 * S), nm2[k], bs))
                    {
                        if (k == 3) { if (cityConfirm) { hy.ClearAll(); cityConfirm = false; } else { cityConfirm = true; Msg("Tüm parçalar silinecek. Emin misin? Tekrar dokun."); } }
                        else { cityConfirm = false; string er = hy.AutoCity(sz2[k], System.Environment.TickCount); if (er != null) Msg(er); else cityOpen = false; }
                    }
                }
            }
            hy.uiRects.Add(cityBox);
            // secili parca araclari
            if (hy.sel != null)
            {
                float pw = 190 * S, ph = 56 * S, px = W - pw - 10 * S, py = topH + 60 * S;
                Rect col = new Rect(px - 6 * S, py - 6 * S, pw + 12 * S, ph * 5 + 4 * 8 * S + 12 * S);
                Box(col, new Color(0.03f, 0.04f, 0.06f, 0.8f));
                hy.uiRects.Add(col);
                if (Btn(new Rect(px, py, pw, ph), "DÖNDÜR", bs)) hy.Rotate(45f); py += ph + 8 * S;
                if (Btn(new Rect(px, py, pw, ph), "BÜYÜT", bs)) hy.Scale(1.15f); py += ph + 8 * S;
                if (Btn(new Rect(px, py, pw, ph), "KÜÇÜLT", bs)) hy.Scale(1f / 1.15f); py += ph + 8 * S;
                if (Btn(new Rect(px, py, pw, ph), "ÇOĞALT", bs)) hy.Duplicate(); py += ph + 8 * S;
                if (Btn(new Rect(px, py, pw, ph), "SİL", bs)) hy.Delete();
            }
        }

        // ---------------------------------------------------------------- harita icinde (oynarken)
        void HarPlayUi(Game g)
        {
            HaritaYap hy = HaritaYap.I;
            if (hy == null || g.state != GameState.Playing) return;
            Rect r = new Rect(W * 0.5f - 120 * S, 8 * S, 240 * S, 50 * S);
            if (Btn(r, hy.fromEditor && !hy.readOnly ? "EDİTÖRE DÖN" : "HARİTADAN ÇIK", St(sBtn, 16))) hy.StopPlaying();
        }
    }
}
