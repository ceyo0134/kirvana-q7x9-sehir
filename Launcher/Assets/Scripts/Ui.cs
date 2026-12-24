using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CeyoLauncher
{
    /// <summary>Arayuz yapi taslari: yuvarlak kose, renk gecisi, yazi, dugme.</summary>
    public static class Ui
    {
        public static readonly Color Gece = Hex(0x150D20), Panel = Hex(0x1F1530), Panel2 = Hex(0x2C1F42), Cizgi = Hex(0x43315F);
        public static readonly Color Sari = Hex(0xFFC61F), Yazi = Hex(0xF6F1FB), Soluk = Hex(0xB3A5C7), Yesil = Hex(0x7BE495), Kirmizi = Hex(0xFF7A6B), Koyu = Hex(0x1A1000);
        public static Font Baslik, Orta, Kalin;
        public static Sprite Kutu, Dolgu, Ok;

        public static Color Hex(int h, float a = 1f) { return new Color(((h >> 16) & 255) / 255f, ((h >> 8) & 255) / 255f, (h & 255) / 255f, a); }

        public static void Hazirla()
        {
            Baslik = Resources.Load<Font>("Font/Anton-Regular");
            Orta = Resources.Load<Font>("Font/Barlow-Medium");
            Kalin = Resources.Load<Font>("Font/Barlow-Bold");
            Kutu = Yuvarlak(20, Color.white, Color.white);
            Dolgu = Yuvarlak(20, Hex(0xFFDD55), Hex(0xFF9A1C));   // logodaki sari-turuncu gecis
            // asagi bakan ok
            Texture2D t = new Texture2D(48, 48, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < 48; y++) for (int x = 0; x < 48; x++)
                {
                    float d = Mathf.Abs(Mathf.Abs(x - 23.5f) - (y - 14f)) * 0.707f;
                    t.SetPixel(x, y, new Color(1, 1, 1, y >= 12 && y <= 34 ? Mathf.Clamp01(4.2f - d) : 0f));
                }
            t.Apply();
            Ok = Sprite.Create(t, new Rect(0, 0, 48, 48), new Vector2(0.5f, 0.5f));
        }

        static Sprite Yuvarlak(int r, Color ust, Color alt)
        {
            int n = r * 2 + 24;
            Texture2D t = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
                {
                    float dx = Mathf.Max(0f, Mathf.Max(r - x - 0.5f, x + 0.5f - (n - r))), dy = Mathf.Max(0f, Mathf.Max(r - y - 0.5f, y + 0.5f - (n - r)));
                    Color c = Color.Lerp(alt, ust, y / (n - 1f));
                    c.a = Mathf.Clamp01(r - Mathf.Sqrt(dx * dx + dy * dy) + 0.5f);
                    t.SetPixel(x, y, c);
                }
            t.Apply();
            return Sprite.Create(t, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 200f, 0, SpriteMeshType.FullRect, new Vector4(r, r, r, r));
        }

        /// <summary>Renk gecisli duz doku (karartma icin). dikey: alttan uste.</summary>
        public static Texture2D Gecis(bool dikey, Color a, Color b, float us)
        {
            int n = 256;
            Texture2D t = new Texture2D(dikey ? 1 : n, dikey ? n : 1, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int i = 0; i < n; i++) t.SetPixel(dikey ? 0 : i, dikey ? i : 0, Color.Lerp(a, b, Mathf.Pow(i / (n - 1f), us)));
            t.Apply();
            return t;
        }

        /// <summary>Sol ust koseye gore yerlestirir.</summary>
        public static RectTransform Yer(Component c, float x, float y, float w, float h)
        {
            RectTransform r = (RectTransform)c.transform;
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(0, 1);
            r.anchoredPosition = new Vector2(x, -y);
            r.sizeDelta = new Vector2(w, h);
            return r;
        }

        public static RectTransform Doldur(Component c)
        {
            RectTransform r = (RectTransform)c.transform;
            r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero;
            return r;
        }

        public static T Yeni<T>(Transform p, string ad) where T : Component
        {
            GameObject g = new GameObject(ad, typeof(RectTransform));
            g.transform.SetParent(p, false);
            return g.AddComponent<T>();
        }

        public static Image Kare(Transform p, Color c, float x, float y, float w, float h, bool yuvarlak = true)
        {
            Image i = Yeni<Image>(p, "kutu");
            i.color = c;
            if (yuvarlak) { i.sprite = Kutu; i.type = Image.Type.Sliced; }
            Yer(i, x, y, w, h);
            return i;
        }

        public static Text Metin(Transform p, string s, Font f, int boy, Color c, float x, float y, float w, float h, TextAnchor a = TextAnchor.UpperLeft)
        {
            Text t = Yeni<Text>(p, "yazi");
            t.text = s; t.font = f; t.fontSize = boy; t.color = c; t.alignment = a; t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow;
            Yer(t, x, y, w, h);
            return t;
        }

        public static Button Dugme(Transform p, Sprite s, Color c, float x, float y, float w, float h, Action bas)
        {
            Image i = Yeni<Image>(p, "dugme");
            i.sprite = s; i.type = Image.Type.Sliced; i.color = c;
            Yer(i, x, y, w, h);
            Button b = i.gameObject.AddComponent<Button>();
            ColorBlock cb = b.colors;
            cb.normalColor = Color.white; cb.highlightedColor = new Color(1.12f, 1.12f, 1.12f); cb.pressedColor = new Color(0.8f, 0.8f, 0.8f);
            cb.selectedColor = Color.white; cb.disabledColor = new Color(0.62f, 0.6f, 0.66f, 0.75f); cb.colorMultiplier = 1f; cb.fadeDuration = 0.08f;
            b.colors = cb;
            b.onClick.AddListener(() => { if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null); bas(); });
            return b;
        }
    }
}
