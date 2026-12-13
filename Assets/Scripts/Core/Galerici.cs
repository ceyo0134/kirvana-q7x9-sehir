using System;
using System.Collections.Generic;
using Unity.Services.CloudSave;
using UnityEngine;

namespace Kirvana
{
    /// <summary>
    /// Galerici modu (BETA): oyunun icinde ayri bir oyun. Kendi parasi ve ilerlemesi var (ana oyunun parasina dokunmaz).
    /// Ilanlardan ikinci el araba al, yika / kaporta / motor yaptir, vitrine koy, musterilerle pazarlik yapip sat.
    /// Her alim/satimdan sonra kendiliginden kaydeder (hesabin bulutunda ayri anahtar: "galerici").
    /// </summary>
    public class Galerici : MonoBehaviour
    {
        public static Galerici I;
        public static bool Active { get { return I != null && I.active; } }

        [Serializable] public class Car { public string model, name; public float motor, kaporta, temiz; public int km, paid, ask; public int id; }
        [Serializable] public class Offer { public int carId; public int price; public string who; public int patience; public float t; }
        [Serializable] public class Data
        {
            public int ver = 1, cash = 20000, day = 1, sold, profit, nextId = 1;
            public long ts;
            public List<Car> stock = new List<Car>();
            public List<Car> ads = new List<Car>();
        }

        public bool active;
        public static bool PanelOpen { get { return I != null && I.active && I.panel; } }
        public Data d = new Data();
        readonly List<Offer> offers = new List<Offer>();
        bool panel;
        int tab;
        string msg = ""; float msgT;
        float offerT = 15f, dayT;
        readonly Dictionary<int, Vehicle> shown = new Dictionary<int, Vehicle>();
        Vector2 scroll;
        static readonly string[] Who = { "Ahmet Bey", "Zeynep Hanım", "Kerem", "Elif", "Murat Usta", "Ayşe Teyze", "Can", "Deniz", "Burak", "Selin", "Hasan Amca", "Ece" };

        void Awake() { I = this; }

        // ---------------------------------------------------------------- deger
        public static int Value(Car c)
        {
            CarDef def = CarLib.Find(c.model);
            float b = def != null ? Mathf.Max(3000, def.price) : 8000;
            float cond = 0.3f + 0.7f * (c.motor * 0.45f + c.kaporta * 0.35f + c.temiz * 0.2f);
            float kmF = Mathf.Lerp(1f, 0.55f, Mathf.Clamp01(c.km / 300000f));
            return Mathf.RoundToInt(b * cond * kmF / 50f) * 50;
        }

        Car RandomCar()
        {
            System.Random r = new System.Random(Environment.TickCount + d.nextId * 31);
            CarDef def = r.NextDouble() < 0.08 ? CarLib.Heroes[r.Next(CarLib.Heroes.Length)] : CarLib.Civil[r.Next(CarLib.Civil.Length)];
            Car c = new Car { model = def.model, name = def.name, id = d.nextId++ };
            c.motor = (float)Math.Round(0.2 + r.NextDouble() * 0.8, 2);
            c.kaporta = (float)Math.Round(0.15 + r.NextDouble() * 0.85, 2);
            c.temiz = (float)Math.Round(r.NextDouble(), 2);
            c.km = r.Next(5, 320) * 1000;
            c.ask = Mathf.RoundToInt(Value(c) * (0.72f + (float)r.NextDouble() * 0.45f) / 50f) * 50;
            return c;
        }

        void NewAds()
        {
            d.ads.Clear();
            for (int i = 0; i < 6; i++) d.ads.Add(RandomCar());
        }

