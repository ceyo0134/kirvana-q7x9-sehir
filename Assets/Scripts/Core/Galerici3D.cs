using System;
using System.Collections.Generic;
using UnityEngine;

namespace Kirvana
{
    /// <summary>
    /// Galerici modunun 3D oyun kismi: kendi dunyasinda yuruyerek gez, pazardan ilan arabalarini incele (ekspertiz), pazarlik et,
    /// satin al ve galeriye sur; vitrindeki arabalari yika/tamir et; kapidan giren musterilerle yuz yuze pazarlik yap.
    /// </summary>
    public partial class Galerici
    {
        class Cust { public GameObject go; public Humanoid h; public Offer o; public int state; public float t; public Vector3 target; }

        bool mini;
        int miniKind, miniCarId;
        Cust miniCust;
        readonly List<Cust> custs = new List<Cust>();
        readonly Dictionary<int, Vehicle> adVeh = new Dictionary<int, Vehicle>();
        readonly Dictionary<int, GameObject> sellers = new Dictionary<int, GameObject>();
        readonly Dictionary<int, Vehicle> pendVeh = new Dictionary<int, Vehicle>();
        readonly System.Random rr = new System.Random();
        int savedTraffic, savedPed;
        float custT = 12f, tgtT;
        Cust nearCust; int nearStockId = -1, nearAdId = -1; bool nearPc;

        // ---------------------------------------------------------------- giris / cikis
        void Enter3D(Game g)
        {
            GaleriDunya.Build();
            if (g.inCar) g.ExitCar(true);
            Gece.forceMin = 13 * 60; Hava.forceState = 0;
            if (Population.I != null) { savedTraffic = Population.I.trafficTarget; savedPed = Population.I.pedTarget; Population.I.trafficTarget = 0; Population.I.pedTarget = 0; }
            if (Missions.I != null) { Missions.I.external = true; Missions.I.ClearTarget(); }
            g.player.Teleport(GaleriDunya.Gate + new Vector3(0f, 0.6f, -6f), 0f);
            g.rig.SnapBehind();
            custT = 8f;
        }

        void Leave3D()
        {
            Gece.forceMin = -1; Hava.forceState = -1;
            if (Population.I != null) { Population.I.trafficTarget = savedTraffic > 0 ? savedTraffic : 24; Population.I.pedTarget = savedPed > 0 ? savedPed : 36; }
            if (Missions.I != null) { Missions.I.external = false; Missions.I.ClearTarget(); }
            foreach (Cust c in custs) if (c.go != null) Destroy(c.go);
            custs.Clear();
            foreach (Vehicle v in adVeh.Values) if (v != null) Destroy(v.gameObject);
            foreach (Vehicle v in pendVeh.Values) if (v != null) Destroy(v.gameObject);
            foreach (GameObject s in sellers.Values) if (s != null) Destroy(s);
            adVeh.Clear(); pendVeh.Clear(); sellers.Clear();
            offers.Clear();
        }

        // test turu icin
        public void DebugSeed()
        {
            for (int i = 0; i < 3 && d.ads.Count > 0; i++) { Car c = d.ads[0]; d.ads.RemoveAt(0); c.pending = false; c.insp = true; c.slot = 0; d.stock.Add(c); }
            while (d.ads.Count < 6) d.ads.Add(RandomCar());
            custT = 0f;
        }
        public void DebugMini(int kind)
        {
            Game g = Game.I;
            if (kind == 0) { CloseMini(g); return; }
            mini = true; miniKind = kind;
            miniCarId = kind == 3 ? d.ads[0].id : d.stock[0].id;
            if (kind == 2 && custs.Count > 0) miniCust = custs[0];
        }
        public int DebugCustomers() { return custs.Count; }

