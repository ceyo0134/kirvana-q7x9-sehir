using UnityEngine;

namespace Kirvana
{
    /// <summary>Acilis yukleme ekrani: sehir kurulurken logo, ilerleme cubugu ve ipuclari.</summary>
    [DefaultExecutionOrder(-200)]
    public class Loader : MonoBehaviour
    {
        Texture2D bg, white, grad;
        Font anton;
        float shown, fade = 1f;
        int tip;
        static readonly string[] Tips =
        {
            "İpucu: Telefondan bedava taksi çağırıp haritadaki her yere gidebilirsin.",
            "İpucu: El freniyle drift yap, iz ve duman bırak, para kazan.",
            "İpucu: Satın aldığın arabaları telefondaki çekiciyle yanına getirebilirsin.",
            "İpucu: Ayarlar menüsünden kamera uzaklığını, yüksekliğini ve görüş açısını değiştirebilirsin.",
            "İpucu: Telefonun kamerasıyla fotoğraf çek, galerine kaydolsun.",
            "İpucu: Polis peşindeyken görev başlamaz; önce yıldızlardan kurtul.",
            "İpucu: Grafik ayarında DÜŞÜK, ORTA, YÜKSEK ve ULTRA arasında geçiş yapabilirsin.",
        };

        void Awake()
        {
            bg = Resources.Load<Texture2D>("Tex/yukleme");
            white = new Texture2D(2, 2);
            white.SetPixels(new[] { Color.white, Color.white, Color.white, Color.white });
            white.Apply();
            grad = new Texture2D(1, 64);
            for (int y = 0; y < 64; y++)
            {
                float t = y / 63f;
                grad.SetPixel(0, y, Color.Lerp(new Color(0.02f, 0.02f, 0.04f, 0.97f), new Color(0.06f, 0.05f, 0.12f, 0.55f), t));
            }
            grad.wrapMode = TextureWrapMode.Clamp;
            grad.Apply();
            tip = Random.Range(0, Tips.Length);
        }

        void Update()
        {
            shown += Time.unscaledDeltaTime;
            if (shown > 4.5f) { shown = 0f; tip = (tip + 1) % Tips.Length; }
            Game g = Game.I;
            if (g != null && g.Loaded)
            {
                fade -= Time.unscaledDeltaTime * 2.2f;
                if (fade <= 0f) Destroy(this);
            }
        }

        void OnGUI()
        {
            Game g = Game.I;
            float W = Screen.width, H = Screen.height, S = H / 720f;
            GUI.depth = -100;
            Color old = GUI.color;
            GUI.color = new Color(0, 0, 0, fade);
            GUI.DrawTexture(new Rect(0, 0, W, H), white);
            if (bg != null)
            {
                // yavas yakinlasma (Ken Burns)
                float z = 1.06f + Mathf.Repeat(Time.unscaledTime * 0.008f, 0.06f);
                float bw = W * z, bh = bw * bg.height / bg.width;
                if (bh < H * z) { bh = H * z; bw = bh * bg.width / bg.height; }
                GUI.color = new Color(1, 1, 1, fade);
                GUI.DrawTexture(new Rect((W - bw) / 2f, (H - bh) / 2f, bw, bh), bg);
            }
            GUI.color = new Color(1, 1, 1, fade);
            GUI.DrawTexture(new Rect(0, 0, W, H), grad);

            GUIStyle big = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(92 * S), fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            if (anton == null) anton = Resources.Load<Font>("Font/Anton");
            if (anton != null) { big.font = anton; big.fontStyle = FontStyle.Normal; big.fontSize = Mathf.RoundToInt(104 * S); }
            GUIStyle sub = new GUIStyle(big) { fontSize = Mathf.RoundToInt(22 * S), fontStyle = FontStyle.Normal };
            GUIStyle tipSt = new GUIStyle(sub) { fontSize = Mathf.RoundToInt(21 * S), wordWrap = true };
            Rect tr = new Rect(0, H * 0.24f, W, 120 * S);
            GUI.color = new Color(0, 0, 0, 0.7f * fade);
            GUI.Label(new Rect(tr.x + 4 * S, tr.y + 5 * S, tr.width, tr.height), "CEYO CITY", big);
            GUI.color = new Color(1f, 0.8f, 0.18f, fade);
            GUI.Label(tr, "CEYO CITY", big);
            GUI.color = new Color(1, 1, 1, 0.75f * fade);
            GUI.Label(new Rect(0, tr.yMax - 6 * S, W, 34 * S), Loc.T("açık dünya • hikâye • yarış"), sub);

            float p = g != null ? g.loadProgress : 0f;
            Rect bar = new Rect(W * 0.5f - 330 * S, H * 0.72f, 660 * S, 12 * S);
            GUI.color = new Color(1, 1, 1, 0.18f * fade);
            GUI.DrawTexture(bar, white);
            GUI.color = new Color(1f, 0.8f, 0.18f, fade);
            GUI.DrawTexture(new Rect(bar.x, bar.y, bar.width * Mathf.Clamp01(p), bar.height), white);
            GUI.color = new Color(1, 1, 1, 0.9f * fade);
            GUI.Label(new Rect(0, bar.yMax + 8 * S, W, 34 * S), Loc.T("Yükleniyor") + "  %" + Mathf.RoundToInt(p * 100f), sub);
            GUI.color = new Color(1, 1, 1, 0.7f * fade);
            GUI.Label(new Rect(W * 0.5f - 480 * S, H - 110 * S, 960 * S, 80 * S), Loc.T(Tips[tip]), tipSt);
            GUI.color = new Color(1, 1, 1, 0.4f * fade);
            GUI.Label(new Rect(0, H - 34 * S, W, 28 * S), "ceyo0134", new GUIStyle(sub) { fontSize = Mathf.RoundToInt(15 * S) });
            GUI.color = old;
        }
    }
}