        // ---------------------------------------------------------------- giris / cikis
        public string Enter()
        {
            Game g = Game.I;
            if (g == null) return "Oyun hazır değil.";
            if (Online.InRoom) return "Galerici modu offline oynanır.";
            LoadLocal();
            active = true;
            if (d.ads.Count == 0) NewAds();
            if (g.state == GameState.Title) g.StartPlay();
            Vector3 p = City.LotCenter + new Vector3(0f, 0.3f, -16f);
            if (g.inCar) g.ExitCar(true);
            g.player.Teleport(p, 0f);
            g.rig.SnapBehind();
            g.Big(Loc.T("GALERİCİ (BETA)"), new Color(0.3f, 0.85f, 1f), 2.5f);
            panel = true;
            CloudLoad();
            return null;
        }

        public void Exit()
        {
            Save();
            active = false; panel = false;
            foreach (Vehicle v in shown.Values) if (v != null) Destroy(v.gameObject);
            shown.Clear();
            offers.Clear();
            if (Game.I != null) Game.I.ToTitle();
        }

        // ---------------------------------------------------------------- kayit
        void LoadLocal()
        {
            string j = PlayerPrefs.GetString("galerici", "");
            if (!string.IsNullOrEmpty(j)) { try { Data x = JsonUtility.FromJson<Data>(j); if (x != null) d = x; } catch { } }
        }

        void Save()
        {
            d.ts = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            string j = JsonUtility.ToJson(d);
            PlayerPrefs.SetString("galerici", j);
            PlayerPrefs.Save();
            CloudSave(j);
        }

        async void CloudSave(string j)
        {
            if (Account.I == null || !Account.I.signedIn) return;
            try { await CloudSaveService.Instance.Data.Player.SaveAsync(new Dictionary<string, object> { { "galerici", j } }); }
            catch (Exception e) { Debug.Log("Galerici bulut kaydi: " + e.Message); }
        }

        async void CloudLoad()
        {
            if (Account.I == null || !Account.I.signedIn) return;
            try
            {
                Dictionary<string, Unity.Services.CloudSave.Models.Item> r = await CloudSaveService.Instance.Data.Player.LoadAsync(new HashSet<string> { "galerici" });
                Unity.Services.CloudSave.Models.Item it;
                if (r != null && r.TryGetValue("galerici", out it))
                {
                    Data x = JsonUtility.FromJson<Data>(it.Value.GetAsString());
                    if (x != null && x.ts > d.ts) { d = x; foreach (Vehicle v in shown.Values) if (v != null) Destroy(v.gameObject); shown.Clear(); }
                }
            }
            catch (Exception e) { Debug.Log("Galerici bulut okuma: " + e.Message); }
        }

        void Say(string m) { msg = Loc.T(m); msgT = 3f; }

        // ---------------------------------------------------------------- islemler
        void Buy(Car c)
        {
            if (d.stock.Count >= Outskirts_Stalls) { Say("Vitrin dolu! Önce araba sat."); return; }
            if (d.cash < c.ask) { Say("Galeri kasasında yeterli para yok."); return; }
            d.cash -= c.ask; c.paid = c.ask; c.ask = Mathf.RoundToInt(Value(c) * 1.15f / 50f) * 50;
            d.ads.Remove(c); d.stock.Add(c);
            Say(c.name + " alındı!");
            Save();
        }

        const int Outskirts_Stalls = 8;

        void Work(Car c, int kind)
        {
            int[] price = { 150, Mathf.RoundToInt(Value(c) * 0.08f), Mathf.RoundToInt(Value(c) * 0.12f) };
            int p = Mathf.Max(100, price[kind]);
            if (d.cash < p) { Say("Kasada yeterli para yok."); return; }
            if (kind == 0 && c.temiz >= 0.99f) { Say("Zaten tertemiz."); return; }
            if (kind == 1 && c.kaporta >= 0.99f) { Say("Kaporta zaten kusursuz."); return; }
            if (kind == 2 && c.motor >= 0.99f) { Say("Motor zaten çok iyi."); return; }
            d.cash -= p; c.paid += p;
            if (kind == 0) c.temiz = 1f; else if (kind == 1) c.kaporta = Mathf.Min(1f, c.kaporta + 0.5f); else c.motor = Mathf.Min(1f, c.motor + 0.5f);
            Say(kind == 0 ? "Yıkandı." : kind == 1 ? "Kaporta düzeltildi." : "Motor tamir edildi.");
            Save();
        }

