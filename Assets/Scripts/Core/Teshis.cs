using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Unity.Profiling;

namespace Kirvana
{
    /// <summary>
    /// Performans teshisi: oyunda sirayla ozellikleri kapatip FPS olcer; hangisi yavaslatiyor gosterir.
    /// Ayarlar > Grafik > PERFORMANS TESHISI. Sonuc ekraninin goruntusunu al.
    /// </summary>
    public class Teshis : MonoBehaviour
    {
        public static Teshis I;
        public static bool running;
        readonly List<string> names = new List<string>();
        readonly List<float> fps = new List<float>();
        readonly List<string> info = new List<string>();
        string status = "";
        bool done;

        public static void Begin()
        {
            if (running || Game.I == null) return;
            if (I == null) I = Game.I.gameObject.AddComponent<Teshis>();
            I.StartCoroutine(I.Run());
        }

        IEnumerator Measure(string n)
        {
            status = n + "...";
            yield return null;
            float t = 0f; int c = 0; float t0 = Time.realtimeSinceStartup;
            yield return new WaitForSecondsRealtime(0.6f);
            t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 2.5f) { c++; yield return null; }
            t = Time.realtimeSinceStartup - t0;
            names.Add(n); fps.Add(c / Mathf.Max(0.01f, t));
            info.Add(Stat());
        }

        ProfilerRecorder rBatch, rSet, rTri;
        string Stat()
        {
            try
            {
                if (!rBatch.Valid) { rBatch = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Batches Count"); rSet = ProfilerRecorder.StartNew(ProfilerCategory.Render, "SetPass Calls Count"); rTri = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Triangles Count"); return ""; }
                return " [" + rBatch.LastValue + " batch, " + rSet.LastValue + " setpass, " + (rTri.LastValue / 1000) + "k ucgen]";
            }
            catch (System.Exception) { return ""; }
        }

        IEnumerator Run()
        {
            running = true; done = false; names.Clear(); fps.Clear(); info.Clear();
            Game g = Game.I;
            Hud.menuPage = 0;
            g.SetState(GameState.Playing);
            Application.targetFrameRate = 240; QualitySettings.vSyncCount = 0;
            int q = Game.QualityLevel();
            yield return new WaitForSecondsRealtime(1f);
            Stat(); yield return new WaitForSecondsRealtime(0.5f);
            yield return Measure("1) Mevcut ayar");
            QualitySettings.shadows = ShadowQuality.Disable; yield return Measure("2) Golge kapali");
            g.ApplyQuality(q);
            QualitySettings.antiAliasing = 0; yield return Measure("3) MSAA kapali");
            g.ApplyQuality(q);
            Camera cam = g.cam; float far = cam.farClipPlane;
            cam.farClipPlane = 80f; yield return Measure("4) Gorus mesafesi 80 m");
            cam.farClipPlane = far;
            g.SetResPublic(0.4f); yield return Measure("5) Cozunurluk %40");
            g.ApplyQuality(q);
            Hud.hideAll = true; yield return Measure("6) Arayuz (HUD) gizli");
            Hud.hideAll = false;
            // trafik + yayalar kapali
            List<GameObject> off = new List<GameObject>();
            foreach (Vehicle v in new List<Vehicle>(Vehicle.All)) if (v != null && v != g.car && v.gameObject.activeSelf) { v.gameObject.SetActive(false); off.Add(v.gameObject); }
            foreach (Person p in FindObjectsOfType<Person>()) if (p != null && p.gameObject != g.player.gameObject && p.gameObject.activeSelf) { p.gameObject.SetActive(false); off.Add(p.gameObject); }
            yield return Measure("7) Trafik + yaya kapali");
            foreach (GameObject o in off) if (o != null) o.SetActive(true);
            Renderer[] pr = g.car != null ? g.car.GetComponentsInChildren<Renderer>() : new Renderer[0];
            foreach (Renderer r in pr) r.enabled = false;
            yield return Measure("8) Oyuncu arabasi gizli");
            foreach (Renderer r in pr) if (r != null) r.enabled = true;
            cam.enabled = false; yield return Measure("9) Kamera kapali (sadece kod)");
            cam.enabled = true;
            g.ApplyQuality(q);
            Application.targetFrameRate = PlayerPrefs.GetInt("fps", 90);
            status = "";
            done = true;
        }

        void OnGUI()
        {
            if (!running) return;
            float S = Screen.height / 720f;
            GUI.depth = -100;
            GUIStyle st = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(24 * S), fontStyle = FontStyle.Bold };
            st.normal.textColor = Color.white;
            Rect r = new Rect(Screen.width * 0.5f - 420 * S, 20 * S, 840 * S, 60 * S + 36 * S * (names.Count + 2));
            GUI.color = new Color(0, 0, 0, 0.8f); GUI.DrawTexture(r, Texture2D.whiteTexture); GUI.color = Color.white;
            float y = r.y + 8 * S;
            GUI.Label(new Rect(r.x + 12 * S, y, r.width, 36 * S), "PERFORMANS TESHISI  (kalite " + Game.QualityLevel() + ")", st); y += 40 * S;
            for (int i = 0; i < names.Count; i++)
            {
                st.normal.textColor = i == 0 ? Color.yellow : (fps[i] > fps[0] * 1.3f ? Color.green : Color.white);
                GUI.Label(new Rect(r.x + 12 * S, y, r.width, 36 * S), names[i] + ":  " + fps[i].ToString("0") + " FPS" + (i < info.Count ? info[i] : ""), st); y += 34 * S;
            }
            st.normal.textColor = Color.cyan;
            if (!done) GUI.Label(new Rect(r.x + 12 * S, y, r.width, 36 * S), status, st);
            else if (GUI.Button(new Rect(r.x + 12 * S, y, 300 * S, 50 * S), "KAPAT")) running = false;
        }
    }
}