        // ---------------------------------------------------------------- araba durumu gorseli
        void DentCar(Vehicle v, float amount, int seed)
        {
            if (v == null || amount < 0.08f) return;
            System.Random r = new System.Random(seed * 7 + 3);
            CarDents dn = v.GetComponent<CarDents>();
            if (dn == null) dn = v.gameObject.AddComponent<CarDents>();
            int n = Mathf.RoundToInt(amount * 8f);
            for (int k = 0; k < n; k++)
            {
                int t = r.Next(4);
                Vector3 lp, ln;
                if (t < 2) { float sg = t == 0 ? 1f : -1f; lp = new Vector3(sg * 0.9f, 0.75f, Mathf.Lerp(-1.8f, 1.8f, (float)r.NextDouble())); ln = new Vector3(-sg, 0f, 0f); }
                else if (t == 2) { lp = new Vector3(Mathf.Lerp(-0.7f, 0.7f, (float)r.NextDouble()), 0.7f, 2.2f); ln = new Vector3(0f, 0f, -1f); }
                else { lp = new Vector3(Mathf.Lerp(-0.7f, 0.7f, (float)r.NextDouble()), 0.7f, -2.2f); ln = new Vector3(0f, 0f, 1f); }
                dn.Apply(lp, ln, 12f + (float)r.NextDouble() * 12f);
            }
        }

        void Condition(Vehicle v, Car c)
        {
            v.dirt = 1f - c.temiz; v.dirtShown = -1f; Mekanlar.ApplyDirt(v);
            DentCar(v, 1f - c.kaporta, c.id);
        }

        Vehicle VehOf(int id)
        {
            Vehicle v;
            if (shown.TryGetValue(id, out v) && v != null) return v;
            if (pendVeh.TryGetValue(id, out v) && v != null) return v;
            return null;
        }

        void RefreshVisual(Car c, int kind)
        {
            Vehicle v = VehOf(c.id);
            if (v == null) return;
            if (kind == 0) { v.dirt = 0f; v.dirtShown = -1f; Mekanlar.ApplyDirt(v); }
            else if (kind == 1) { CarDents.Repair(v, false); DentCar(v, 1f - c.kaporta, c.id + 99); }
            FX.Smoke(v.transform.position + Vector3.up * 1.2f);
        }

        void OnBought(Car c)
        {
            Vehicle v;
            if (adVeh.TryGetValue(c.id, out v)) { adVeh.Remove(c.id); if (v != null) pendVeh[c.id] = v; }
            GameObject s;
            if (sellers.TryGetValue(c.id, out s)) { sellers.Remove(c.id); if (s != null) Destroy(s); }
        }

        int FreeSlot()
        {
            for (int s = 1; s <= Outskirts_Stalls; s++)
            {
                bool used = false;
                foreach (Car c in d.stock) if (!c.pending && c.slot == s) { used = true; break; }
                if (!used) return s;
            }
            return 1;
        }

        void Deliver(Car c, Vehicle pv, Game g)
        {
            c.pending = false;
            c.slot = FreeSlot();
            pendVeh.Remove(c.id);
            if (g.inCar && g.car == pv) g.ExitCar(true);
            pv.Teleport(GaleriDunya.Stall(c.slot - 1) + Vector3.up * 0.7f, Quaternion.Euler(0f, 180f, 0f));
            if (pv.rb != null) { pv.rb.velocity = Vector3.zero; pv.rb.angularVelocity = Vector3.zero; }
            pv.isParked = true;
            shown[c.id] = pv;
            Say(c.name + " vitrine yerleştirildi!");
            Save();
        }

