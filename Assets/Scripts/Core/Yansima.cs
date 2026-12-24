using System.Collections.Generic;
using UnityEngine;

namespace Kirvana
{
    /// <summary>
    /// Islak yol yansimasi: yagmurda (ve yagmurdan sonra bir sure) yol/asfalt yuzeyleri koyulasir, parlak olur ve
    /// ortam yansima haritasini (binalar, gokyuzu, sokak lambalari) aynalar. Sadece malzeme ozellikleri degisir: bedava.
    /// </summary>
    public class Yansima : MonoBehaviour
    {
        class Wet { public Material m; public Color baseC; public float baseS, baseM; }
        readonly List<Wet> wets = new List<Wet>();
        float wet;       // 0 kuru, 1 sirsiklam
        float last = -1f;

        void Start()
        {
            Add(Mats.Tex("road", Color.white, 0.34f));
            Add(Mats.Tex("asphalt", Color.white, 0.3f));
            Add(Mats.Tex("asphalt", new Color(0.8f, 0.8f, 0.82f), 0.3f));
        }

        void Add(Material m)
        {
            if (m == null) return;
            for (int i = 0; i < wets.Count; i++) if (wets[i].m == m) return;
            Wet w = new Wet();
            w.m = m; w.baseC = m.color;
            w.baseS = m.HasProperty("_Glossiness") ? m.GetFloat("_Glossiness") : 0.3f;
            w.baseM = m.HasProperty("_Metallic") ? m.GetFloat("_Metallic") : 0f;
            wets.Add(w);
        }

        void Update()
        {
            // yagmur gelince hizli islanir, dinince yavas kurur
            float target = Mathf.Clamp01(Hava.Rain * 1.6f);
            wet = Mathf.MoveTowards(wet, target, Time.unscaledDeltaTime * (target > wet ? 0.35f : 0.02f));
            if (Mathf.Abs(wet - last) < 0.01f) return;
            last = wet;
            Goruntu.Islak(wet);   // su birikintileri golgelendiricide (Ceyo/Standart _YOL)
            for (int i = 0; i < wets.Count; i++)
            {
                Wet w = wets[i];
                w.m.color = Color.Lerp(w.baseC, w.baseC * 0.72f, wet);
                w.m.SetFloat("_Glossiness", Mathf.Lerp(w.baseS, 0.74f, wet));
                w.m.SetFloat("_Metallic", Mathf.Lerp(w.baseM, 0.12f, wet));
            }
        }
    }
}
