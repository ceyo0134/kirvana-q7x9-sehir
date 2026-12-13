using UnityEngine;

namespace Kirvana
{
    /// <summary>
    /// Arabali sinema ekrani: kucuk bir dokuya basit bir "film" cizer (gun batiminda yarisan arabalar, bulutlar).
    /// Renkler yavas degisir, ani parlama yoktur. Sadece yakindayken guncellenir.
    /// </summary>
    public class SinemaEkrani : MonoBehaviour
    {
        const int W = 96, H = 48;
        Texture2D tex;
        Color32[] px = new Color32[W * H];
        float t, nextT;
        public static readonly string[] Films = { "Kayıp Plaka", "Gece Yarısı Drift", "Zıp Zıp Kaçış", "Son Viraj" };

        public static string NowShowing { get { return Films[(int)(System.DateTimeOffset.UtcNow.ToUnixTimeSeconds() / 600) % Films.Length]; } }

        void Start()
        {
            tex = new Texture2D(W, H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            Material m = Mats.EmitUnique(Color.white, 1f);
            m.mainTexture = tex;
            m.SetTexture("_EmissionMap", tex);
            GetComponent<MeshRenderer>().sharedMaterial = m;
            Draw();
        }

        void Update()
        {
            Camera c = Game.I != null ? Game.I.cam : null;
            if (c == null || (c.transform.position - transform.position).sqrMagnitude > 260f * 260f) return;
            t += Time.deltaTime;
            if (t < nextT) return;
            nextT = t + 0.1f;
            Draw();
        }

        void Set(int x, int y, Color32 c) { if (x >= 0 && x < W && y >= 0 && y < H) px[y * W + x] = c; }

        void Draw()
        {
            int film = (int)(System.DateTimeOffset.UtcNow.ToUnixTimeSeconds() / 600) % Films.Length;
            float hue = 0.05f + film * 0.18f;
            for (int y = 0; y < H; y++)
            {
                Color c = Color.Lerp(Color.HSVToRGB(hue, 0.7f, 0.55f), Color.HSVToRGB(hue + 0.1f, 0.5f, 0.95f), y / (float)H);
                for (int x = 0; x < W; x++) px[y * W + x] = c;
            }
            // gunes
            int sx = 70, sy = 26;
            for (int y = -6; y <= 6; y++) for (int x = -6; x <= 6; x++) if (x * x + y * y <= 36) Set(sx + x, sy + y, new Color32(255, 220, 120, 255));
            // bulutlar
            for (int k = 0; k < 3; k++)
            {
                int cx = (int)Mathf.Repeat(k * 37 + t * (3 + k), W + 30) - 15, cy = 34 + k * 4;
                for (int x = -8; x <= 8; x++) for (int y = -2; y <= 2; y++) if (x * x / 64f + y * y / 4f <= 1f) Set(cx + x, cy + y, new Color32(240, 240, 250, 255));
            }
            // yol
            for (int y = 0; y < 12; y++) for (int x = 0; x < W; x++) px[y * W + x] = new Color32(40, 40, 46, 255);
            for (int x = 0; x < W; x++) if (((int)(x + t * 40)) % 12 < 6) Set(x, 6, new Color32(240, 220, 90, 255));
            // iki araba
            for (int k = 0; k < 2; k++)
            {
                int cx = (int)Mathf.Repeat(t * (18 + k * 4) + k * 30, W + 30) - 15, cy = 3 + k * 5;
                Color32 col = k == 0 ? new Color32(220, 40, 40, 255) : new Color32(40, 120, 230, 255);
                for (int x = 0; x < 14; x++) for (int y = 0; y < 4; y++) Set(cx + x, cy + y, col);
                for (int x = 3; x < 10; x++) for (int y = 4; y < 7; y++) Set(cx + x, cy + y, col);
                Set(cx + 3, cy - 1, new Color32(10, 10, 10, 255)); Set(cx + 4, cy - 1, new Color32(10, 10, 10, 255));
                Set(cx + 10, cy - 1, new Color32(10, 10, 10, 255)); Set(cx + 11, cy - 1, new Color32(10, 10, 10, 255));
            }
            tex.SetPixels32(px);
            tex.Apply(false);
        }
    }
}
