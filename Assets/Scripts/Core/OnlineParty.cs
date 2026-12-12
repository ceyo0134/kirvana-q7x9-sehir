using System.Collections.Generic;
using Unity.Collections;
using Unity.Networking.Transport;
using UnityEngine;

namespace Kirvana
{
    /// <summary>
    /// Online odada arkadaslarla etkinlikler: Polis-Kacak (bir kisi kacar, digerleri yakalar) ve Drift Kapismasi
    /// (90 sn'de en cok drift puani). Oda sahibi baslatir ve hakemlik yapar (yakalama, sonuclar).
    /// </summary>
    public partial class Online
    {
        public const int PartyNone = 0, PartyChase = 1, PartyDrift = 2;
        public const float HeadStart = 12f, CatchDist = 7f, CatchNeed = 2.5f;
        public const int ChasePrize = 15000, CopPrize = 5000, DriftPrize = 10000;

        public int partyKind;
        public float partyT, partyDur;
        public int kacakId = -1;
        public string kacakName = "";
        public float catchK;                 // 0..1 yakalanma cubugu (oda sahibi hesaplar)
        public float myDrift;
        public float partyResultT;
        public string partyResultTitle = "";
        public readonly List<KeyValuePair<string, float>> partyResults = new List<KeyValuePair<string, float>>();
        float catchT, progT;
        string catcherName = "";
        bool scoreSent;
        readonly Dictionary<int, float> driftScores = new Dictionary<int, float>();
        readonly Dictionary<int, string> driftNames = new Dictionary<int, string>();

        public bool PartyActive { get { return partyKind != PartyNone; } }
        public bool IAmKacak { get { return partyKind == PartyChase && kacakId == myId; } }

        void PartyReset()
        {
            partyKind = PartyNone; partyT = 0f; kacakId = -1; catchK = 0f; catchT = 0f; myDrift = 0f;
            driftScores.Clear(); driftNames.Clear(); scoreSent = false;
        }

        /// <summary>Kacagin su anki konumu (polisin haritasi icin).</summary>
        public bool KacakPos(out Vector3 p)
        {
            p = Vector3.zero;
            if (partyKind != PartyChase) return false;
            if (kacakId == myId) { if (Game.I == null) return false; p = Game.I.PlayerPos; return true; }
            RemotePlayer r;
            if (!remotes.TryGetValue(kacakId, out r) || r.lastT <= 0f) return false;
            p = r.placed ? r.drawPos : r.pos;
            return true;
        }

        List<int> ActiveIds()
        {
            List<int> ids = new List<int> { 0 };
            foreach (RemotePlayer r in remotes.Values)
                if (r.lastT > 0f && Time.unscaledTime - r.lastT < 6f && !ids.Contains(r.id)) ids.Add(r.id);
            return ids;
        }

        string NameOf(int id)
        {
            if (id == myId) return MyName;
            RemotePlayer r;
            return remotes.TryGetValue(id, out r) && !string.IsNullOrEmpty(r.name) ? r.name : "?";
        }

        // ---------------------------------------------------------------- oda sahibi: baslat / durdur
        public string StartChase()
        {
            if (!IsHost) return "Sadece oda sahibi başlatabilir.";
            if (PartyActive || (Race.I != null && Race.I.Active)) return "Önce şu anki etkinlik bitsin.";
            List<int> ids = ActiveIds();
            if (ids.Count < 2) return "Polis-Kaçak için en az 2 kişi lazım.";
            int kid = ids[Random.Range(0, ids.Count)];
            string kn = NameOf(kid);
            float dur = 180f;
            Broadcast(M_EVT, (ref DataStreamWriter w) => { w.WriteByte(1); w.WriteByte((byte)PartyChase); w.WriteFloat(dur); w.WriteInt(kid); WStr(ref w, kn); }, true, -1);
            BeginParty(PartyChase, dur, kid, kn);
            return null;
        }

        public string StartDriftBattle()
        {
            if (!IsHost) return "Sadece oda sahibi başlatabilir.";
            if (PartyActive || (Race.I != null && Race.I.Active)) return "Önce şu anki etkinlik bitsin.";
            float dur = 90f;
            Broadcast(M_EVT, (ref DataStreamWriter w) => { w.WriteByte(1); w.WriteByte((byte)PartyDrift); w.WriteFloat(dur); w.WriteInt(-1); WStr(ref w, ""); }, true, -1);
            BeginParty(PartyDrift, dur, -1, "");
            return null;
        }

        public void StopParty()
        {
            if (!PartyActive) return;
            if (IsHost) Broadcast(M_EVT, (ref DataStreamWriter w) => w.WriteByte(6), true, -1);
            PartyReset();
            AddChat("Etkinlik iptal edildi.");
        }