        // ---------------------------------------------------------------- dongu
        void Update3D(Game g)
        {
            float dt = Time.deltaTime;
            Vector3 pp = g.PlayerPos;
            // pazar: her ilanin arabasi ve saticisi
            for (int i = 0; i < d.ads.Count && i < 6; i++)
            {
                Car c = d.ads[i];
                if (adVeh.ContainsKey(c.id) && adVeh[c.id] != null) continue;
                CarDef def = CarLib.Find(c.model);
                if (def == null) continue;
                Vector3 sp = GaleriDunya.MarketSpot(i);
                Vehicle v = CarLib.Spawn(def, sp + Vector3.up * 0.6f, 270f);
                v.isParked = true;
                Condition(v, c);
                adVeh[c.id] = v;
                GameObject so = new GameObject("satici");
                so.transform.SetParent(GaleriDunya.Root, false);
                so.transform.position = sp + new Vector3(-4.2f, 0f, 0.4f);
                so.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
                Humanoid.Build(so.transform, rr);
                sellers[c.id] = so;
            }
            List<int> stale = new List<int>();
            foreach (KeyValuePair<int, Vehicle> kv in adVeh) if (d.ads.Find(x => x.id == kv.Key) == null) stale.Add(kv.Key);
            foreach (int id in stale)
            {
                if (adVeh[id] != null) Destroy(adVeh[id].gameObject);
                adVeh.Remove(id);
                GameObject s; if (sellers.TryGetValue(id, out s)) { if (s != null) Destroy(s); sellers.Remove(id); }
            }
            // vitrin ve yolda gelen arabalar
            Car pendingCar = null;
            foreach (Car c in d.stock)
            {
                CarDef def = CarLib.Find(c.model);
                if (def == null) continue;
                if (c.pending)
                {
                    Vehicle pv;
                    if (!pendVeh.TryGetValue(c.id, out pv) || pv == null)
                    {
                        pv = CarLib.Spawn(def, GaleriDunya.MarketSpot(0) + Vector3.up * 0.6f, 270f);
                        Condition(pv, c);
                        pendVeh[c.id] = pv;
                    }
                    pendingCar = c;
                    if (Util.FlatDist(pv.transform.position, GaleriDunya.Gate) < 14f && pv.Speed < 7f) Deliver(c, pv, g);
                }
                else
                {
                    if (c.slot <= 0) c.slot = FreeSlot();
                    Vehicle v;
                    if (!shown.TryGetValue(c.id, out v) || v == null)
                    {
                        v = CarLib.Spawn(def, GaleriDunya.Stall(c.slot - 1) + Vector3.up * 0.6f, 180f);
                        v.isParked = true;
                        Condition(v, c);
                        shown[c.id] = v;
                    }
                }
            }
            // hedef isareti: aldigin arabaya git / galeriye sur
            tgtT -= dt;
            if (tgtT <= 0f && Missions.I != null)
            {
                tgtT = 0.5f;
                Vehicle pv = pendingCar != null ? VehOf(pendingCar.id) : null;
                if (pv != null)
                {
                    bool driving = g.inCar && g.car == pv;
                    Missions.I.SetTarget(driving ? GaleriDunya.Gate : pv.transform.position, driving ? 7f : 3f, new Color(0.3f, 0.85f, 1f), true, driving ? Loc.T("Galeriye sür") : Loc.T("Aldığın araba"));
                }
                else Missions.I.ClearTarget();
            }
            UpdateCustomers(g, dt);
            // yakindaki etkilesimler
            nearCust = null; nearStockId = -1; nearAdId = -1;
            float best = 3.8f;
            foreach (Cust cu in custs) if (cu.state == 1 && cu.go != null) { float dd = Util.FlatDist(cu.go.transform.position, pp); if (dd < best) { best = dd; nearCust = cu; } }
            best = 5.8f;
            foreach (Car c in d.stock) { Vehicle v = VehOf(c.id); if (v == null) continue; float dd = Util.FlatDist(v.transform.position, pp); if (dd < best) { best = dd; nearStockId = c.id; } }
            best = 5.8f;
            foreach (KeyValuePair<int, Vehicle> kv in adVeh) { if (kv.Value == null) continue; float dd = Util.FlatDist(kv.Value.transform.position, pp); if (dd < best) { best = dd; nearAdId = kv.Key; } }
            nearPc = Util.FlatDist(GaleriDunya.Pc, pp) < 7f;
        }