        void Sell(Offer o, int price)
        {
            Car c = d.stock.Find(x => x.id == o.carId);
            offers.Remove(o);
            if (c == null) return;
            d.cash += price; d.sold++; d.profit += price - c.paid;
            d.stock.Remove(c);
            Vehicle v; if (shown.TryGetValue(c.id, out v) && v != null) Destroy(v.gameObject);
            shown.Remove(c.id);
            Basarim.Add("galeri", 1);
            Say(c.name + " " + Loc.T("satıldı!") + " " + Loc.T("Kâr:") + " " + Util.Money(price - c.paid));
            Save();
        }

        void Counter(Offer o)
        {
            Car c = d.stock.Find(x => x.id == o.carId);
            if (c == null) { offers.Remove(o); return; }
            int want = Mathf.RoundToInt((o.price + c.ask) * 0.5f / 50f) * 50;
            float ratio = (float)want / Mathf.Max(1, Value(c));
            float chance = Mathf.Clamp01(1.25f - ratio) + o.patience * 0.08f;
            if (UnityEngine.Random.value < chance) { Say(o.who + ": " + Loc.T("Tamam, anlaştık!")); Sell(o, want); }
            else
            {
                o.patience--;
                o.price = Mathf.RoundToInt(Mathf.Lerp(o.price, want, 0.35f) / 50f) * 50;
                if (o.patience <= 0) { offers.Remove(o); Say(o.who + ": " + Loc.T("Çok pahalı, vazgeçtim.")); }
                else Say(o.who + ": " + Loc.T("Biraz daha inersen alırım:") + " " + Util.Money(o.price));
            }
        }

        // ---------------------------------------------------------------- dongu
        void Update()
        {
            if (!active) return;
            Game g = Game.I;
            if (g == null) return;
            if (g.state == GameState.Title || Online.InRoom) { active = false; panel = false; return; }
            if (msgT > 0f) msgT -= Time.unscaledDeltaTime;
            // vitrindeki arabalar pazar yerinde dursun
            for (int i = 0; i < d.stock.Count && i < Outskirts_Stalls; i++)
            {
                Car c = d.stock[i];
                Vehicle v;
                if (!shown.TryGetValue(c.id, out v) || v == null)
                {
                    CarDef def = CarLib.Find(c.model);
                    if (def == null) continue;
                    Vector3 sp = City.StallCenter(i) + Vector3.up * 0.6f;
                    v = CarLib.Spawn(def, sp, 180f);
                    v.isParked = true;
                    v.dirt = 1f - c.temiz; v.dirtShown = -1f; Mekanlar.ApplyDirt(v);
                    shown[c.id] = v;
                }
            }
            // musteriler
            if (g.state == GameState.Playing) offerT -= Time.deltaTime;
            if (offerT <= 0f && d.stock.Count > 0)
            {
                offerT = UnityEngine.Random.Range(12f, 25f);
                Car c = d.stock[UnityEngine.Random.Range(0, d.stock.Count)];
                int val = Value(c);
                float f = UnityEngine.Random.Range(0.82f, 1.12f) * Mathf.Lerp(1.05f, 0.85f, Mathf.Clamp01((float)c.ask / Mathf.Max(1, val) - 0.9f));
                Offer o = new Offer { carId = c.id, price = Mathf.RoundToInt(val * f / 50f) * 50, who = Who[UnityEngine.Random.Range(0, Who.Length)], patience = UnityEngine.Random.Range(1, 4), t = Time.time };
                offers.Add(o);
                if (offers.Count > 6) offers.RemoveAt(0);
                Bildirim.Push("galeri", Loc.T("Müşteri:") + " " + o.who, c.name + " " + Loc.T("için") + " " + Util.Money(o.price) + " " + Loc.T("teklif etti"), 0);
            }
            dayT += Time.deltaTime;
            if (dayT > 300f) { dayT = 0f; d.day++; NewAds(); Say("Yeni gün: yeni ilanlar geldi!"); Save(); }
        }