        void BeginParty(int kind, float dur, int kid, string kname)
        {
            PartyReset();
            partyKind = kind; partyDur = dur; kacakId = kid; kacakName = kname;
            partyResults.Clear(); partyResultT = 0f;
            Game g = Game.I;
            if (Wanted.I != null) Wanted.I.Clear();
            if (Missions.I != null && Missions.I.Busy) Missions.I.Abort();
            if (g == null) return;
            if (g.state != GameState.Playing && g.state != GameState.Dead && g.state != GameState.Busted) g.SetState(GameState.Playing);
            if (kind == PartyChase)
            {
                if (kid == myId)
                {
                    g.Big("KAÇAK SENSİN!", new Color(1f, 0.35f, 0.3f), 2.5f);
                    g.Message("Polisler " + (int)HeadStart + " sn sonra peşine düşecek.\n3 dakika yakalanmazsan +" + Util.Money(ChasePrize) + "!", 5f);
                }
                else
                {
                    g.Big("POLİS SENSİN!", new Color(0.35f, 0.6f, 1f), 2.5f);
                    g.Message(kname + " kaçıyor! Haritada kırmızı K ile görünür.\n" + (int)HeadStart + " sn sonra yakalayabilirsin (yanında 2-3 sn kal).", 5f);
                }
                AddChat("[POLİS-KAÇAK] Kaçak: " + kname + ". 3 dakika!");
            }
            else
            {
                g.Big("DRİFT KAPIŞMASI", new Color(1f, 0.6f, 0.2f), 2.5f);
                g.Message((int)dur + " saniyede en çok drift puanını topla!\nBirinciye +" + Util.Money(DriftPrize), 4.5f);
                AddChat("[DRİFT] Kapışma başladı, " + (int)dur + " saniye!");
            }
            Sfx.UI(Sfx.cash, 0.7f);
        }

        /// <summary>Game.DriftDone cagirir: kapismada puani biriktir.</summary>
        public void OnDrift(float score)
        {
            if (partyKind != PartyDrift || partyT > partyDur) return;
            myDrift += score;
        }

        // ---------------------------------------------------------------- her kare
        void PartyTick(float dt)
        {
            if (partyResultT > 0f) partyResultT -= dt;
            if (!PartyActive) return;
            partyT += dt;
            if (partyKind == PartyChase)
            {
                if (!IsHost)
                {
                    if (partyT > partyDur + 15f) PartyReset();   // oda sahibinden sonuc gelmedi
                    return;
                }
                Vector3 kp;
                if (!KacakPos(out kp)) { EndChase(false, "", "Kaçak oyundan çıktı."); return; }
                if (partyT > HeadStart)
                {
                    float best = 1e9f; string who = "";
                    foreach (int id in ActiveIds())
                    {
                        if (id == kacakId) continue;
                        Vector3 cp;
                        if (id == myId) cp = Game.I != null ? Game.I.PlayerPos : Vector3.zero;
                        else { RemotePlayer r = remotes[id]; cp = r.placed ? r.drawPos : r.pos; }
                        float d = Util.FlatDist(cp, kp) + Mathf.Max(0f, Mathf.Abs(cp.y - kp.y) - 3f);
                        if (d < best) { best = d; who = NameOf(id); }
                    }
                    if (best < CatchDist) { catchT += dt; catcherName = who; }
                    else catchT = Mathf.Max(0f, catchT - dt * 0.6f);
                }
                catchK = Mathf.Clamp01(catchT / CatchNeed);
                progT -= dt;
                if (progT <= 0f)
                {
                    progT = 0.25f;
                    float ck = catchK, pt = partyT;
                    Broadcast(M_EVT, (ref DataStreamWriter w) => { w.WriteByte(2); w.WriteFloat(ck); w.WriteFloat(pt); }, false, -1);
                }
                if (catchT >= CatchNeed) EndChase(true, catcherName, null);
                else if (partyT >= partyDur) EndChase(false, "", null);
            }
            else if (partyKind == PartyDrift)
            {
                if (partyT >= partyDur && !scoreSent)
                {
                    scoreSent = true;
                    float sc = myDrift;
                    if (IsHost) { driftScores[myId] = sc; driftNames[myId] = MyName; }
                    else Send(server, M_EVT, (ref DataStreamWriter w) => { w.WriteByte(4); w.WriteFloat(sc); }, true);
                    Game.I?.Message("Süre bitti! Puanın: " + Mathf.RoundToInt(sc) + "\nSonuçlar geliyor...", 3f);
                }
                if (IsHost && partyT >= partyDur + 4f) SendDriftResults();
                else if (!IsHost && partyT > partyDur + 15f) PartyReset();
            }
        }

        void EndChase(bool caught, string catcher, string why)
        {
            if (!IsHost) return;
            byte c = (byte)(caught ? 1 : (why != null ? 2 : 0));
            Broadcast(M_EVT, (ref DataStreamWriter w) => { w.WriteByte(3); w.WriteByte(c); WStr(ref w, catcher ?? ""); }, true, -1);
            ApplyChaseEnd(c, catcher ?? "");
        }