        void UpdateCustomers(Game g, float dt)
        {
            int stocked = 0;
            foreach (Car c in d.stock) if (!c.pending) stocked++;
            if (g.state == GameState.Playing) custT -= dt;
            if (custT <= 0f && stocked > 0 && custs.Count < 3)
            {
                custT = UnityEngine.Random.Range(14f, 28f);
                List<Car> pool = d.stock.FindAll(x => !x.pending);
                Car c = pool[UnityEngine.Random.Range(0, pool.Count)];
                int val = Value(c);
                float f = UnityEngine.Random.Range(0.82f, 1.12f) * Mathf.Lerp(1.05f, 0.85f, Mathf.Clamp01((float)c.ask / Mathf.Max(1, val) - 0.9f));
                Offer o = new Offer { carId = c.id, price = Mathf.RoundToInt(val * f / 50f) * 50, who = Who[UnityEngine.Random.Range(0, Who.Length)], patience = UnityEngine.Random.Range(1, 4), t = Time.time };
                offers.Add(o);
                GameObject go = new GameObject("musteri");
                go.transform.SetParent(GaleriDunya.Root, false);
                go.transform.position = GaleriDunya.Door;
                Humanoid h = Humanoid.Build(go.transform, rr);
                custs.Add(new Cust { go = go, h = h, o = o, state = 0, target = GaleriDunya.Stall(c.slot - 1) + new Vector3(0f, 0f, -6.4f) });
                Bildirim.Push("galeri", Loc.T("Müşteri:") + " " + o.who, c.name + " " + Loc.T("arabana bakıyor"), 0);
            }
            for (int i = custs.Count - 1; i >= 0; i--)
            {
                Cust cu = custs[i];
                if (cu.go == null) { custs.RemoveAt(i); continue; }
                if (cu.state < 2 && (!offers.Contains(cu.o) || d.stock.Find(x => x.id == cu.o.carId) == null))
                { offers.Remove(cu.o); cu.state = 2; cu.target = GaleriDunya.Door; }
                Vector3 pos = cu.go.transform.position;
                Vector3 to = cu.target - pos; to.y = 0f;
                float dist = to.magnitude;
                if (cu.state != 1 && dist > 0.5f)
                {
                    Vector3 dir = to / dist;
                    pos += dir * 1.9f * dt; pos.y = 0f;
                    cu.go.transform.position = pos;
                    cu.go.transform.rotation = Quaternion.Slerp(cu.go.transform.rotation, Quaternion.LookRotation(dir), dt * 8f);
                    cu.h.speed = 1.9f;
                }
                else
                {
                    cu.h.speed = 0f;
                    if (cu.state == 0)
                    {
                        cu.state = 1; cu.t = Time.time;
                        Car c = d.stock.Find(x => x.id == cu.o.carId);
                        if (c != null) { Vector3 look = GaleriDunya.Stall(c.slot - 1) - pos; look.y = 0f; if (look.sqrMagnitude > 0.01f) cu.go.transform.rotation = Quaternion.LookRotation(look); }
                    }
                    else if (cu.state == 2) { Destroy(cu.go); custs.RemoveAt(i); continue; }
                }
                if (cu.state == 1 && Time.time - cu.t > 90f && !(mini && miniCust == cu)) offers.Remove(cu.o);
            }
        }

        // ---------------------------------------------------------------- dunyadaki arayuz
        void Tag(Camera cam, Vector3 wp, string text, Color col, float S, float maxD)
        {
            if (cam == null) return;
            Vector3 sp = cam.WorldToScreenPoint(wp);
            if (sp.z < 0.5f || sp.z > maxD) return;
            Rect r = new Rect(sp.x - 130 * S, Screen.height - sp.y - 14 * S, 260 * S, 28 * S);
            GUIStyle st = new GUIStyle(ss) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, fontSize = Mathf.Max(10, (int)(15 * S * Mathf.Clamp(26f / sp.z, 0.6f, 1.2f))) };
            GUI.color = new Color(0, 0, 0, 0.8f); GUI.Label(new Rect(r.x + 1.5f, r.y + 1.5f, r.width, r.height), text, st);
            GUI.color = col; GUI.Label(r, text, st); GUI.color = Color.white;
        }

