using System.Collections.Generic;
using UnityEngine;

namespace Kirvana
{
    /// <summary>
    /// Telefon > Karakter. Oyuncularda ozellestirme (model + renkler); kurucuda "Karakterlerim": eklettigi ozel karakterler
    /// magaza gibi kartlarda, renk ayari yok. Ozel karakterleri baska hicbir hesap goremez.
    /// </summary>
    public partial class Hud
    {
        Vector2 karScroll; float karH = 900f; float karSonX; bool karCevir;
        static readonly string[] karBaslik = { "TEN", "SAÇ", "ÜST", "ALT", "AYAKKABI" };

        float KarOnizleme(Rect r, string kod, bool kurucu)
        {
            Event e = Event.current;
            float d = 0f;
            if (e.type == EventType.MouseDown && r.Contains(e.mousePosition)) { karCevir = true; karSonX = e.mousePosition.x; }
            if (e.rawType == EventType.MouseUp) karCevir = false;
            if (karCevir && e.type == EventType.MouseDrag) { d = -(e.mousePosition.x - karSonX) * 0.5f / S; karSonX = e.mousePosition.x; }
            Texture t = KarakterSahne.Goster(kod, kurucu, d + (e.type == EventType.Repaint && !karCevir && !Ayarlar.CalmCamera ? Time.unscaledDeltaTime * 12f : 0f));
            RoundBox(r, new Color(0.13f, 0.14f, 0.2f, 1f));
            if (t != null) GUI.DrawTexture(new Rect(r.x + 4 * S, r.y + 4 * S, r.width - 8 * S, r.height - 8 * S), t, ScaleMode.ScaleToFit, false);
            return d;
        }

        void KarakterPage(Game g, float x, float y, float w, Rect a)
        {
            if (Account.I != null && Account.I.IsFounder) { KarakterDolabi(x, y, w, a); return; }
            string k = Karakter.Kod;
            List<string> ad = Person.Adlar();
            string m = k.Split(';')[0];
            int ix = Mathf.Max(0, ad.IndexOf(m));
            float ph = Mathf.Min(300 * S, (Bottom(a) - y) * 0.42f);
            KarOnizleme(new Rect(x + w * 0.2f, y, w * 0.6f, ph), k, false);
            if (Btn(new Rect(x, y + ph * 0.5f - 34 * S, w * 0.17f, 68 * S), "◀", St(sBtn, 28))) k = Karakter.ModelDegis(k, ad[(ix + ad.Count - 1) % ad.Count]);
            if (Btn(new Rect(x + w * 0.83f, y + ph * 0.5f - 34 * S, w * 0.17f, 68 * S), "▶", St(sBtn, 28))) k = Karakter.ModelDegis(k, ad[(ix + 1) % ad.Count]);
            y += ph + 4 * S;
            Shadow(new Rect(x, y, w, 28 * S), Loc.T(Karakter.Ad(m)) + "   " + (ix + 1) + " / " + ad.Count, St(sCenter, 18), Color.white);
            y += 32 * S;
            Rect view = new Rect(x, y, w, Bottom(a) - y);
            float cw = w - 22 * S, cy = 0f;
            karScroll = DragScroll(view, karScroll, new Rect(0, 0, cw, karH));
            for (int i = 0; i < 5; i++)
            {
                Shadow(new Rect(4 * S, cy, cw, 26 * S), karBaslik[i], St(sLeft, 16), new Color(1f, 0.75f, 0.35f));
                cy += 28 * S;
                Color[] r = Karakter.Renkler[i];
                int sec = Karakter.Renk(k, i), sutun = 5;
                float bw = cw / sutun;
                for (int j = -1; j < r.Length; j++)
                {
                    int q = j + 1;
                    Rect b = new Rect(q % sutun * bw + 3 * S, cy + q / sutun * 50 * S, bw - 6 * S, 44 * S);
                    if (sec == j) RoundBox(new Rect(b.x - 3 * S, b.y - 3 * S, b.width + 6 * S, b.height + 6 * S), Color.white);
                    RoundBox(b, j < 0 ? new Color(0.28f, 0.3f, 0.36f) : r[j]);
                    if (j < 0) Shadow(b, "ORİJİNAL", St(sCenter, 11), Color.white);
                    if (GUI.Button(b, "", GUIStyle.none)) { k = Karakter.Degis(k, i, j); Erisim.Speak(Loc.T(karBaslik[i])); }
                }
                cy += (r.Length / sutun + 1) * 50 * S + 8 * S;
            }
            if (Btn(new Rect(0, cy, cw, 52 * S), "RASTGELE", St(sBtn, 18)))
            {
                k = Karakter.ModelDegis(k, ad[Random.Range(0, ad.Count)]);
                for (int i = 0; i < 5; i++) k = Karakter.Degis(k, i, Random.Range(-1, Karakter.Renkler[i].Length));
            }
            cy += 60 * S;
            GUI.EndScrollView();
            karH = cy;
            if (k != Karakter.Kod) Karakter.Kod = k;
        }

