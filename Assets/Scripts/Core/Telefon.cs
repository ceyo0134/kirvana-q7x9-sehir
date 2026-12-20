using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Kirvana
{
    /// <summary>
    /// ZipHat operatoru ve telefon: dakika/SMS paketleri, SMS (paketsiz 20 Cenox, gonderen oder),
    /// sesli arama (arayan oder: paketsiz dakikasi 100 Cenox), aramalari kapatma, engelleme.
    /// Sesli konusma Unity Vivox ile (Sesli.cs).
    /// </summary>
    public class Telefon : MonoBehaviour
    {
        public static Telefon I;
        public static Rect cardRect = new Rect(-1, -1, 0, 0);
        public const int SmsPrice = 20, MinutePrice = 100;

        public class Paket { public string name; public int min, sms, price; public bool unlimited; }
        public static readonly Paket[] Paketler =
        {
            new Paket { name = "ZıpMini", min = 10, sms = 50, price = 1500 },
            new Paket { name = "ZıpOrta", min = 50, sms = 250, price = 6000 },
            new Paket { name = "ZıpMega", min = 200, sms = 1000, price = 20000 },
            new Paket { name = "ZıpSınırsız (1 gün)", unlimited = true, price = 30000 },
            new Paket { name = "100 SMS", sms = 100, price = 1500 },
        };

        // ---------------------------------------------------------------- bakiye
        public static float Seconds { get { return PlayerPrefs.GetFloat("zip_sn", 0f); } set { PlayerPrefs.SetFloat("zip_sn", Mathf.Max(0f, value)); } }
        public static int Sms { get { return PlayerPrefs.GetInt("zip_sms", 0); } set { PlayerPrefs.SetInt("zip_sms", Mathf.Max(0, value)); } }
        /// <summary>Sinirsiz paket bitis zamani (unix saniye).</summary>
        public static long UnlimitedUntil { get { long v; return long.TryParse(PlayerPrefs.GetString("zip_sinirsiz", "0"), out v) ? v : 0; } set { PlayerPrefs.SetString("zip_sinirsiz", value.ToString()); } }
        public static bool Unlimited { get { return Now() < UnlimitedUntil; } }
        public static bool CallsOn { get { return PlayerPrefs.GetInt("zip_arama", 1) == 1; } set { PlayerPrefs.SetInt("zip_arama", value ? 1 : 0); PlayerPrefs.Save(); } }
        public static long Now() { return DateTimeOffset.UtcNow.ToUnixTimeSeconds(); }

        public static string Buy(int i)
        {
            Game g = Game.I;
            if (g == null || i < 0 || i >= Paketler.Length) return null;
            Paket p = Paketler[i];
            if (g.money < p.price) return Loc.T("Yetersiz Cenox!") + " (" + Util.Money(p.price) + ")";
            g.money -= p.price;
            if (p.unlimited) UnlimitedUntil = Math.Max(Now(), UnlimitedUntil) + 86400;
            Seconds += p.min * 60f;
            Sms += p.sms;
            PlayerPrefs.Save();
            if (Account.I != null) Account.I.MarkDirty();
            return Loc.T(p.name) + " " + Loc.T("paketi yüklendi!");
        }

        static void LowWarn()
        {
            if (Unlimited) return;
            int m = Mathf.CeilToInt(Seconds / 60f);
            if (Seconds > 0f && (m == 5 || m == 1)) Bildirim.Push("ziphat", "ZıpHat", Loc.T("Son") + " " + m + " " + Loc.T("dakikanız kaldı."), 14);
        }

        // ---------------------------------------------------------------- SMS kayitlari (sadece bu cihazda)
        [Serializable] public class Sm { public bool me; public string text; public long ts; }
        [Serializable] public class Conv { public string id, name; public List<Sm> m = new List<Sm>(); public long last; }
        [Serializable] class Store { public List<Conv> c = new List<Conv>(); }
        Store store;
        static string StorePath { get { return Path.Combine(Application.persistentDataPath, "mesajlar.json"); } }

        public List<Conv> Convs { get { Load(); return store.c; } }

        void Load()
        {
            if (store != null) return;
            try { store = File.Exists(StorePath) ? JsonUtility.FromJson<Store>(File.ReadAllText(StorePath)) : null; } catch { store = null; }
            if (store == null) store = new Store();
        }

        void SaveStore()
        {
            try { File.WriteAllText(StorePath, JsonUtility.ToJson(store)); } catch (Exception e) { Debug.Log("Mesajlar kaydedilemedi: " + e.Message); }
        }

        public Conv GetConv(string id, string name, bool create)
        {
            Load();
            foreach (Conv c in store.c) if (c.id == id) { if (!string.IsNullOrEmpty(name)) c.name = name; return c; }
            if (!create) return null;
            Conv n = new Conv { id = id, name = name ?? "?" };
            store.c.Insert(0, n);
            if (store.c.Count > 40) store.c.RemoveAt(store.c.Count - 1);
            return n;
        }

        void AddSm(Conv c, bool me, string text)
        {
            c.m.Add(new Sm { me = me, text = text, ts = Now() });
            if (c.m.Count > 60) c.m.RemoveAt(0);
            c.last = Now();
            store.c.Remove(c); store.c.Insert(0, c);
            SaveStore();
        }

        /// <summary>SMS gonder. Paket yoksa 20 Cenox gonderenden duser. Hata metni ya da null.</summary>
        public string SendSms(string toId, string name, string text)
        {
            text = (text ?? "").Trim();
            if (text.Length == 0) return "Mesaj boş.";
            if (text.Length > 300) text = text.Substring(0, 300);
            if (Account.I == null || !Account.I.signedIn) return "Mesaj için önce Hesap'tan giriş yap.";
            if (Kurucu.Muted("sms")) return Kurucu.MuteText;
            Game g = Game.I;
            bool paid = false;
            if (!Unlimited)
            {
                if (Sms > 0) { }
                else if (g != null && g.money >= SmsPrice) paid = true;
                else return Loc.T("Yetersiz Cenox!") + " (" + Loc.T("SMS") + " " + Util.Money(SmsPrice) + ")";
            }
            if (!Arkadas.Send(toId, new ZMsg { t = "sms", a = Kufur.Temizle(text) })) return "Gönderilemedi: kişi çevrimdışı. (Ücret alınmadı)";
            if (!Unlimited)
            {
                if (paid) g.money -= SmsPrice;
                else
                {
                    Sms = Sms - 1;
                    if (Sms == 10 || Sms == 1) Bildirim.Push("ziphat", "ZıpHat", Loc.T("Son") + " " + Sms + " " + Loc.T("SMS'iniz kaldı."), 14);
                }
            }
            PlayerPrefs.Save();
            AddSm(GetConv(toId, name, true), true, Kufur.Temizle(text));
            Basarim.Add("sms", 1);
            return null;
        }

        // ---------------------------------------------------------------- arama durumu
        public enum CallState { Idle, Outgoing, Incoming, Active }
        public CallState call;
        public string callId = "", callName = "", channel = "", callMsg = "";
        public string rxInfo = ""; public int rxCount;   // teshis: son gelen kontrol mesaji
        public bool callerPays;          // ben aradiysam ben oderim
        public float callT, ringT, billT;
        public bool muted, speaker = true;
        float msgT;

        void Awake() { I = this; Arkadas.OnMsg += OnMsg; Sesli.PeerJoined += OnPeerJoined; }
        void OnDestroy() { Arkadas.OnMsg -= OnMsg; Sesli.PeerJoined -= OnPeerJoined; }

        /// <summary>Karsi taraf ses kanalina girdi: "kabul" mesaji gelmemis olsa bile aramayi ac.</summary>
        void OnPeerJoined(string ch)
        {
            if (call == CallState.Outgoing && ch == channel) { rxInfo = "ses kanalina girdi"; StartActive(); }
        }

        public string Dial(string id, string name)
        {
            if (call != CallState.Idle) return "Zaten bir aramadasın.";
            if (Account.I == null || !Account.I.signedIn) return "Arama için önce Hesap'tan giriş yap.";
            if (Kurucu.Muted("arama")) return Kurucu.MuteText;
            if (!Unlimited && Seconds < 1f && (Game.I == null || Game.I.money < MinutePrice))
                return Loc.T("Yetersiz Cenox!") + " " + Loc.T("Dakika paketi al ya da en az") + " " + Util.Money(MinutePrice) + " " + Loc.T("biriktir.");
            if (Arkadas.IsBlocked(id)) return "Bu kişiyi engelledin.";
            channel = "zc" + Guid.NewGuid().ToString("N").Substring(0, 12);
            if (!Arkadas.Send(id, new ZMsg { t = "call", a = channel })) return "Aranamadı: kişi çevrimdışı.";
            call = CallState.Outgoing; callId = id; callName = name; callerPays = true; ringT = 0f; callT = 0f; billT = 0f;
            callMsg = "Çalıyor...";
            Sesli.Listen(channel);
            return null;
        }

        public void Answer()
        {
            if (call != CallState.Incoming) return;
            if (!Arkadas.SendCtl(callId, new ZMsg { t = "acc", a = channel })) { EndCall("Bağlantı kurulamadı, tekrar dene.", false); return; }
            StartActive();
        }

        public void Reject()
        {
            if (call == CallState.Incoming) Arkadas.SendCtl(callId, new ZMsg { t = "rej", a = channel });
            EndCall(null, false);
        }

        public void HangUp()
        {
            if (call == CallState.Idle) return;
            Arkadas.SendCtl(callId, new ZMsg { t = "end", a = channel });
            EndCall("Arama bitti.", false);
        }

        void StartActive()
        {
            call = CallState.Active; callT = 0f; billT = 0f; muted = false;
            callMsg = "";
            Sesli.Join(channel);
            if (callerPays && !Bill()) { HangUp(); }
        }

        /// <summary>Dakika basi ucret: once paket dakikasi, yoksa 100 Cenox.</summary>
        bool Bill()
        {
            if (Unlimited) return true;
            if (Seconds >= 1f) { Seconds = Seconds - 60f; LowWarn(); PlayerPrefs.Save(); return true; }
            Game g = Game.I;
            if (g != null && g.money >= MinutePrice) { g.money -= MinutePrice; return true; }
            ShowMsg("Bakiyen bitti, arama kapandı.");
            return false;
        }

        void EndCall(string why, bool missed)
        {
            if (call == CallState.Active || call == CallState.Outgoing) Sesli.Leave();
            if (missed && !string.IsNullOrEmpty(callName)) Bildirim.Push("telefon", "Cevapsız arama", callName, 13);
            call = CallState.Idle;
            if (!string.IsNullOrEmpty(why)) ShowMsg(why);
            channel = "";
        }

        void ShowMsg(string m) { callMsg = m; msgT = 3f; }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (msgT > 0f) { msgT -= dt; if (msgT <= 0f && call == CallState.Idle) callMsg = ""; }
            switch (call)
            {
                case CallState.Outgoing:
                    ringT += dt;
                    if (ringT > 30f) { Arkadas.SendCtl(callId, new ZMsg { t = "end", a = channel }); EndCall("Cevap yok.", false); }
                    break;
                case CallState.Incoming:
                    ringT += dt;
                    if (ringT > 30f) EndCall(null, true);
                    else if (Mathf.Repeat(ringT, 2.5f) < dt && Sfx.ring != null) Sfx.UI(Sfx.ring, 0.7f);
                    if (Mathf.Repeat(ringT, 1.2f) < dt) Erisim.Vibrate();
                    break;
                case CallState.Active:
                    callT += dt;
                    if (callerPays)
                    {
                        billT += dt;
                        if (billT >= 60f) { billT -= 60f; if (!Bill()) HangUp(); }
                    }
                    if (Online.InRoom == false && Arkadas.I != null && Arkadas.I.ready && Arkadas.I.Find(callId) != null && !Arkadas.I.Find(callId).online && callT > 10f)
                        EndCall("Bağlantı koptu.", false);
                    break;
            }
            if (Account.I == null || !Account.I.signedIn) { if (call != CallState.Idle) EndCall(null, false); }
            if (photos.Count > 0)
            {
                string old = null;
                foreach (KeyValuePair<string, Incoming> kv in photos) if (Time.unscaledTime - kv.Value.t > 60f) old = kv.Key;
                if (old != null) photos.Remove(old);
            }
        }

        void OnMsg(ZMsg m)
        {
            if (m.t == "call" || m.t == "acc" || m.t == "rej" || m.t == "end" || m.t == "busy" || m.t == "off")
            {
                rxCount++;
                rxInfo = m.t + " kanal=" + (m.a == channel ? "ayni" : "FARKLI") + " kimlik=" + (m.from == callId ? "ayni" : "FARKLI");
            }
            switch (m.t)
            {
                case "sms":
                    {
                        if (Kurucu.Muted("sms_al")) return;
                        Conv c = GetConv(m.from, m.name, true);
                        AddSm(c, false, m.a ?? "");
                        Bildirim.Push("mesaj", m.name, m.a ?? "", 17, m.from);
                        break;
                    }
                case "call":
                    if (call != CallState.Idle) { Arkadas.SendCtl(m.from, new ZMsg { t = "busy", a = m.a }); return; }
                    if (!CallsOn) { Arkadas.SendCtl(m.from, new ZMsg { t = "off", a = m.a }); Bildirim.Push("telefon", "Cevapsız arama", m.name, 13); return; }
                    call = CallState.Incoming; callId = m.from; callName = m.name; channel = m.a; callerPays = false; ringT = 0f;
                    Sesli.Prepare();
                    break;
                case "acc":
                    if (call == CallState.Outgoing && m.a == channel) StartActive();
                    break;
                case "rej":
                    if (call != CallState.Idle && m.a == channel) EndCall("Arama reddedildi.", false);
                    break;
                case "busy":
                    if (call != CallState.Idle && m.a == channel) EndCall("Kişi şu an başka bir aramada.", false);
                    break;
                case "off":
                    if (call != CallState.Idle && m.a == channel) EndCall("Kişi aramaları kapatmış.", false);
                    break;
                case "end":
                    if (call != CallState.Idle && m.a == channel) EndCall(call == CallState.Incoming ? null : "Karşı taraf kapattı.", call == CallState.Incoming);
                    break;
                case "foto":
                    OnPhotoPart(m);
                    break;
                case "ses":
                    OnVoicePart(m);
                    break;
                case "cenox":
                    {
                        int n = Mathf.Clamp(m.n, 0, 1000000);
                        if (n <= 0 || Game.I == null) return;
                        Game.I.money += n;
                        if (Account.I != null) Account.I.MarkDirty();
                        Bildirim.Push("banka", "Cenox geldi", m.name + " " + Loc.T("sana") + " " + Util.Money(n) + " " + Loc.T("gönderdi."), 10);
                        break;
                    }
            }
        }


        // ---------------------------------------------------------------- sesli mesaj (kisa ses kaydi, 8 kHz mu-law, parcalar halinde dogrudan karsi tarafa gider)
        public const int VoiceRate = 8000, VoiceMax = 6;
        AudioClip rec; float recStart;
        public bool Recording { get { return rec != null; } }
        public float RecSeconds { get { return rec != null ? Time.unscaledTime - recStart : 0f; } }
        AudioSource voiceSrc;
        public static string VoiceDir { get { return Path.Combine(Application.persistentDataPath, "sesler"); } }
        public const string VoiceTag = "\u0001ses:";
        public bool sendingVoice;

        public string StartRecord()
        {
            if (Account.I == null || !Account.I.signedIn) return "Önce Hesap'tan giriş yap.";
            if (Kurucu.Muted("sms")) return Kurucu.MuteText;
#if UNITY_ANDROID && !UNITY_EDITOR
            if (!UnityEngine.Android.Permission.HasUserAuthorizedPermission(UnityEngine.Android.Permission.Microphone))
            {
                UnityEngine.Android.Permission.RequestUserPermission(UnityEngine.Android.Permission.Microphone);
                return "Mikrofon izni ver, sonra tekrar bas.";
            }
#endif
            try
            {
                if (Microphone.devices.Length == 0) return "Mikrofon bulunamadı.";
                rec = Microphone.Start(null, false, VoiceMax, VoiceRate);
                recStart = Time.unscaledTime;
                return rec == null ? "Kayıt başlatılamadı." : null;
            }
            catch (Exception e) { rec = null; return "Kayıt başlatılamadı: " + e.Message; }
        }

        /// <summary>Kaydi bitirir ve gonderir (send=false ise iptal). Hata metni ya da null.</summary>
        public string StopRecord(string toId, string toName, bool send)
        {
            if (rec == null) return null;
            int pos = Microphone.GetPosition(null);
            Microphone.End(null);
            AudioClip c = rec; rec = null;
            if (!send) return null;
            if (pos < VoiceRate / 3) return "Çok kısa, basılı tutup konuş.";
            float[] s = new float[pos];
            c.GetData(s, 0);
            return SendVoice(toId, toName, s);
        }

        static byte Mu(float f)
        {
            int s = Mathf.Clamp(Mathf.RoundToInt(f * 32767f), -32767, 32767);
            int sign = (s >> 8) & 0x80;
            if (sign != 0) s = -s;
            s += 132;
            if (s > 32767) s = 32767;
            int exp = 7;
            for (int m = 0x4000; (s & m) == 0 && exp > 0; exp--, m >>= 1) { }
            int man = (s >> (exp + 3)) & 0x0F;
            return (byte)~(sign | (exp << 4) | man);
        }

        static float UnMu(byte b)
        {
            int u = ~b;
            int sign = u & 0x80, exp = (u >> 4) & 7, man = u & 0x0F;
            int s = ((man << 3) + 132) << exp;
            s -= 132;
            return (sign != 0 ? -s : s) / 32768f;
        }

        string SendVoice(string toId, string toName, float[] samples)
        {
            if (sendingVoice) return "Bir ses mesajı zaten gönderiliyor.";
            byte[] mu = new byte[samples.Length];
            for (int i = 0; i < samples.Length; i++) mu[i] = Mu(samples[i]);
            string b64 = Convert.ToBase64String(mu);
            const int chunk = 3000;
            int total = (b64.Length + chunk - 1) / chunk;
            if (total > 40) return "Ses çok uzun.";
            string id = Guid.NewGuid().ToString("N").Substring(0, 8);
            int secs = Mathf.Max(1, Mathf.RoundToInt(samples.Length / (float)VoiceRate));
            if (!Arkadas.Send(toId, new ZMsg { t = "ses", a = id, b = b64.Substring(0, Mathf.Min(chunk, b64.Length)), n = total * 1000 })) return "Gönderilemedi: kişi çevrimdışı.";
            try { Directory.CreateDirectory(VoiceDir); File.WriteAllBytes(Path.Combine(VoiceDir, id + ".mu"), mu); } catch { }
            Conv cv = GetConv(toId, toName, true);
            AddSm(cv, true, VoiceTag + id + ":" + secs);
            StartCoroutine(SendVoiceRest(toId, id, b64, chunk, total));
            return null;
        }

        System.Collections.IEnumerator SendVoiceRest(string toId, string id, string b64, int chunk, int total)
        {
            sendingVoice = true;
            for (int i = 1; i < total; i++)
            {
                yield return new WaitForSecondsRealtime(0.3f);
                Arkadas.Send(toId, new ZMsg { t = "ses", a = id, b = b64.Substring(i * chunk, Mathf.Min(chunk, b64.Length - i * chunk)), n = total * 1000 + i });
            }
            sendingVoice = false;
        }

        readonly Dictionary<string, Incoming> voices = new Dictionary<string, Incoming>();
        void OnVoicePart(ZMsg m)
        {
            if (Arkadas.IsBlocked(m.from) || Kurucu.Muted("sms_al")) return;
            int total = m.n / 1000, idx = m.n % 1000;
            if (total <= 0 || total > 40 || idx >= total || string.IsNullOrEmpty(m.a) || m.a.Length > 12) return;
            foreach (char ch in m.a) if (!char.IsLetterOrDigit(ch)) return;
            string key = m.from + "_" + m.a;
            Incoming inc;
            if (!voices.TryGetValue(key, out inc)) { inc = new Incoming { parts = new string[total], name = m.name }; voices[key] = inc; }
            inc.t = Time.unscaledTime;
            if (inc.parts.Length != total || inc.parts[idx] != null) return;
            inc.parts[idx] = m.b ?? "";
            inc.got++;
            if (inc.got < total) return;
            voices.Remove(key);
            try
            {
                byte[] mu = Convert.FromBase64String(string.Concat(inc.parts));
                if (mu.Length > VoiceRate * (VoiceMax + 1)) return;
                Directory.CreateDirectory(VoiceDir);
                File.WriteAllBytes(Path.Combine(VoiceDir, m.a + ".mu"), mu);
                int secs = Mathf.Max(1, Mathf.RoundToInt(mu.Length / (float)VoiceRate));
                Conv c = GetConv(m.from, m.name, true);
                AddSm(c, false, VoiceTag + m.a + ":" + secs);
                Bildirim.Push("mesaj", m.name, Loc.T("sana sesli mesaj gönderdi."), 17, m.from);
            }
            catch (Exception e) { Debug.Log("Gelen ses bozuk: " + e.Message); }
        }

        public void PlayVoice(string id)
        {
            try
            {
                string p = Path.Combine(VoiceDir, id + ".mu");
                if (!File.Exists(p)) return;
                byte[] mu = File.ReadAllBytes(p);
                float[] f = new float[mu.Length];
                for (int i = 0; i < mu.Length; i++) f[i] = UnMu(mu[i]);
                AudioClip c = AudioClip.Create("ses", f.Length, 1, VoiceRate, false);
                c.SetData(f, 0);
                if (voiceSrc == null) { voiceSrc = gameObject.AddComponent<AudioSource>(); voiceSrc.spatialBlend = 0f; voiceSrc.ignoreListenerPause = true; }
                voiceSrc.Stop();
                voiceSrc.PlayOneShot(c, 1f);
            }
            catch (Exception e) { Debug.Log("Ses calinamadi: " + e.Message); }
        }

        // ---------------------------------------------------------------- fotograf paylasma
        // Fotograf kucultulup parcalar halinde dogrudan karsi tarafa gider; sunucuda saklanmaz.
        class Incoming { public string[] parts; public int got; public string name; public float t; }
        readonly Dictionary<string, Incoming> photos = new Dictionary<string, Incoming>();
        public bool sendingPhoto;

        public string SharePhoto(string path, string toId, string toName)
        {
            if (sendingPhoto) return "Bir fotoğraf zaten gönderiliyor.";
            if (Account.I == null || !Account.I.signedIn) return "Önce Hesap'tan giriş yap.";
            Texture2D src = PhotoMode.LoadPhoto(path);
            if (src == null) return "Fotoğraf açılamadı.";
            int w = 480, h = Mathf.Max(1, Mathf.RoundToInt(480f * src.height / src.width));
            RenderTexture rt = RenderTexture.GetTemporary(w, h);
            Graphics.Blit(src, rt);
            RenderTexture old = RenderTexture.active; RenderTexture.active = rt;
            Texture2D small = new Texture2D(w, h, TextureFormat.RGB24, false);
            small.ReadPixels(new Rect(0, 0, w, h), 0, 0); small.Apply();
            RenderTexture.active = old; RenderTexture.ReleaseTemporary(rt);
            byte[] jpg = small.EncodeToJPG(60);
            Destroy(small); Destroy(src);
            string b64 = Convert.ToBase64String(jpg);
            const int chunk = 3000;
            int total = (b64.Length + chunk - 1) / chunk;
            if (total > 40) return "Fotoğraf çok büyük.";
            string id = Guid.NewGuid().ToString("N").Substring(0, 8);
            if (!Arkadas.Send(toId, new ZMsg { t = "foto", a = id, b = b64.Substring(0, Mathf.Min(chunk, b64.Length)), n = total * 1000 })) return "Gönderilemedi: kişi çevrimdışı.";
            StartCoroutine(SendRest(toId, id, b64, chunk, total, toName));
            return null;
        }

        System.Collections.IEnumerator SendRest(string toId, string id, string b64, int chunk, int total, string toName)
        {
            sendingPhoto = true;
            for (int i = 1; i < total; i++)
            {
                yield return new WaitForSecondsRealtime(0.35f);
                Arkadas.Send(toId, new ZMsg { t = "foto", a = id, b = b64.Substring(i * chunk, Mathf.Min(chunk, b64.Length - i * chunk)), n = total * 1000 + i });
            }
            sendingPhoto = false;
            ShowMsg(Loc.T("Fotoğraf gönderildi:") + " " + toName);
        }

        void OnPhotoPart(ZMsg m)
        {
            int total = m.n / 1000, idx = m.n % 1000;
            if (total <= 0 || total > 40 || idx >= total || string.IsNullOrEmpty(m.a)) return;
            string key = m.from + "_" + m.a;
            Incoming inc;
            if (!photos.TryGetValue(key, out inc)) { inc = new Incoming { parts = new string[total], name = m.name }; photos[key] = inc; }
            inc.t = Time.unscaledTime;
            if (inc.parts.Length != total || inc.parts[idx] != null) return;
            inc.parts[idx] = m.b ?? "";
            inc.got++;
            if (inc.got < total) return;
            photos.Remove(key);
            try
            {
                byte[] jpg = Convert.FromBase64String(string.Concat(inc.parts));
                Directory.CreateDirectory(PhotoMode.Dir);
                File.WriteAllBytes(Path.Combine(PhotoMode.Dir, "gelen_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".jpg"), jpg);
                Bildirim.Push("galeri", inc.name, Loc.T("sana bir fotoğraf gönderdi."), 3);
            }
            catch (Exception e) { Debug.Log("Gelen fotograf bozuk: " + e.Message); }
        }

        public void ToggleMute() { muted = !muted; Sesli.Mute(muted); }
        public void ToggleSpeaker() { speaker = !speaker; Sesli.Speaker(speaker); }

        /// <summary>Arkadasa Cenox gonder (cepten).</summary>
        public static string SendCenox(string id, string name, int n)
        {
            Game g = Game.I;
            if (g == null || n <= 0) return "Tutar gir.";
            if (Account.I == null || !Account.I.signedIn) return "Önce Hesap'tan giriş yap.";
            if (g.money < n) return "Cebinde o kadar Cenox yok.";
            if (n > 1000000) return "Bir seferde en fazla 1.000.000 Cenox gönderebilirsin.";
            if (!Arkadas.Send(id, new ZMsg { t = "cenox", n = n })) return "Gönderilemedi: kişi çevrimdışı.";
            g.money -= n;
            if (Account.I != null) Account.I.MarkDirty();
            return name + " " + Loc.T("kişisine") + " " + Util.Money(n) + " " + Loc.T("gönderildi.");
        }
    }
}