        void OnGUI3D(Game g, float S, float W, float H)
        {
            Camera cam = g.cam;
            foreach (Car c in d.stock) { Vehicle v = VehOf(c.id); if (v != null) Tag(cam, v.transform.position + Vector3.up * 2.1f, c.name + "  " + Util.Money(c.ask) + (c.pending ? "  (" + Loc.T("yolda") + ")" : ""), c.pending ? new Color(0.5f, 0.9f, 1f) : Color.white, S, 40f); }
            foreach (KeyValuePair<int, Vehicle> kv in adVeh)
            {
                Car c = d.ads.Find(x => x.id == kv.Key);
                if (c != null && kv.Value != null) Tag(cam, kv.Value.transform.position + Vector3.up * 2.1f, c.name + "  " + Util.Money(c.ask), new Color(1f, 0.9f, 0.3f), S, 45f);
            }
            foreach (Cust cu in custs) if (cu.go != null && cu.state == 1) Tag(cam, cu.go.transform.position + Vector3.up * 2.2f, "● " + cu.o.who, new Color(0.4f, 1f, 0.5f), S, 30f);
            Tag(cam, GaleriDunya.Wash + Vector3.up * 7f, Loc.T("YIKAMA"), new Color(0.2f, 0.95f, 0.8f), S, 90f);
            Tag(cam, GaleriDunya.Body + Vector3.up * 7f, Loc.T("KAPORTA / BOYA"), new Color(1f, 0.6f, 0.25f), S, 90f);
            Tag(cam, GaleriDunya.Engine + Vector3.up * 7f, Loc.T("MOTOR ATÖLYESİ"), new Color(1f, 0.9f, 0.3f), S, 90f);
            Tag(cam, GaleriDunya.Pc + Vector3.up * 5f, Loc.T("OFİS"), new Color(0.5f, 0.8f, 1f), S, 70f);
            // sag ust dugmeler
            if (GUI.Button(new Rect(W - 380 * S, 116 * S, 360 * S, 50 * S), Loc.T("GALERİ PANELİ") + (offers.Count > 0 ? "  (" + offers.Count + ")" : ""), bs)) { panel = true; g.SetState(GameState.Paused); }
            if (GUI.Button(new Rect(W - 380 * S, 172 * S, 360 * S, 44 * S), Loc.T("ANA MENÜYE DÖN"), bs)) { Exit(); return; }
            // istasyon islemi: araba istasyonun icindeyken
            if (g.inCar && g.car != null)
            {
                Vehicle gc = g.car;
                Car wc = d.stock.Find(x => VehOf(x.id) == gc);
                if (wc != null && gc.Speed < 3f)
                {
                    Vector3 cp = gc.transform.position;
                    int kind = Util.FlatDist(cp, GaleriDunya.Wash) < 7f ? 0 : Util.FlatDist(cp, GaleriDunya.Body) < 7f ? 1 : Util.FlatDist(cp, GaleriDunya.Engine) < 7f ? 2 : -1;
                    if (kind >= 0)
                    {
                        string[] nm = { "YIKAT", "KAPORTA DÜZELT", "MOTOR TAMİR ET" };
                        Rect sr = new Rect(W * 0.5f - 230 * S, H * 0.60f - 70 * S, 460 * S, 60 * S);
                        if (GUI.Button(sr, Loc.T(nm[kind]) + "  " + Util.Money(WorkPrice(wc, kind)), bs)) Work(wc, kind);
                    }
                }
            }
            // yakindaki islemler
            float by = H * 0.60f; float bw = 440 * S, bh = 56 * S;
            Rect br = new Rect(W * 0.5f - bw / 2f, by, bw, bh);
            if (nearCust != null && GUI.Button(br, Loc.T("KONUŞ:") + " " + nearCust.o.who, bs)) { mini = true; miniKind = 2; miniCust = nearCust; return; }
            if (nearCust != null) br.y += bh + 8 * S;
            Car sc = nearStockId >= 0 ? d.stock.Find(x => x.id == nearStockId) : null;
            if (sc != null && !(g.inCar && g.car == VehOf(sc.id)) && GUI.Button(br, Loc.T("ARABA:") + " " + sc.name, bs)) { mini = true; miniKind = 1; miniCarId = sc.id; return; }
            if (sc != null) br.y += bh + 8 * S;
            Car ac = nearAdId >= 0 ? d.ads.Find(x => x.id == nearAdId) : null;
            if (ac != null && !g.inCar && GUI.Button(br, Loc.T("İLAN:") + " " + ac.name + "  " + Util.Money(ac.ask), bs)) { mini = true; miniKind = 3; miniCarId = ac.id; return; }
            if (ac != null) br.y += bh + 8 * S;
            if (nearPc && !g.inCar && GUI.Button(br, Loc.T("BİLGİSAYAR (ilanlar, vitrin, teklifler)"), bs)) { panel = true; g.SetState(GameState.Paused); }
        }