        /// <summary>Kurucunun karakter dolabi: ozel karakterler ustte, oyundaki digerleri altta.</summary>
        void KarakterDolabi(float x, float y, float w, Rect a)
        {
            string sec = Karakter.KurucuSec;
            float ph = Mathf.Min(300 * S, (Bottom(a) - y) * 0.42f);
            KarOnizleme(new Rect(x, y, w * 0.52f, ph), sec, true);
            float tx = x + w * 0.55f, tw = w * 0.45f;
            Shadow(new Rect(tx, y + 4 * S, tw, 34 * S), Karakter.Ad(sec), St(sLeft, 24), new Color(1f, 0.85f, 0.4f));
            Shadow(new Rect(tx, y + 40 * S, tw, 26 * S), sec.StartsWith("ozel_") ? "★ Sana özel" : "Şehirden", St(sLeft, 16, -1, (int)FontStyle.Normal), new Color(1, 1, 1, 0.8f));
            Shadow(new Rect(tx, y + 72 * S, tw, ph - 76 * S), "Bu ekranı sadece sen görüyorsun. Dokunduğun karaktere hemen geçersin.", St(sLeft, 15, -1, (int)FontStyle.Normal, 1), new Color(1, 1, 1, 0.65f));
            y += ph + 8 * S;
            List<string> ozel = Person.OzelAdlar(), hepsi = Person.Adlar();
            Rect view = new Rect(x, y, w, Bottom(a) - y);
            float cw = w - 22 * S, cy = 0f;
            karScroll = DragScroll(view, karScroll, new Rect(0, 0, cw, karH));
            for (int b = 0; b < 2; b++)
            {
                List<string> l = b == 0 ? ozel : hepsi;
                Shadow(new Rect(4 * S, cy, cw, 28 * S), b == 0 ? "★ ÖZEL KARAKTERLERİM" : "ŞEHİRDEKİLER", St(sLeft, 17), new Color(1f, 0.75f, 0.35f));
                cy += 32 * S;
                float bw = cw / 2f;
                for (int i = 0; i < l.Count; i++)
                {
                    Rect r = new Rect(i % 2 * bw + 3 * S, cy + i / 2 * 70 * S, bw - 6 * S, 62 * S);
                    bool s = l[i] == sec;
                    if (s) RoundBox(new Rect(r.x - 3 * S, r.y - 3 * S, r.width + 6 * S, r.height + 6 * S), new Color(1f, 0.8f, 0.25f));
                    RoundBox(r, b == 0 ? new Color(0.36f, 0.26f, 0.08f) : new Color(0.16f, 0.18f, 0.24f));
                    Shadow(new Rect(r.x + 10 * S, r.y + 4 * S, r.width - 16 * S, 30 * S), Karakter.Ad(l[i]), St(sLeft, 17), Color.white);
                    Shadow(new Rect(r.x + 10 * S, r.y + 33 * S, r.width - 16 * S, 24 * S), s ? "SEÇİLİ" : "SEÇ", St(sLeft, 13), s ? new Color(0.6f, 1f, 0.7f) : new Color(1, 1, 1, 0.6f));
                    if (GUI.Button(r, "", GUIStyle.none)) { Karakter.KurucuSec = l[i]; Erisim.Speak(Karakter.Ad(l[i])); }
                }
                cy += (l.Count + 1) / 2 * 70 * S + 10 * S;
            }
            GUI.EndScrollView();
            karH = cy;
        }
    }
}
