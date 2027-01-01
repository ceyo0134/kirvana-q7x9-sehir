using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using Unity.Services.Authentication;
using Unity.Services.CloudSave;
using UnityEngine;
using UnityEngine.Networking;

namespace Kirvana
{
    /// <summary>
    /// Kurucu (ceyo0134) yonetimi: yasak (1 saat / 1 gun / 7 gun / kalici), susturma (sohbet / SMS / arama),
    /// sunucu bakimi, duyuru, "Kurucuya Yaz" gelen kutusu ve cevap.
    /// Kurallar sunucuda (Unity Cloud Code) uygulanir; oyuncu tarafi sadece durumu okur.
    /// </summary>
    public class Kurucu : MonoBehaviour
    {
        public static Kurucu I;
        const string P = "a9a9fe92-8dd1-4bf4-9736-ab8dbd269b3a";
        public const string MuteText = "Kurucu seni bu özellikten bir süre susturdu.";

        [Serializable] public class Durum { public long ban; public string sebep = ""; public long muteChat, muteSms, muteCall; }
        [Serializable] public class Bakim { public bool on; public string msg = ""; }
        [Serializable] public class Duyuru { public long id; public string text = ""; }
        [Serializable] public class Mektup { public string pid = "", name = "", text = ""; public long ts; public string cevap = ""; }
        [Serializable] class MektupList { public List<Mektup> l = new List<Mektup>(); }
        [Serializable] public class Yasak { public string pid = "", name = "", sebep = ""; public long ban, muteChat, muteSms, muteCall; }
        [Serializable] class YasakList { public List<Yasak> l = new List<Yasak>(); }

        public Durum me = new Durum();
        public Bakim bakim = new Bakim();
        public List<Mektup> myLetters = new List<Mektup>();
        public List<Mektup> inbox = new List<Mektup>();       // sadece kurucu
        public List<Yasak> bans = new List<Yasak>();          // sadece kurucu
        public string status = "";
        public bool busy;
        float pollT = 8f;

        void Awake() { I = this; }

        static long Now() { return DateTimeOffset.UtcNow.ToUnixTimeSeconds(); }
        static bool Active(long until) { return until < 0 || until > Now(); }

        public static bool Banned { get { return I != null && Active(I.me.ban) && I.me.ban != 0; } }
        public static bool InMaintenance { get { return I != null && I.bakim.on && (Account.I == null || !Account.I.IsFounder); } }

        public static string BanText
        {
            get
            {
                if (I == null) return "";
                string t = I.me.ban < 0 ? Loc.T("Hesabın online'dan kalıcı olarak yasaklandı.") : Loc.T("Hesabın online'dan yasaklı. Kalan süre:") + " " + Kalan(I.me.ban);
                if (!string.IsNullOrEmpty(I.me.sebep)) t += "\n" + Loc.T("Sebep:") + " " + I.me.sebep;
                return t;
            }
        }

        public static string Kalan(long until)
        {
            long s = until - Now();
            if (s <= 0) return "0";
            if (s >= 86400) return (s / 86400) + " " + Loc.T("gün") + " " + (s % 86400 / 3600) + " " + Loc.T("saat");
            if (s >= 3600) return (s / 3600) + " " + Loc.T("saat") + " " + (s % 3600 / 60) + " " + Loc.T("dk");
            return Mathf.Max(1, (int)(s / 60)) + " " + Loc.T("dk");
        }

        /// <summary>kind: chat, sms, arama</summary>
        public static bool Muted(string kind)
        {
            if (I == null) return false;
            if (kind == "chat") return I.me.muteChat != 0 && Active(I.me.muteChat);
            if (kind == "sms") return I.me.muteSms != 0 && Active(I.me.muteSms);
            if (kind == "arama") return I.me.muteCall != 0 && Active(I.me.muteCall);
            return false;
        }

        void Update()
        {
            if (Account.I == null || !Account.I.signedIn) return;
            pollT -= Time.unscaledDeltaTime;
            if (pollT <= 0f) { pollT = 90f; Poll(); }
            if (Banned && Online.InRoom && Online.I != null) Online.I.Leave(BanText);
        }