        int WorkPrice(Car c, int kind)
        {
            int[] price = { 150, Mathf.RoundToInt(Value(c) * 0.08f), Mathf.RoundToInt(Value(c) * 0.12f) };
            return Mathf.Max(100, price[kind]);
        }

        void PlaceInStall(Car c, Game g)
        {
            Vehicle v = VehOf(c.id);
            if (v == null) return;
            if (c.pending) { Deliver(c, v, g); return; }
            if (g.inCar && g.car == v) g.ExitCar(true);
            if (c.slot <= 0) c.slot = FreeSlot();
            v.Teleport(GaleriDunya.Stall(c.slot - 1) + Vector3.up * 0.7f, Quaternion.Euler(0f, 180f, 0f));
            if (v.rb != null) { v.rb.velocity = Vector3.zero; v.rb.angularVelocity = Vector3.zero; }
            v.isParked = true;
        }

        void CloseMini(Game g) { mini = false; miniCust = null; if (g.state == GameState.Paused) g.SetState(GameState.Playing); }

        void MiniGUI(Game g, float S, float W, float H)
        {
            if (g.state == GameState.Playing) g.SetState(GameState.Paused);
            Rect p = new Rect(W * 0.5f - 400 * S, H * 0.5f - 250 * S, 800 * S, 500 * S);
            GUI.color = new Color(0.04f, 0.05f, 0.08f, 0.97f); GUI.DrawTexture(p, Texture2D.whiteTexture); GUI.color = Color.white;
            float x = p.x + 24 * S, y = p.y + 14 * S, w = p.width - 48 * S;
            Car c = null; Offer o = null;
            if (miniKind == 1) c = d.stock.Find(q => q.id == miniCarId);
            else if (miniKind == 3) c = d.ads.Find(q => q.id == miniCarId);
            else if (miniKind == 2 && miniCust != null && offers.Contains(miniCust.o)) { o = miniCust.o; c = d.stock.Find(q => q.id == o.carId); }
            if (c == null) { CloseMini(g); return; }
            GUI.color = new Color(0.3f, 0.85f, 1f); GUI.Label(new Rect(x, y, w, 40 * S), miniKind == 2 ? o.who + "  →  " + c.name : c.name + "  ·  " + (c.km / 1000) + ".000 km", hs); GUI.color = Color.white;
            y += 54 * S;
            CondBars(c, new Rect(x, y, w, 40 * S), S, miniKind != 3 || c.insp);
            y += 52 * S;
            Rect bt = new Rect(x, 0, (w - 20 * S) / 3f, 56 * S);
            if (miniKind == 1)
            {
                GUI.Label(new Rect(x, y, w, 30 * S), Loc.T("Değer:") + " " + Util.Money(Value(c)) + "     " + Loc.T("Maliyet:") + " " + Util.Money(c.paid), ls); y += 36 * S;
                GUI.Label(new Rect(x, y + 6 * S, 300 * S, 36 * S), Loc.T("Etiket:") + " " + Util.Money(c.ask), ls);
                if (GUI.Button(new Rect(x + 320 * S, y, 70 * S, 46 * S), "−", bs)) c.ask = Mathf.Max(500, c.ask - 500);
                if (GUI.Button(new Rect(x + 400 * S, y, 70 * S, 46 * S), "+", bs)) c.ask += 500;
                y += 64 * S;
                GUI.Label(new Rect(x, y, w, 50 * S), Loc.T("Yıkama, kaporta ve motor işleri ayrı istasyonlarda: arabayı sürüp ilgili istasyona götür."), ss); y += 54 * S;
                bt.y = y;
                if (GUI.Button(bt, Loc.T("ARABAYA BİN"), bs)) { Vehicle bv = VehOf(c.id); if (bv != null && !g.inCar) { bv.isParked = false; g.EnterCar(bv); CloseMini(g); return; } }
                bt.x += bt.width + 10 * S; if (GUI.Button(bt, Loc.T("VİTRİNE KOY"), bs)) { PlaceInStall(c, g); CloseMini(g); return; }
                y += 68 * S;
                if (c.pending)
                {
                    if (GUI.Button(new Rect(x, y, w, 56 * S), Loc.T("ÇEKİCİ ÇAĞIR: galeriye getir") + "  " + Util.Money(200), bs))
                    {
                        Vehicle pv = VehOf(c.id);
                        if (d.cash < 200) Say("Kasada yeterli para yok.");
                        else if (pv != null) { d.cash -= 200; Deliver(c, pv, g); }
                    }
                }
            }
            else if (miniKind == 3)
            {
                GUI.Label(new Rect(x, y, w, 30 * S), Loc.T("İstenen:") + " " + Util.Money(c.ask) + "     " + Loc.T("Tahmini değer:") + " " + (c.insp ? "~" + Util.Money(Value(c)) : "?"), ls); y += 40 * S;
                GUI.Label(new Rect(x, y, w, 50 * S), Loc.T("Satıcı: \"Bakın, sağlam araba. Ama ekspertiz yaptırmadan iç yüzünü bilemezsiniz.\""), ss); y += 56 * S;
                bt.y = y;
                if (!c.insp)
                {
                    if (GUI.Button(bt, Loc.T("EKSPERTİZ") + "  " + Util.Money(100), bs))
                    {
                        if (d.cash < 100) Say("Kasada yeterli para yok."); else { d.cash -= 100; c.insp = true; Say("Ekspertiz tamam: motor ve kaporta durumu görünüyor."); }
                    }
                }
                bt.x += bt.width + 10 * S;
                if (GUI.Button(bt, Loc.T("PAZARLIK"), bs))
                {
                    if (c.haggle >= 3) Say("Satıcı: Artık inmem, son sözüm bu.");
                    else
                    {
                        c.haggle++;
                        if (UnityEngine.Random.value < 0.55f - c.haggle * 0.08f) { int cut = Mathf.RoundToInt(c.ask * UnityEngine.Random.Range(0.05f, 0.12f) / 50f) * 50; c.ask = Mathf.Max(500, c.ask - Mathf.Max(50, cut)); Say("Satıcı: Peki, " + Util.Money(c.ask) + " olsun."); }
                        else { Say("Satıcı: Olmaz, bu fiyata başka alıcı var."); if (UnityEngine.Random.value < 0.25f) c.haggle = 3; }
                    }
                }
                bt.x += bt.width + 10 * S;
                if (GUI.Button(bt, Loc.T("SATIN AL") + "  " + Util.Money(c.ask), bs)) { Buy(c); CloseMini(g); return; }
            }
            else
            {
                GUI.Label(new Rect(x, y, w, 30 * S), Loc.T("Teklif:") + " " + Util.Money(o.price) + "     " + Loc.T("Etiket:") + " " + Util.Money(c.ask) + "     " + Loc.T("Maliyet:") + " " + Util.Money(c.paid), ls); y += 40 * S;
                GUI.Label(new Rect(x, y, w, 30 * S), Loc.T("Kâr:") + " " + Util.Money(o.price - c.paid) + "    " + Loc.T("Sabır:") + " " + new string('●', Mathf.Max(0, o.patience)), ss); y += 60 * S;
                bt.y = y;
                if (GUI.Button(bt, Loc.T("KABUL") + "  " + Util.Money(o.price), bs)) { Sell(o, o.price); CloseMini(g); return; }
                bt.x += bt.width + 10 * S; if (GUI.Button(bt, Loc.T("PAZARLIK"), bs)) Counter(o);
                bt.x += bt.width + 10 * S; if (GUI.Button(bt, Loc.T("RED"), bs)) { offers.Remove(o); CloseMini(g); return; }
            }
            if (msgT > 0f) GUI.Label(new Rect(x, p.yMax - 112 * S, w, 34 * S), msg, ls);
            if (GUI.Button(new Rect(p.xMax - 224 * S, p.yMax - 66 * S, 200 * S, 50 * S), Loc.T("KAPAT"), bs)) CloseMini(g);
        }
    }
}