        void ApplyChaseEnd(byte c, string catcher)
        {
            Game g = Game.I;
            bool me = kacakId == myId;
            string kn = kacakName;
            PartyReset();
            if (g == null) return;
            if (c == 2) { g.Message("Polis-Kaçak bitti: kaçak oyundan çıktı.", 3f); return; }
            bool caught = c == 1;
            if (me)
            {
                if (caught) { g.Big("YAKALANDIN!", new Color(1f, 0.35f, 0.3f), 3f); g.Message(catcher + " seni yakaladı.", 3f); }
                else { g.AddMoney(ChasePrize); g.Big("KAÇTIN! +" + Util.Money(ChasePrize), new Color(0.4f, 1f, 0.5f), 3f); }
            }
            else
            {
                if (caught)
                {
                    int prize = CopPrize + (catcher == MyName ? CopPrize : 0);
                    g.AddMoney(prize);
                    g.Big("KAÇAK YAKALANDI! +" + Util.Money(prize), new Color(0.4f, 0.7f, 1f), 3f);
                }
                else g.Big("KAÇAK KAÇTI!", new Color(1f, 0.6f, 0.3f), 3f);
            }
            AddChat("[POLİS-KAÇAK] " + (caught ? kn + " yakalandı! Yakalayan: " + catcher : kn + " 3 dakika boyunca kaçtı!"));
            Sfx.UI(Sfx.cash, 0.7f);
        }

        void SendDriftResults()
        {
            List<KeyValuePair<int, float>> l = new List<KeyValuePair<int, float>>();
            foreach (KeyValuePair<int, float> kv in driftScores) l.Add(kv);
            l.Sort((a, b) => b.Value.CompareTo(a.Value));
            if (l.Count > 8) l.RemoveRange(8, l.Count - 8);
            List<string> names = new List<string>();
            foreach (KeyValuePair<int, float> kv in l) { string n; names.Add(driftNames.TryGetValue(kv.Key, out n) ? n : NameOf(kv.Key)); }
            Broadcast(M_EVT, (ref DataStreamWriter w) =>
            {
                w.WriteByte(5); w.WriteByte((byte)l.Count);
                for (int i = 0; i < l.Count; i++) { w.WriteInt(l[i].Key); WStr(ref w, names[i]); w.WriteFloat(l[i].Value); }
            }, true, -1);
            List<int> ids = new List<int>(); List<float> sc = new List<float>();
            foreach (KeyValuePair<int, float> kv in l) { ids.Add(kv.Key); sc.Add(kv.Value); }
            ShowDriftResults(ids, names, sc);
        }

        void ShowDriftResults(List<int> ids, List<string> names, List<float> sc)
        {
            PartyReset();
            partyResults.Clear();
            for (int i = 0; i < ids.Count; i++) partyResults.Add(new KeyValuePair<string, float>(names[i], sc[i]));
            partyResultTitle = "DRİFT KAPIŞMASI SONUÇLARI";
            partyResultT = 12f;
            for (int i = 0; i < ids.Count; i++) AddChat("[DRİFT] " + (i + 1) + ". " + names[i] + "  " + Mathf.RoundToInt(sc[i]));
            Game g = Game.I;
            if (g == null) return;
            if (ids.Count > 0 && ids[0] == myId && sc[0] > 0f)
            {
                g.AddMoney(DriftPrize);
                g.Big("DRİFT KRALI SENSİN! +" + Util.Money(DriftPrize), new Color(1f, 0.85f, 0.25f), 3f);
            }
            else if (ids.Count > 0) g.Big("KAZANAN: " + names[0], new Color(1f, 0.85f, 0.25f), 3f);
        }

        // ---------------------------------------------------------------- mesajlar
        void HandleEvt(NetworkConnection con, ref DataStreamReader rd)
        {
            byte op = rd.ReadByte();
            switch (op)
            {
                case 1:
                    {
                        if (IsHost) return;
                        int kind = rd.ReadByte(); float dur = rd.ReadFloat(); int kid = rd.ReadInt(); string kn = RStr(ref rd);
                        BeginParty(kind, dur, kid, kn);
                        break;
                    }
                case 2:
                    {
                        if (IsHost) return;
                        catchK = rd.ReadFloat();
                        float pt = rd.ReadFloat();
                        if (partyKind == PartyChase) partyT = pt;
                        break;
                    }
                case 3:
                    {
                        if (IsHost) return;
                        byte c = rd.ReadByte(); string who = RStr(ref rd);
                        if (partyKind == PartyChase) ApplyChaseEnd(c, who);
                        break;
                    }
                case 4:
                    {
                        if (!IsHost) return;
                        float sc = rd.ReadFloat();
                        int id = IdOf(con); if (id < 0) return;
                        driftScores[id] = Mathf.Clamp(sc, 0f, 1e7f);
                        driftNames[id] = NameOf(id);
                        break;
                    }
                case 5:
                    {
                        if (IsHost) return;
                        int n = rd.ReadByte();
                        List<int> ids = new List<int>(); List<string> names = new List<string>(); List<float> sc = new List<float>();
                        for (int i = 0; i < n; i++) { ids.Add(rd.ReadInt()); names.Add(RStr(ref rd)); sc.Add(rd.ReadFloat()); }
                        ShowDriftResults(ids, names, sc);
                        break;
                    }
                case 6:
                    if (IsHost) return;
                    PartyReset();
                    AddChat("Etkinlik iptal edildi.");
                    break;
            }
        }
    }
}