        async void Poll()
        {
            string pid = Account.I.playerId;
            try
            {
                HashSet<string> keys = new HashSet<string> { "bakim", "duyuru", "b_" + pid, "m_" + pid };
                Dictionary<string, Unity.Services.CloudSave.Models.Item> r = await CloudSaveService.Instance.Data.Custom.LoadAsync("yonetim", keys);
                Unity.Services.CloudSave.Models.Item it;
                me = r.TryGetValue("b_" + pid, out it) ? (JsonUtility.FromJson<Durum>(it.Value.GetAsString()) ?? new Durum()) : new Durum();
                bakim = r.TryGetValue("bakim", out it) ? (JsonUtility.FromJson<Bakim>(it.Value.GetAsString()) ?? new Bakim()) : new Bakim();
                if (r.TryGetValue("m_" + pid, out it))
                {
                    MektupList ml = JsonUtility.FromJson<MektupList>(it.Value.GetAsString());
                    if (ml != null)
                    {
                        int oldReplies = CountReplies(myLetters);
                        myLetters = ml.l;
                        if (CountReplies(myLetters) > oldReplies && oldReplies >= 0 && PlayerPrefs.GetInt("kurucu_cevap_n", 0) < CountReplies(myLetters))
                        {
                            PlayerPrefs.SetInt("kurucu_cevap_n", CountReplies(myLetters));
                            Bildirim.Push("kurucuyaz", "Kurucu", "Mesajına cevap geldi.", 18);
                        }
                    }
                }
                if (r.TryGetValue("duyuru", out it))
                {
                    Duyuru d = JsonUtility.FromJson<Duyuru>(it.Value.GetAsString());
                    if (d != null && d.id > 0 && !string.IsNullOrEmpty(d.text) && PlayerPrefs.GetString("duyuru_son", "0") != d.id.ToString())
                    {
                        PlayerPrefs.SetString("duyuru_son", d.id.ToString());
                        Bildirim.Push("kurucu", "Duyuru", d.text, 0);
                        Haberler.Add(d.text);
                    }
                }
                if (InMaintenance) Online.maintenanceUntil = Time.realtimeSinceStartup + 95f;
            }
            catch (Exception e) { Debug.Log("Yonetim okunamadi: " + e.Message); }
        }

        static int CountReplies(List<Mektup> l)
        {
            int n = 0;
            foreach (Mektup m in l) if (!string.IsNullOrEmpty(m.cevap)) n++;
            return n;
        }

        // ---------------------------------------------------------------- Cloud Code cagrisi (REST)
        [Serializable] class Out { public string output; }

        async Task<string> Call(string script, string paramsJson)
        {
            string url = "https://cloud-code.services.api.unity.com/v1/projects/" + P + "/scripts/" + script;
            using (UnityWebRequest rq = new UnityWebRequest(url, "POST"))
            {
                rq.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes("{\"params\":" + paramsJson + "}"));
                rq.downloadHandler = new DownloadHandlerBuffer();
                rq.SetRequestHeader("Content-Type", "application/json");
                rq.SetRequestHeader("Authorization", "Bearer " + AuthenticationService.Instance.AccessToken);
                UnityWebRequestAsyncOperation op = rq.SendWebRequest();
                while (!op.isDone) await Task.Yield();
                if (rq.responseCode >= 200 && rq.responseCode < 300)
                {
                    string body = rq.downloadHandler.text ?? "";
                    // {"output":"..."} (metin) ya da {"output":{...}}
                    int i = body.IndexOf("\"output\":", StringComparison.Ordinal);
                    if (i < 0) return "";
                    string o = body.Substring(i + 9).Trim();
                    if (o.EndsWith("}")) o = o.Substring(0, o.Length - 1);
                    if (o.StartsWith("\"")) { Out x = JsonUtility.FromJson<Out>(body); return x != null ? x.output : ""; }
                    return o;
                }
                string err = rq.downloadHandler != null ? rq.downloadHandler.text : "";
                Debug.Log("Cloud Code " + script + " hata " + rq.responseCode + ": " + err);
                if (rq.responseCode == 404) throw new Exception("kurulmadi");
                if (err.Contains("limit")) throw new Exception("limit");
                throw new Exception("hata");
            }
        }

        static string Q(string s) { return "\"" + (s ?? "").Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\n", " ") + "\""; }

        async void Run(string script, string json, string ok, Action<string> done = null)
        {
            if (busy) return;
            if (Account.I == null || !Account.I.signedIn) { status = "Önce Hesap'tan giriş yap."; return; }
            busy = true;
            status = "Gönderiliyor...";
            try
            {
                string o = await Call(script, json);
                status = ok;
                if (done != null) done(o);
                pollT = 2f;
            }
            catch (Exception e)
            {
                status = e.Message == "kurulmadi" ? "Bu özellik sunucuda henüz açılmadı." : e.Message == "limit" ? "Bugünlük mesaj hakkın doldu, yarın tekrar yaz." : "Gönderilemedi, sonra tekrar dene.";
            }
            busy = false;
        }

        // ---------------------------------------------------------------- oyuncu: Kurucuya Yaz
        public void Write(string text)
        {
            text = (text ?? "").Trim();
            if (text.Length < 3) { status = "Mesajını yaz."; return; }
            if (text.Length > 400) text = text.Substring(0, 400);
            int today = (int)(Now() / 86400);
            if (PlayerPrefs.GetInt("kurucu_yaz_gun", 0) == today && PlayerPrefs.GetInt("kurucu_yaz_n", 0) >= 3) { status = "Bugünlük mesaj hakkın doldu, yarın tekrar yaz."; return; }
            Run("kurucuya-yaz", "{\"text\":" + Q(Kufur.Temizle(text)) + ",\"name\":" + Q(Account.I.username) + "}", "Mesajın kurucuya gitti!", o =>
            {
                if (PlayerPrefs.GetInt("kurucu_yaz_gun", 0) != today) { PlayerPrefs.SetInt("kurucu_yaz_gun", today); PlayerPrefs.SetInt("kurucu_yaz_n", 0); }
                PlayerPrefs.SetInt("kurucu_yaz_n", PlayerPrefs.GetInt("kurucu_yaz_n", 0) + 1);
                myLetters.Add(new Mektup { pid = Account.I.playerId, name = Account.I.username, text = text, ts = Now() });
            });
        }