        // ---------------------------------------------------------------- arayuz
        GUIStyle bs, ls, ss, hs;

        static void Bar(Rect r, float v, Color c)
        {
            GUI.color = new Color(1, 1, 1, 0.12f); GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = c; GUI.DrawTexture(new Rect(r.x, r.y, r.width * Mathf.Clamp01(v), r.height), Texture2D.whiteTexture);
            GUI.color = Color.white;
        }

        void OnGUI()
        {
            if (!active) return;
            GUI.depth = -10;
            Game g = Game.I;
            if (g == null || (g.state != GameState.Playing && !panel) || Hud.hideAll) return;
            float S = Screen.height / 720f, W = Screen.width, H = Screen.height;
            if (bs == null || bs.fontSize != (int)(18 * S * Ayarlar.TextScale))
            {
                bs = new GUIStyle(GUI.skin.button) { fontSize = (int)(18 * S * Ayarlar.TextScale), fontStyle = FontStyle.Bold };
                ls = new GUIStyle(GUI.skin.label) { fontSize = (int)(18 * S * Ayarlar.TextScale), fontStyle = FontStyle.Bold };
                ss = new GUIStyle(GUI.skin.label) { fontSize = (int)(14 * S * Ayarlar.TextScale), wordWrap = true };
                hs = new GUIStyle(GUI.skin.label) { fontSize = (int)(30 * S), fontStyle = FontStyle.Bold };
            }
            // ust bilgi
            GUI.color = new Color(0, 0, 0, 0.6f); GUI.DrawTexture(new Rect(W - 380 * S, 70 * S, 360 * S, 40 * S), Texture2D.whiteTexture); GUI.color = Color.white;
            GUI.Label(new Rect(W - 370 * S, 74 * S, 350 * S, 34 * S), Loc.T("GALERİ KASASI:") + " " + Util.Money(d.cash), ls);
            if (!panel)
            {
                if (GUI.Button(new Rect(W - 380 * S, 116 * S, 360 * S, 54 * S), Loc.T("GALERİ PANELİ") + (offers.Count > 0 ? "  (" + offers.Count + ")" : ""), bs)) { panel = true; g.SetState(GameState.Paused); }
                if (msgT > 0f) GUI.Label(new Rect(W * 0.5f - 300 * S, H * 0.2f, 600 * S, 40 * S), msg, ls);
                return;
            }
            if (g.state == GameState.Playing) g.SetState(GameState.Paused);
            Rect p = new Rect(W * 0.5f - 560 * S, 20 * S, 1120 * S, H - 40 * S);
            GUI.color = new Color(0.04f, 0.05f, 0.08f, 0.97f); GUI.DrawTexture(p, Texture2D.whiteTexture); GUI.color = Color.white;
            GUI.color = new Color(0.3f, 0.85f, 1f); GUI.Label(new Rect(p.x + 20 * S, p.y + 8 * S, 600 * S, 44 * S), "GALERİCİ  ·  BETA", hs); GUI.color = Color.white;
            GUI.Label(new Rect(p.x + 20 * S, p.y + 50 * S, 900 * S, 30 * S), Loc.T("Kasa:") + " " + Util.Money(d.cash) + "    " + Loc.T("Gün:") + " " + d.day + "    " + Loc.T("Satılan:") + " " + d.sold + "    " + Loc.T("Toplam kâr:") + " " + Util.Money(d.profit), ls);
            string[] tabs = { "İLANLAR", "VİTRİN (" + d.stock.Count + "/8)", "MÜŞTERİLER (" + offers.Count + ")" };
            float tw = 240 * S;
            for (int i = 0; i < 3; i++)
            {
                Rect tr = new Rect(p.x + 20 * S + i * (tw + 10 * S), p.y + 88 * S, tw, 48 * S);
                if (tab == i) { GUI.color = new Color(0.3f, 0.85f, 1f); GUI.DrawTexture(new Rect(tr.x - 3 * S, tr.y - 3 * S, tr.width + 6 * S, tr.height + 6 * S), Texture2D.whiteTexture); GUI.color = Color.white; }
                if (GUI.Button(tr, Loc.T(tabs[i]), bs)) { tab = i; scroll = Vector2.zero; }
            }
            if (GUI.Button(new Rect(p.xMax - 260 * S, p.y + 12 * S, 240 * S, 50 * S), Loc.T("OYNA (VİTRİNE BAK)"), bs)) { panel = false; g.SetState(GameState.Playing); return; }
            Rect area = new Rect(p.x + 20 * S, p.y + 148 * S, p.width - 40 * S, p.height - 230 * S);
            float rowH = 96 * S;
            if (tab == 0)
            {
                Rect content = new Rect(0, 0, area.width - 24 * S, d.ads.Count * rowH);
                scroll = GUI.BeginScrollView(area, scroll, content);
                for (int i = 0; i < d.ads.Count; i++)
                {
                    Car c = d.ads[i];
                    Rect r = new Rect(0, i * rowH, content.width, rowH - 8 * S);
                    GUI.color = new Color(1, 1, 1, 0.06f); GUI.DrawTexture(r, Texture2D.whiteTexture); GUI.color = Color.white;
                    GUI.Label(new Rect(r.x + 12 * S, r.y + 6 * S, 420 * S, 30 * S), c.name + "  ·  " + (c.km / 1000) + ".000 km", ls);
                    CondBars(c, new Rect(r.x + 12 * S, r.y + 42 * S, 420 * S, 40 * S), S);
                    GUI.Label(new Rect(r.x + 470 * S, r.y + 10 * S, 300 * S, 30 * S), Loc.T("İstenen:") + " " + Util.Money(c.ask), ls);
                    GUI.Label(new Rect(r.x + 470 * S, r.y + 44 * S, 300 * S, 30 * S), Loc.T("Tahmini değer:") + " ~" + Util.Money(Value(c)), ss);
                    if (GUI.Button(new Rect(r.xMax - 170 * S, r.y + 18 * S, 160 * S, 52 * S), Loc.T("SATIN AL"), bs)) { Buy(c); break; }
                }
                GUI.EndScrollView();
            }
            else if (tab == 1)
            {
                Rect content = new Rect(0, 0, area.width - 24 * S, Mathf.Max(1, d.stock.Count) * rowH);
                scroll = GUI.BeginScrollView(area, scroll, content);
                if (d.stock.Count == 0) GUI.Label(new Rect(0, 0, content.width, 40 * S), Loc.T("Vitrin boş. İlanlardan araba al."), ls);
                for (int i = 0; i < d.stock.Count; i++)
                {
                    Car c = d.stock[i];
                    Rect r = new Rect(0, i * rowH, content.width, rowH - 8 * S);
                    GUI.color = new Color(1, 1, 1, 0.06f); GUI.DrawTexture(r, Texture2D.whiteTexture); GUI.color = Color.white;
                    GUI.Label(new Rect(r.x + 12 * S, r.y + 6 * S, 380 * S, 30 * S), c.name + "  ·  " + Loc.T("Değer:") + " " + Util.Money(Value(c)), ls);
                    CondBars(c, new Rect(r.x + 12 * S, r.y + 42 * S, 380 * S, 40 * S), S);
                    GUI.Label(new Rect(r.x + 410 * S, r.y + 6 * S, 260 * S, 30 * S), Loc.T("Etiket:") + " " + Util.Money(c.ask), ls);
                    if (GUI.Button(new Rect(r.x + 410 * S, r.y + 44 * S, 60 * S, 40 * S), "−", bs)) c.ask = Mathf.Max(500, c.ask - 500);
                    if (GUI.Button(new Rect(r.x + 476 * S, r.y + 44 * S, 60 * S, 40 * S), "+", bs)) c.ask += 500;
                    float bx = r.xMax - 3 * 150 * S;
                    if (GUI.Button(new Rect(bx, r.y + 18 * S, 140 * S, 52 * S), Loc.T("YIKA"), bs)) Work(c, 0);
                    if (GUI.Button(new Rect(bx + 150 * S, r.y + 18 * S, 140 * S, 52 * S), Loc.T("KAPORTA"), bs)) Work(c, 1);
                    if (GUI.Button(new Rect(bx + 300 * S, r.y + 18 * S, 140 * S, 52 * S), Loc.T("MOTOR"), bs)) Work(c, 2);
                }
                GUI.EndScrollView();
            }
            else
            {
                Rect content = new Rect(0, 0, area.width - 24 * S, Mathf.Max(1, offers.Count) * rowH);
                scroll = GUI.BeginScrollView(area, scroll, content);
                if (offers.Count == 0) GUI.Label(new Rect(0, 0, content.width, 60 * S), Loc.T("Henüz teklif yok. Vitrinde araba olunca müşteriler gelir."), ls);
                for (int i = 0; i < offers.Count; i++)
                {
                    Offer o = offers[i];
                    Car c = d.stock.Find(x => x.id == o.carId);
                    if (c == null) continue;
                    Rect r = new Rect(0, i * rowH, content.width, rowH - 8 * S);
                    GUI.color = new Color(1, 1, 1, 0.06f); GUI.DrawTexture(r, Texture2D.whiteTexture); GUI.color = Color.white;
                    GUI.Label(new Rect(r.x + 12 * S, r.y + 6 * S, 560 * S, 30 * S), o.who + "  →  " + c.name, ls);
                    GUI.Label(new Rect(r.x + 12 * S, r.y + 42 * S, 560 * S, 30 * S), Loc.T("Teklif:") + " " + Util.Money(o.price) + "   (" + Loc.T("etiket") + " " + Util.Money(c.ask) + ", " + Loc.T("maliyet") + " " + Util.Money(c.paid) + ")", ss);
                    float bx = r.xMax - 3 * 160 * S;
                    if (GUI.Button(new Rect(bx, r.y + 18 * S, 150 * S, 52 * S), Loc.T("KABUL"), bs)) { Sell(o, o.price); break; }
                    if (GUI.Button(new Rect(bx + 160 * S, r.y + 18 * S, 150 * S, 52 * S), Loc.T("PAZARLIK"), bs)) { Counter(o); break; }
                    if (GUI.Button(new Rect(bx + 320 * S, r.y + 18 * S, 150 * S, 52 * S), Loc.T("RED"), bs)) { offers.Remove(o); break; }
                }
                GUI.EndScrollView();
            }
            if (msgT > 0f) GUI.Label(new Rect(p.x + 20 * S, p.yMax - 76 * S, p.width - 300 * S, 30 * S), msg, ls);
            if (GUI.Button(new Rect(p.xMax - 260 * S, p.yMax - 70 * S, 240 * S, 54 * S), Loc.T("ANA MENÜYE DÖN"), bs)) Exit();
            if (GUI.Button(new Rect(p.xMax - 520 * S, p.yMax - 70 * S, 240 * S, 54 * S), Loc.T("GÜNÜ BİTİR"), bs)) { dayT = 0f; d.day++; NewAds(); Say("Yeni gün: yeni ilanlar geldi!"); Save(); }
        }

        void CondBars(Car c, Rect r, float S)
        {
            string[] n = { "Motor", "Kaporta", "Temizlik" };
            float[] v = { c.motor, c.kaporta, c.temiz };
            float w = r.width / 3f;
            for (int i = 0; i < 3; i++)
            {
                GUI.Label(new Rect(r.x + i * w, r.y, w, 18 * S), Loc.T(n[i]), ss);
                Bar(new Rect(r.x + i * w, r.y + 22 * S, w - 12 * S, 10 * S), v[i], Color.Lerp(new Color(1f, 0.3f, 0.2f), new Color(0.3f, 0.95f, 0.4f), v[i]));
            }
        }
    }
}