        // ---------------------------------------------------------------- oyuncu bildirme / susturma
        static readonly HashSet<string> sustur = new HashSet<string>();
        public static bool Susturuldu(string pid) { return !string.IsNullOrEmpty(pid) && sustur.Contains(pid); }

        /// <summary>Oyuncuyu kurucuya bildirir; mesajlari bu oturumda bu telefonda gizlenir.</summary>
        public void Bildir(RemotePlayer r)
        {
            if (r == null || string.IsNullOrEmpty(r.pid)) return;
            sustur.Add(r.pid);
            string son = "";
            if (Online.I != null)
                for (int i = Online.I.chat.Count - 1; i >= 0 && son.Length < 200; i--)
                    if (Online.I.chat[i].Value.StartsWith(r.name + ": ")) son = Online.I.chat[i].Value.Substring(r.name.Length + 2) + " | " + son;
            Write("ŞİKAYET: " + r.name + " (" + r.pid + ") Son mesajları: " + (son.Length > 0 ? son : "yok"));
        }

        // ---------------------------------------------------------------- kurucu islemleri
        bool Founder { get { return Account.I != null && Account.I.IsFounder && !Account.testFounder; } }

        public void LoadInbox()
        {
            if (!Founder) return;
            Run("kurucu", "{\"op\":\"liste\"}", "", o =>
            {
                try
                {
                    // cikti: {"gelen":[...],"yasak":[...]}
                    int gi = o.IndexOf("\"gelen\":", StringComparison.Ordinal), yi = o.IndexOf(",\"yasak\":", StringComparison.Ordinal);
                    if (gi >= 0 && yi > gi)
                    {
                        string g = o.Substring(gi + 8, yi - gi - 8);
                        string y = o.Substring(yi + 9).TrimEnd('}');
                        MektupList ml = JsonUtility.FromJson<MektupList>("{\"l\":" + g + "}");
                        YasakList yl = JsonUtility.FromJson<YasakList>("{\"l\":" + y + "}");
                        inbox = ml != null ? ml.l : new List<Mektup>();
                        bans = yl != null ? yl.l : new List<Yasak>();
                        inbox.Sort((a, b) => b.ts.CompareTo(a.ts));
                    }
                }
                catch (Exception e) { Debug.Log("Gelen kutusu: " + e.Message); }
            });
        }

        public void Reply(Mektup m, string text)
        {
            if (!Founder || m == null) return;
            Run("kurucu", "{\"op\":\"cevap\",\"pid\":" + Q(m.pid) + ",\"ts\":" + m.ts + ",\"text\":" + Q(text) + "}", "Cevap gönderildi.", o => { m.cevap = text; });
        }

        public void DeleteLetter(Mektup m)
        {
            if (!Founder || m == null) return;
            Run("kurucu", "{\"op\":\"sil\",\"pid\":" + Q(m.pid) + ",\"ts\":" + m.ts + "}", "Silindi.", o => inbox.Remove(m));
        }

        /// <summary>sure: saniye; -1 kalici; 0 kaldir. kind: ban, chat, sms, arama</summary>
        public void Punish(string pid, string name, string kind, long sure, string sebep)
        {
            if (!Founder || string.IsNullOrEmpty(pid)) return;
            if (pid == Account.I.playerId) { status = "Kendini yasaklayamazsın :)"; return; }
            string ok = sure == 0 ? "Kaldırıldı." : kind == "ban" ? "Yasaklandı." : "Susturuldu.";
            Run("kurucu", "{\"op\":\"ceza\",\"pid\":" + Q(pid) + ",\"name\":" + Q(name) + ",\"kind\":" + Q(kind) + ",\"sure\":" + sure + ",\"sebep\":" + Q(sebep) + "}", ok, o =>
            {
                LoadInbox();
                if (kind == "ban" && sure != 0 && Online.InRoom && Online.I != null) Online.I.KickPid(pid);
            });
        }

        public void SetMaintenance(bool on, string msg)
        {
            if (!Founder) return;
            Run("kurucu", "{\"op\":\"bakim\",\"on\":" + (on ? "true" : "false") + ",\"msg\":" + Q(msg) + "}", on ? "Sunucu bakıma alındı." : "Sunucu açıldı.", o => { bakim.on = on; bakim.msg = msg; });
        }

        public void Announce(string text)
        {
            if (!Founder) return;
            text = (text ?? "").Trim();
            if (text.Length < 3) { status = "Duyuru metnini yaz."; return; }
            Run("kurucu", "{\"op\":\"duyuru\",\"text\":" + Q(text) + "}", "Duyuru yayınlandı.");
        }
    }
}
