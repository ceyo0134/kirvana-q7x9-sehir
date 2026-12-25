using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

namespace Kirvana
{
    /// <summary>Harita Yap: oyuncunun kendi haritasini oyun ici parcalarla kurmasi, kaydetmesi, sifreli .ceyomap dosyasi olarak paylasmasi ve
    /// baskalarinin haritalarini iceri alip oynamasi. Harita ayri bir duz arazide (sehirden uzakta) kurulur.</summary>
    public class HaritaYap : MonoBehaviour
    {
        public static HaritaYap I;
        public static bool Active;          // harita arazisinde (duzenleme ya da oynama)
        public static bool Editing;         // duzenleme ekrani acik
        public static readonly Vector3 O = new Vector3(-9000f, 0f, 9000f);
        public const float HALF = 800f;     // arazinin yari boyu
        public const int MaxObj = 3000;
        public const long MaxFile = 300L * 1024 * 1024;     // paylasim sinirı: 300 MB
        public const int UnlockPrice = 1000000;

        [Serializable] public class Obj { public int t; public float x, z, yaw, s = 1f; public int v; }
        [Serializable]
        public class MapData
        {
            public string id = "", name = "Yeni harita", author = "";
            public bool police;
            public float sx, sz = -20f;
            public long ts;
            public string cover = "";       // kucuk jpg, base64
            public List<Obj> o = new List<Obj>();
        }

        // ---------------------------------------------------------------- parca listesi
        public static readonly string[] Names =
        {
            "Yol", "Kavşak", "Ev", "Apartman", "Gökdelen", "Depo", "Ağaç", "Çam", "Kaya", "Rampa", "Büyük rampa",
            "Beton duvar", "Lamba", "Otopark", "Havuz", "Konteyner", "Benzinlik", "Köprü", "Halka"
        };
        public const int StartId = 100;
        public static int ItemCount { get { return Names.Length; } }

        // ---------------------------------------------------------------- durum
        public MapData cur;
        public bool fromEditor, readOnly;
        public int armed = -1;                  // paletten secili parca (-1 yok, StartId baslangic)
        public Inst sel;
        public readonly List<Inst> insts = new List<Inst>();
        public readonly List<Rect> uiRects = new List<Rect>();
        public string status = "";
        public float statusT;
        GameObject arena;
        Transform items;
        GameObject startMark, selMark;
        Vector3 tgt; float camH = 90f, camYaw;
        int savedTraffic, savedPed;
        Material[] mats;
        Vector2 grabOff; float touchT; Vector2 touchStart; bool touchMoved, touchDragObj; int touchId = -1;
        float lastPinch, lastAng; bool pinching;

        public class Inst { public Obj d; public GameObject go; }

        void Awake() { I = this; }

        // ---------------------------------------------------------------- kayit klasorleri / liste
        public static string MyDir { get { return Path.Combine(Application.persistentDataPath, "haritalarim"); } }
        public static string InDir { get { return Path.Combine(Application.persistentDataPath, "gelen_haritalar"); } }
        public static bool Unlocked { get { return PlayerPrefs.GetInt("harita_ac", 0) == 1 || (Account.I != null && Account.I.IsFounder); } }

        public static string BuyUnlock()
        {
            Game g = Game.I;
            if (Unlocked) return null;
            if (g == null || g.money < UnlockPrice) return Loc.T("Yetersiz Cenox!") + " (" + Util.Money(UnlockPrice) + ")";
            g.money -= UnlockPrice;
            PlayerPrefs.SetInt("harita_ac", 1);
            PlayerPrefs.Save();
            g.SaveAll();
            if (Account.I != null) Account.I.MarkDirty();
            return Loc.T("Harita Yap açıldı!");
        }

        public static List<MapData> ListMine() { return ListDir(MyDir, "*.json", false); }
        public static List<MapData> ListIncoming() { return ListDir(InDir, "*.ceyomap", true); }

        static List<MapData> ListDir(string dir, string pat, bool enc)
        {
            List<MapData> l = new List<MapData>();
            try
            {
                if (!Directory.Exists(dir)) return l;
                string[] fs = Directory.GetFiles(dir, pat);
                Array.Sort(fs);
                foreach (string f in fs)
                {
                    MapData d = enc ? DecodeFile(File.ReadAllBytes(f)) : JsonUtility.FromJson<MapData>(File.ReadAllText(f));
                    if (d != null && Validate(d)) l.Add(d);
                }
                l.Sort((a, b) => b.ts.CompareTo(a.ts));
            }
            catch (Exception e) { Debug.Log("Harita listesi: " + e.Message); }
            return l;
        }

        public static void SaveMine(MapData d)
        {
            if (string.IsNullOrEmpty(d.id)) d.id = Guid.NewGuid().ToString("N").Substring(0, 10);
            d.ts = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            Directory.CreateDirectory(MyDir);
            File.WriteAllText(Path.Combine(MyDir, d.id + ".json"), JsonUtility.ToJson(d));
        }

        public static void DeleteMine(MapData d) { try { File.Delete(Path.Combine(MyDir, d.id + ".json")); } catch { } }
        public static void DeleteIncoming(MapData d) { try { File.Delete(Path.Combine(InDir, d.id + ".ceyomap")); } catch { } }

        public static MapData NewMap()
        {
            MapData d = new MapData { id = Guid.NewGuid().ToString("N").Substring(0, 10), name = Loc.T("Yeni harita") };
            d.author = Arkadas.I != null && !string.IsNullOrEmpty(Arkadas.I.myName) ? Arkadas.I.myName : Loc.T("Oyuncu");
            return d;
        }

        // ---------------------------------------------------------------- dogrulama (iceri alinan dosya guvenilmez)
        public static bool Validate(MapData d)
        {
            if (d == null || d.o == null) return false;
            if (d.name == null) d.name = "";
            if (d.author == null) d.author = "";
            if (d.cover == null) d.cover = "";
            if (d.name.Length > 32) d.name = d.name.Substring(0, 32);
            if (d.author.Length > 24) d.author = d.author.Substring(0, 24);
            if (d.cover.Length > 200000) d.cover = "";
            if (string.IsNullOrEmpty(d.id) || d.id.Length > 20) return false;
            foreach (char c in d.id) if (!char.IsLetterOrDigit(c)) return false;
            if (d.o.Count > MaxObj) return false;
            foreach (Obj o in d.o)
            {
                if (o.t < 0 || o.t >= Names.Length) return false;
                if (float.IsNaN(o.x) || float.IsNaN(o.z) || float.IsNaN(o.yaw) || float.IsNaN(o.s)) return false;
                if (Mathf.Abs(o.x) > HALF || Mathf.Abs(o.z) > HALF) return false;
                o.s = Mathf.Clamp(o.s, 0.4f, 4f);
                o.v = Mathf.Clamp(o.v, 0, 5);
            }
            d.sx = Mathf.Clamp(d.sx, -HALF + 20f, HALF - 20f); d.sz = Mathf.Clamp(d.sz, -HALF + 20f, HALF - 20f);
            return true;
        }

        // ---------------------------------------------------------------- sifreleme: GZip + AES-CBC + HMAC (encrypt-then-MAC)
        static readonly byte[] Magic = { (byte)'C', (byte)'M', (byte)'A', (byte)'P', 1 };
        static byte[] Key(string tag) { using (SHA256 h = SHA256.Create()) return h.ComputeHash(Encoding.UTF8.GetBytes("CeyoCity.Harita.v1|" + tag + "|ceyo0134|kirvana")); }

        public static byte[] EncodeFile(MapData d)
        {
            byte[] raw = Encoding.UTF8.GetBytes(JsonUtility.ToJson(d));
            byte[] gz;
            using (MemoryStream ms = new MemoryStream())
            {
                using (GZipStream z = new GZipStream(ms, CompressionMode.Compress)) z.Write(raw, 0, raw.Length);
                gz = ms.ToArray();
            }
            byte[] iv = new byte[16];
            using (RandomNumberGenerator rng = RandomNumberGenerator.Create()) rng.GetBytes(iv);
            byte[] ct;
            using (Aes aes = Aes.Create())
            {
                aes.Key = Key("aes"); aes.IV = iv; aes.Mode = CipherMode.CBC; aes.Padding = PaddingMode.PKCS7;
                using (ICryptoTransform t = aes.CreateEncryptor()) ct = t.TransformFinalBlock(gz, 0, gz.Length);
            }
            byte[] body = new byte[Magic.Length + 16 + ct.Length];
            Buffer.BlockCopy(Magic, 0, body, 0, Magic.Length);
            Buffer.BlockCopy(iv, 0, body, Magic.Length, 16);
            Buffer.BlockCopy(ct, 0, body, Magic.Length + 16, ct.Length);
            byte[] mac;
            using (HMACSHA256 h = new HMACSHA256(Key("mac"))) mac = h.ComputeHash(body);
            byte[] all = new byte[body.Length + 32];
            Buffer.BlockCopy(body, 0, all, 0, body.Length);
            Buffer.BlockCopy(mac, 0, all, body.Length, 32);
            return all;
        }

        /// <summary>Sifreli dosyayi cozer; bozuk/oynanmis/yanlis dosyada null.</summary>
        public static MapData DecodeFile(byte[] all)
        {
            try
            {
                if (all == null || all.Length < Magic.Length + 16 + 16 + 32 || all.Length > 16 * 1024 * 1024) return null;
                for (int i = 0; i < Magic.Length; i++) if (all[i] != Magic[i]) return null;
                int bl = all.Length - 32;
                byte[] body = new byte[bl];
                Buffer.BlockCopy(all, 0, body, 0, bl);
                byte[] mac;
                using (HMACSHA256 h = new HMACSHA256(Key("mac"))) mac = h.ComputeHash(body);
                int diff = 0;
                for (int i = 0; i < 32; i++) diff |= mac[i] ^ all[bl + i];
                if (diff != 0) return null;
                byte[] iv = new byte[16];
                Buffer.BlockCopy(all, Magic.Length, iv, 0, 16);
                int cl = bl - Magic.Length - 16;
                byte[] ct = new byte[cl];
                Buffer.BlockCopy(all, Magic.Length + 16, ct, 0, cl);
                byte[] gz;
                using (Aes aes = Aes.Create())
                {
                    aes.Key = Key("aes"); aes.IV = iv; aes.Mode = CipherMode.CBC; aes.Padding = PaddingMode.PKCS7;
                    using (ICryptoTransform t = aes.CreateDecryptor()) gz = t.TransformFinalBlock(ct, 0, ct.Length);
                }
                byte[] raw;
                using (MemoryStream src = new MemoryStream(gz))
                using (GZipStream z = new GZipStream(src, CompressionMode.Decompress))
                using (MemoryStream dst = new MemoryStream())
                {
                    byte[] buf = new byte[8192]; int n; long tot = 0;
                    while ((n = z.Read(buf, 0, buf.Length)) > 0) { tot += n; if (tot > 32 * 1024 * 1024) return null; dst.Write(buf, 0, n); }
                    raw = dst.ToArray();
                }
                MapData d = JsonUtility.FromJson<MapData>(Encoding.UTF8.GetString(raw));
                return Validate(d) ? d : null;
            }
            catch (Exception) { return null; }
        }

        // ---------------------------------------------------------------- paylas (Android paylasim ekrani) / iceri al (dosya secici)
        public string Export(MapData d)
        {
            if (d == null || d.o.Count == 0) return "Harita boş: önce birkaç parça koy.";
            try
            {
                byte[] b = EncodeFile(d);
                if (b.LongLength > MaxFile) return "Harita 300 MB sınırını aşıyor.";
                string safe = "";
                foreach (char c in d.name) if (char.IsLetterOrDigit(c)) safe += c;
                if (safe.Length == 0) safe = "harita";
                string path = Path.Combine(Application.temporaryCachePath, safe + "_" + d.id + ".ceyomap");
                File.WriteAllBytes(path, b);
                lastExport = path;
#if UNITY_ANDROID && !UNITY_EDITOR
                AndroidJavaObject act = new AndroidJavaClass("com.unity3d.player.UnityPlayer").GetStatic<AndroidJavaObject>("currentActivity");
                string auth = act.Call<string>("getPackageName") + ".ceyofp";
                AndroidJavaObject uri = new AndroidJavaClass("android.net.Uri").CallStatic<AndroidJavaObject>("parse", "content://" + auth + "/map/" + Path.GetFileName(path));
                AndroidJavaObject it = new AndroidJavaObject("android.content.Intent", "android.intent.action.SEND");
                it.Call<AndroidJavaObject>("setType", "application/octet-stream");
                it.Call<AndroidJavaObject>("putExtra", "android.intent.extra.STREAM", uri);
                it.Call<AndroidJavaObject>("putExtra", "android.intent.extra.SUBJECT", d.name);
                it.Call<AndroidJavaObject>("addFlags", 1);
                AndroidJavaObject ch = new AndroidJavaClass("android.content.Intent").CallStatic<AndroidJavaObject>("createChooser", it, "Haritayı gönder");
                act.Call("startActivity", ch);
#elif UNITY_WEBGL && !UNITY_EDITOR
                Web.Kaydet(Path.GetFileName(path), b);
#elif UNITY_STANDALONE_WIN && !UNITY_EDITOR
                // bilgisayar: Belgeler\Ceyo City Haritalar klasorune yaz ve klasoru ac (dosya oradan gonderilir)
                string kd = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "Ceyo City Haritalar");
                Directory.CreateDirectory(kd);
                lastExport = Path.Combine(kd, Path.GetFileName(path));
                File.Copy(path, lastExport, true);
                Application.OpenURL("file:///" + kd.Replace('\\', '/'));
#endif
                return null;
            }
            catch (Exception e) { return "Paylaşılamadı: " + e.Message; }
        }
        public static string lastExport = "";

        public void PickFile()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                AndroidJavaObject act = new AndroidJavaClass("com.unity3d.player.UnityPlayer").GetStatic<AndroidJavaObject>("currentActivity");
                AndroidJavaObject it = new AndroidJavaObject("android.content.Intent");
                it.Call<AndroidJavaObject>("setClassName", act.Call<string>("getPackageName"), "com.ceyo.update.CeyoPickActivity");
                act.Call("startActivity", it);
            }
            catch (Exception e) { Say("Dosya seçici açılamadı: " + e.Message); }
#elif UNITY_WEBGL && !UNITY_EDITOR
            Web.Sec(gameObject.name, "OnPicked", Path.Combine(Application.temporaryCachePath, "gelen.ceyomap"), ".ceyomap");
#elif UNITY_STANDALONE_WIN && !UNITY_EDITOR
            try
            {
                OpenFileName o = new OpenFileName();
                o.lStructSize = System.Runtime.InteropServices.Marshal.SizeOf(o);
                o.lpstrFilter = "Ceyo City haritası (*.ceyomap)\0*.ceyomap\0\0";
                o.lpstrFile = new string(new char[1024]); o.nMaxFile = 1024;
                o.lpstrTitle = "Harita dosyası seç";
                o.Flags = 0x00080000 | 0x00001000 | 0x00000800 | 0x00000008;   // explorer, dosya/yol var olmali, calisma klasoru degismesin
                if (!GetOpenFileName(o) || string.IsNullOrEmpty(o.lpstrFile)) return;
                // Import kaynak dosyayi siler: oyuncunun kendi dosyasi kalsin diye kopyasi verilir
                string kop = Path.Combine(Application.temporaryCachePath, "gelen.ceyomap");
                File.Copy(o.lpstrFile, kop, true);
                Say(Import(kop));
            }
            catch (Exception e) { Say("Dosya seçici açılamadı: " + e.Message); }
#else
            Say("Dosya seçici sadece telefonda çalışır.");
#endif
        }

#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential, CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
        class OpenFileName
        {
            public int lStructSize;
            public IntPtr hwndOwner = IntPtr.Zero, hInstance = IntPtr.Zero;
            public string lpstrFilter, lpstrCustomFilter;
            public int nMaxCustFilter, nFilterIndex;
            public string lpstrFile;
            public int nMaxFile;
            public string lpstrFileTitle;
            public int nMaxFileTitle;
            public string lpstrInitialDir, lpstrTitle;
            public int Flags;
            public short nFileOffset, nFileExtension;
            public string lpstrDefExt;
            public IntPtr lCustData = IntPtr.Zero, lpfnHook = IntPtr.Zero;
            public string lpTemplateName;
            public IntPtr pvReserved = IntPtr.Zero;
            public int dwReserved, FlagsEx;
        }

        [System.Runtime.InteropServices.DllImport("comdlg32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode, SetLastError = true)]
        static extern bool GetOpenFileName([System.Runtime.InteropServices.In, System.Runtime.InteropServices.Out] OpenFileName o);
#endif

        /// <summary>Android tarafindan (CeyoPickActivity) cagrilir: secilen dosyanin yolu.</summary>
        public void OnPicked(string path)
        {
            if (string.IsNullOrEmpty(path)) return;
            if (path.StartsWith("HATA:")) { Say(path.Substring(5)); return; }
            Say(Import(path));
        }

        public string Import(string path)
        {
            try
            {
                FileInfo fi = new FileInfo(path);
                if (!fi.Exists) return "Dosya bulunamadı.";
                if (fi.Length > MaxFile) return "Dosya 300 MB sınırını aşıyor.";
                if (fi.Length > 16 * 1024 * 1024) return "Bu dosya geçerli bir harita değil.";
                byte[] b = File.ReadAllBytes(path);
                MapData d = DecodeFile(b);
                if (d == null) return "Bu dosya geçerli bir Ceyo City haritası değil (bozuk ya da değiştirilmiş).";
                Directory.CreateDirectory(InDir);
                File.WriteAllBytes(Path.Combine(InDir, d.id + ".ceyomap"), b);
                try { File.Delete(path); } catch { }
                return Loc.T("Harita eklendi:") + " " + d.name;
            }
            catch (Exception e) { return "İçe aktarılamadı: " + e.Message; }
        }

        void Say(string s) { status = s; statusT = 5f; }

        // ---------------------------------------------------------------- kapak
        public string CaptureCover()
        {
            Game g = Game.I;
            RenderTexture rt = RenderTexture.GetTemporary(480, 270, 24);
            RenderTexture old = g.cam.targetTexture;
            g.cam.targetTexture = rt;
            g.cam.Render();
            g.cam.targetTexture = old;
            RenderTexture prev = RenderTexture.active; RenderTexture.active = rt;
            Texture2D t = new Texture2D(480, 270, TextureFormat.RGB24, false);
            t.ReadPixels(new Rect(0, 0, 480, 270), 0, 0); t.Apply();
            RenderTexture.active = prev; RenderTexture.ReleaseTemporary(rt);
            byte[] jpg = t.EncodeToJPG(60);
            Destroy(t);
            return Convert.ToBase64String(jpg);
        }

        static readonly Dictionary<string, Texture2D> coverCache = new Dictionary<string, Texture2D>();
        public static Texture2D CoverTex(MapData d)
        {
            if (d == null || string.IsNullOrEmpty(d.cover)) return null;
            Texture2D t;
            if (coverCache.TryGetValue(d.id + d.ts, out t)) return t;
            try { t = new Texture2D(2, 2, TextureFormat.RGB24, false); t.LoadImage(Convert.FromBase64String(d.cover)); }
            catch { t = null; }
            coverCache[d.id + d.ts] = t;
            return t;
        }

        // ---------------------------------------------------------------- arazi
        Material[] Mat()
        {
            if (mats != null) return mats;
            string[] fa = { "facade_ofis", "facade_tugla", "facade_apart", "facade_modern", "facade_beyaz", "facade_yesil" };
            List<Material> l = new List<Material>();
            l.Add(Mats.Tex("roof", Color.white));
            foreach (string f in fa) l.Add(Mats.Tex(f, Color.white, 0.55f));                             // 1..6
            l.Add(Mats.Color(new Color(0.36f, 0.25f, 0.16f)));                                           // 7 govde
            l.Add(Mats.Agac());                                                                          // 8 agac
            l.Add(Mats.Tex("asphalt", new Color(0.8f, 0.8f, 0.82f), 0.3f));                              // 9 asfalt
            l.Add(Mats.Color(new Color(0.93f, 0.93f, 0.9f), 0f, 0.3f));                                  // 10 beyaz
            l.Add(Mats.Color(new Color(0.95f, 0.75f, 0.1f), 0f, 0.3f));                                  // 11 sari
            l.Add(Mats.Color(new Color(0.45f, 0.45f, 0.47f), 0f, 0.1f));                                 // 12 kaya
            l.Add(Mats.Color(new Color(0.25f, 0.27f, 0.3f), 0.6f, 0.5f));                                // 13 metal
            l.Add(Mats.Tex("sidewalk", Color.white));                                                    // 14 beton
            l.Add(Mats.Color(new Color(0.12f, 0.36f, 0.55f), 0.1f, 0.85f));                              // 15 su
            l.Add(Mats.Color(new Color(0.85f, 0.35f, 0.15f), 0.3f, 0.5f));                               // 16 konteyner kirmizi
            l.Add(Mats.Color(new Color(0.2f, 0.45f, 0.8f), 0.3f, 0.5f));                                 // 17 konteyner mavi
            mats = l.ToArray();
            return mats;
        }

        void BuildArena()
        {
            if (arena != null) return;
            arena = new GameObject("harita_arazisi");
            arena.transform.position = O;
            MeshBuilder gm = new MeshBuilder(1);
            gm.Flat(0, -HALF - 40f, -HALF - 40f, HALF + 40f, HALF + 40f, -0.03f, 1f / 8f);
            gm.Make("zemin", arena.transform, new[] { Mats.Tex("grass", new Color(0.85f, 0.9f, 0.8f)) }, false);
            GameObject col = new GameObject("zemin_col");
            col.transform.SetParent(arena.transform, false);
            BoxCollider bc = col.AddComponent<BoxCollider>();
            bc.center = new Vector3(0, -0.5f, 0); bc.size = new Vector3(2f * HALF + 80f, 1f, 2f * HALF + 80f);
            for (int s = 0; s < 4; s++)
            {
                GameObject w = new GameObject("duvar");
                w.transform.SetParent(arena.transform, false);
                BoxCollider wc = w.AddComponent<BoxCollider>();
                bool alongX = s < 2; float sg = s % 2 == 0 ? 1 : -1;
                wc.center = alongX ? new Vector3(0, 40, sg * (HALF + 20f)) : new Vector3(sg * (HALF + 20f), 40, 0);
                wc.size = alongX ? new Vector3(2f * HALF + 80f, 100, 2) : new Vector3(2, 100, 2f * HALF + 80f);
            }
            items = new GameObject("parcalar").transform;
            items.SetParent(arena.transform, false);
            startMark = new GameObject("baslangic");
            startMark.transform.SetParent(arena.transform, false);
            Prims.Part(PrimitiveType.Cylinder, startMark.transform, new Vector3(0, 2.5f, 0), new Vector3(3f, 2.5f, 3f), Mats.Fade(new Color(0.2f, 1f, 0.4f, 0.35f)));
            Prims.Part(PrimitiveType.Sphere, startMark.transform, new Vector3(0, 5.4f, 0), new Vector3(1.2f, 1.2f, 1.2f), Mats.Emit(new Color(0.3f, 1f, 0.5f), 1.5f));
            selMark = new GameObject("secim");
            selMark.transform.SetParent(arena.transform, false);
            Prims.Part(PrimitiveType.Cylinder, selMark.transform, new Vector3(0, 0.15f, 0), new Vector3(1f, 0.05f, 1f), Mats.Fade(new Color(0.2f, 0.9f, 1f, 0.45f)));
            selMark.SetActive(false);
        }

        // ---------------------------------------------------------------- parca uretimi
        static void Tree(MeshBuilder mb, float s, bool pine)
        {
            mb.AgacKart(8, Vector3.zero, (pine ? 8.6f : 6.6f) * s, pine, 15f);
        }

        static void Block(MeshBuilder mb, List<Bounds> cols, float w, float d, float h, int facade)
        {
            mb.Box(new Vector3(-w / 2, 0f, -d / 2), new Vector3(w / 2, h, d / 2), 1 + facade, 0, 1f / 6f, 1f / 6.4f, 0.1f);
            mb.Box(new Vector3(-w / 2 - 0.25f, h, -d / 2 - 0.25f), new Vector3(w / 2 + 0.25f, h + 0.6f, d / 2 + 0.25f), 14, 0, 0.5f, 0.5f, 0.1f);
            cols.Add(new Bounds(new Vector3(0, h / 2, 0), new Vector3(w, h, d)));
        }

        /// <summary>Bir parcanin mesh'ini ve carpisma kutularini uretir.</summary>
        static void BuildItem(int t, int variant, MeshBuilder mb, List<Bounds> cols, out bool trigger, out bool meshCol)
        {
            trigger = false; meshCol = false;
            int f = variant % 6;
            switch (t)
            {
                case 0:   // yol
                    mb.Flat(9, -12f, -7f, 12f, 7f, 0.02f, 1f / 12f);
                    for (float x = -10f; x < 10f; x += 6f) mb.Flat(11, x, -0.1f, x + 3f, 0.1f, 0.03f, 1f);
                    mb.Flat(10, -12f, -6.6f, 12f, -6.4f, 0.03f, 1f); mb.Flat(10, -12f, 6.4f, 12f, 6.6f, 0.03f, 1f);
                    cols.Add(new Bounds(new Vector3(0, 0.1f, 0), new Vector3(24f, 0.3f, 14f))); trigger = true; break;
                case 1:   // kavsak
                    mb.Flat(9, -7f, -7f, 7f, 7f, 0.021f, 1f / 12f);
                    for (float z = -6f; z < 6f; z += 1.6f) { mb.Flat(10, -6f, z, -3f, z + 0.8f, 0.03f, 1f); mb.Flat(10, 3f, z, 6f, z + 0.8f, 0.03f, 1f); }
                    cols.Add(new Bounds(new Vector3(0, 0.1f, 0), new Vector3(14f, 0.3f, 14f))); trigger = true; break;
                case 2: Block(mb, cols, 12f, 10f, 6f, f); break;
                case 3: Block(mb, cols, 20f, 16f, 24f, f); break;
                case 4:
                    mb.Box(new Vector3(-11f, 0f, -11f), new Vector3(11f, 40f, 11f), 1 + f, 0, 1f / 6f, 1f / 6.4f, 0.1f);
                    mb.Box(new Vector3(-8f, 40f, -8f), new Vector3(8f, 64f, 8f), 1 + f, 0, 1f / 6f, 1f / 6.4f, 0.1f);
                    cols.Add(new Bounds(new Vector3(0, 20f, 0), new Vector3(22f, 40f, 22f))); cols.Add(new Bounds(new Vector3(0, 52f, 0), new Vector3(16f, 24f, 16f))); break;
                case 5: Block(mb, cols, 34f, 22f, 10f, f); break;
                case 6: Tree(mb, 1f + 0.05f * f, false); cols.Add(new Bounds(new Vector3(0, 1.5f, 0), new Vector3(0.9f, 3f, 0.9f))); break;
                case 7: Tree(mb, 1f + 0.05f * f, true); cols.Add(new Bounds(new Vector3(0, 1.5f, 0), new Vector3(0.9f, 3f, 0.9f))); break;
                case 8:
                    mb.AddMesh(Prims.LowSphere(), Matrix4x4.TRS(new Vector3(0, 1.4f, 0), Quaternion.Euler(0, 20f * f, 0), new Vector3(6f, 3.6f, 5f)), 12);
                    cols.Add(new Bounds(new Vector3(0, 1.4f, 0), new Vector3(4.6f, 2.8f, 3.8f))); break;
                case 9: Ramp(mb, cols, 8f, 14f, 2.6f); meshCol = true; break;
                case 10: Ramp(mb, cols, 10f, 28f, 6.5f); meshCol = true; break;
                case 11:
                    mb.Box(new Vector3(-6f, 0f, -0.5f), new Vector3(6f, 3f, 0.5f), 14, 14, 0.2f, 0.2f, 0.2f);
                    cols.Add(new Bounds(new Vector3(0, 1.5f, 0), new Vector3(12f, 3f, 1f))); break;
                case 12:
                    mb.Box(new Vector3(-0.12f, 0f, -0.12f), new Vector3(0.12f, 8f, 0.12f), 13, 13, 1f, 1f, 1f);
                    mb.Box(new Vector3(-0.1f, 7.7f, -0.1f), new Vector3(2.2f, 7.9f, 0.1f), 13, 13, 1f, 1f, 1f);
                    mb.Box(new Vector3(1.7f, 7.5f, -0.3f), new Vector3(2.4f, 7.7f, 0.3f), 10, 10, 1f, 1f, 1f);
                    cols.Add(new Bounds(new Vector3(0, 4f, 0), new Vector3(0.5f, 8f, 0.5f))); break;
                case 13:
                    mb.Flat(9, -15f, -10f, 15f, 10f, 0.02f, 1f / 10f);
                    for (float x = -13f; x <= 13f; x += 4.3f) mb.Flat(10, x, -9f, x + 0.15f, -3f, 0.03f, 1f);
                    for (float x = -13f; x <= 13f; x += 4.3f) mb.Flat(10, x, 3f, x + 0.15f, 9f, 0.03f, 1f);
                    cols.Add(new Bounds(new Vector3(0, 0.1f, 0), new Vector3(30f, 0.3f, 20f))); trigger = true; break;
                case 14:
                    mb.Flat(15, -15f, -10f, 15f, 10f, 0.06f, 1f / 20f);
                    cols.Add(new Bounds(new Vector3(0, 0.1f, 0), new Vector3(30f, 0.3f, 20f))); trigger = true; break;
                case 15:
                    mb.Box(new Vector3(-6f, 0f, -1.25f), new Vector3(6f, 2.6f, 1.25f), f % 2 == 0 ? 16 : 17, 13, 0.2f, 0.2f, 0.2f);
                    cols.Add(new Bounds(new Vector3(0, 1.3f, 0), new Vector3(12f, 2.6f, 2.5f))); break;
                case 16:
                    mb.Box(new Vector3(-8f, 4.8f, -6f), new Vector3(8f, 5.5f, 6f), 10, 0, 1f, 1f, 0.1f);
                    foreach (Vector3 p in new[] { new Vector3(-6.5f, 0f, -4.5f), new Vector3(6.5f, 0f, -4.5f), new Vector3(-6.5f, 0f, 4.5f), new Vector3(6.5f, 0f, 4.5f) })
                    { mb.Box(p + new Vector3(-0.25f, 0f, -0.25f), p + new Vector3(0.25f, 4.8f, 0.25f), 13, 13, 1f, 1f, 1f); cols.Add(new Bounds(p + new Vector3(0, 2.4f, 0), new Vector3(0.5f, 4.8f, 0.5f))); }
                    mb.Box(new Vector3(-5f, 0f, 7f), new Vector3(5f, 3.4f, 11f), 1 + f, 0, 1f / 6f, 1f / 6.4f, 0.1f);
                    cols.Add(new Bounds(new Vector3(0, 1.7f, 9f), new Vector3(10f, 3.4f, 4f)));
                    mb.Flat(9, -9f, -7f, 9f, 7f, 0.02f, 1f / 10f); break;
                case 17:  // kopru: alcak platform + iki rampa (uzunluk 40)
                    mb.Box(new Vector3(-5f, 3.4f, -10f), new Vector3(5f, 4f, 10f), 14, 9, 0.2f, 0.2f, 0.1f);
                    cols.Add(new Bounds(new Vector3(0, 3.7f, 0), new Vector3(10f, 0.6f, 20f)));
                    BoxRampAt(mb, cols, 0f, 10f, 20f, 3.7f, 1); BoxRampAt(mb, cols, 0f, -10f, 20f, 3.7f, -1); meshCol = true; break;
                case 18:  // halka: yarim boru benzeri yan duvarlar
                    mb.Box(new Vector3(-9f, 0f, -12f), new Vector3(-8f, 2f, 12f), 14, 14, 0.2f, 0.2f, 0.2f);
                    mb.Box(new Vector3(8f, 0f, -12f), new Vector3(9f, 2f, 12f), 14, 14, 0.2f, 0.2f, 0.2f);
                    mb.Flat(9, -8f, -12f, 8f, 12f, 0.02f, 1f / 10f);
                    cols.Add(new Bounds(new Vector3(-8.5f, 1f, 0), new Vector3(1f, 2f, 24f))); cols.Add(new Bounds(new Vector3(8.5f, 1f, 0), new Vector3(1f, 2f, 24f))); break;
            }
        }

        static void BoxRampAt(MeshBuilder mb, List<Bounds> cols, float cx, float z0, float len, float h, int dir)
        {
            // rampanin dusuk ucu z0 + dir*len, yuksek ucu z0
            float hw = 5f, zl = z0 + dir * len, zh = z0;
            Vector3 bl = new Vector3(cx - hw, 0f, zl), tl = new Vector3(cx - hw, h, zh), tr = new Vector3(cx + hw, h, zh), br = new Vector3(cx + hw, 0f, zl);
            // ust yuz (yukari bakar)
            if (dir > 0) mb.Quad(9, br, tr, tl, bl, new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0));
            else mb.Quad(9, bl, tl, tr, br, new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0));
        }

        static void Ramp(MeshBuilder mb, List<Bounds> cols, float w, float l, float h)
        {
            float x0 = -w / 2, x1 = w / 2, z0 = -l / 2, z1 = l / 2;
            mb.Quad(14, new Vector3(x0, 0, z0), new Vector3(x0, h, z1), new Vector3(x1, h, z1), new Vector3(x1, 0, z0), new Vector2(0, 0), new Vector2(0, l / 4f), new Vector2(w / 4f, l / 4f), new Vector2(w / 4f, 0));
            mb.Quad(14, new Vector3(x1, 0, z1), new Vector3(x1, h, z1), new Vector3(x0, h, z1), new Vector3(x0, 0, z1), Vector2.zero, Vector2.up, Vector2.one, Vector2.right);
            mb.Quad(14, new Vector3(x0, 0, z1), new Vector3(x0, h, z1), new Vector3(x0, 0, z0), new Vector3(x0, 0, z0), Vector2.zero, Vector2.up, Vector2.right, Vector2.right);
            mb.Quad(14, new Vector3(x1, 0, z0), new Vector3(x1, h, z1), new Vector3(x1, 0, z1), new Vector3(x1, 0, z1), Vector2.zero, Vector2.up, Vector2.right, Vector2.right);
            cols.Add(new Bounds(new Vector3(0, h / 2, 0), new Vector3(w, h, l)));
        }

        Inst Spawn(Obj d)
        {
            GameObject go = new GameObject(Names[d.t]);
            go.transform.SetParent(items, false);
            go.transform.localPosition = new Vector3(d.x, 0f, d.z);
            go.transform.localRotation = Quaternion.Euler(0f, d.yaw, 0f);
            go.transform.localScale = Vector3.one * d.s;
            MeshBuilder mb = new MeshBuilder(18);
            List<Bounds> cols = new List<Bounds>();
            bool trig, meshCol;
            BuildItem(d.t, d.v, mb, cols, out trig, out meshCol);
            mb.Attach(go, Mat(), d.t != 0 && d.t != 1 && d.t != 13 && d.t != 14);
            if (meshCol)
            {
                MeshCollider mc = go.AddComponent<MeshCollider>();
                mc.sharedMesh = go.GetComponent<MeshFilter>().sharedMesh;
                foreach (Bounds b in cols) { BoxCollider bc = go.AddComponent<BoxCollider>(); bc.center = b.center; bc.size = b.size; bc.isTrigger = true; }   // secim icin
            }
            else
                foreach (Bounds b in cols) { BoxCollider bc = go.AddComponent<BoxCollider>(); bc.center = b.center; bc.size = b.size; bc.isTrigger = trig; }
            Inst it = new Inst { d = d, go = go };
            insts.Add(it);
            return it;
        }

        // ---------------------------------------------------------------- giris / cikis
        public string OpenEditor(MapData d)
        {
            Game g = Game.I;
            if (g == null) return "Oyun hazır değil.";
            if (Online.InRoom) return "Harita Yap online odada kullanılamaz.";
            if (!Unlocked) return "Önce Harita Yap'ı aç.";
            Begin(d, false);
            return null;
        }

        public string PlayMap(MapData d)
        {
            Game g = Game.I;
            if (g == null) return "Oyun hazır değil.";
            if (Online.InRoom) return "Harita online odada oynanamaz.";
            Begin(d, true);
            return null;
        }

        void Begin(MapData d, bool play)
        {
            Game g = Game.I;
            cur = d; readOnly = play && d != null && !IsMine(d); fromEditor = !play;
            if (g.state == GameState.Title) { g.StartPlay(); }
            BuildArena();
            foreach (Inst i in insts) if (i.go != null) Destroy(i.go);
            insts.Clear();
            foreach (Obj o in d.o) Spawn(o);
            startMark.transform.localPosition = new Vector3(d.sx, 0f, d.sz);
            if (!Active)
            {
                Active = true;
                Gece.forceMin = 13 * 60; Hava.forceState = 0;       // harita her zaman gunduz ve acik hava
                if (Population.I != null) { savedTraffic = Population.I.trafficTarget; savedPed = Population.I.pedTarget; Population.I.trafficTarget = 0; Population.I.pedTarget = 0; }
                if (Missions.I != null) { Missions.I.external = true; Missions.I.ClearTarget(); }
                if (g.inCar) g.ExitCar(true);
            }
            armed = -1; sel = null; selMark.SetActive(false);
            if (play) StartPlaying(); else StartEditing();
        }

        public static bool IsMine(MapData d) { return File.Exists(Path.Combine(MyDir, d.id + ".json")); }

        void StartEditing()
        {
            Game g = Game.I;
            Editing = true;
            startMark.SetActive(true);
            tgt = O + new Vector3(cur.sx, 0f, cur.sz + 20f); camH = 90f; camYaw = 0f;
            g.player.Teleport(O + new Vector3(cur.sx, 0.5f, cur.sz), 0f);
            g.rig.manual = true;
            g.SetState(GameState.Editor);
            PlaceCam();
        }

        void StartPlaying()
        {
            Game g = Game.I;
            Editing = false;
            startMark.SetActive(false);
            selMark.SetActive(false);
            g.SetState(GameState.Playing);
            g.rig.manual = false;
            Vector3 sp = O + new Vector3(cur.sx, 0.5f, cur.sz);
            g.player.Teleport(sp + new Vector3(4f, 0f, 0f), 0f);
            Vehicle sc = g.startCar != null ? g.startCar : g.lastCar;
            Debug.Log("HaritaYap: baslangic araci=" + (sc != null ? sc.name : "yok") + " startCar=" + (g.startCar != null));
            if (sc != null)
            {
                if (g.inCar) g.ExitCar(true);
                sc.gameObject.SetActive(true);
                sc.Teleport(sp + Vector3.up * 0.4f, Quaternion.identity);
                g.EnterCar(sc);
                Debug.Log("HaritaYap: araba sonrasi inCar=" + g.inCar);
            }
            g.rig.SnapBehind();
            if (readOnly) g.Big(cur.name, new Color(0.4f, 0.9f, 1f), 2.5f);
        }

        /// <summary>Oynarken editore don (kendi harita) ya da haritadan cik.</summary>
        public void StopPlaying()
        {
            Game g = Game.I;
            if (fromEditor && !readOnly)
            {
                if (g.inCar) g.ExitCar(true);
                StartEditing();
            }
            else Leave();
        }

        public void Leave()
        {
            Game g = Game.I;
            if (!Active) return;
            Active = false; Editing = false;
            Gece.forceMin = -1; Hava.forceState = -1;
            foreach (Inst i in insts) if (i.go != null) Destroy(i.go);
            insts.Clear();
            if (arena != null) { Destroy(arena); arena = null; }
            if (Population.I != null) { Population.I.trafficTarget = savedTraffic > 0 ? savedTraffic : 24; Population.I.pedTarget = savedPed > 0 ? savedPed : 36; }
            if (Missions.I != null) { Missions.I.external = false; Missions.I.ClearTarget(); }
            if (g.inCar) g.ExitCar(true);
            Vector3 home = new Vector3(City.BC(3) - 3f, City.CURB + 0.1f, City.BC(3) - 30.5f);
            if (g.startCar != null) g.startCar.Teleport(home + new Vector3(-4f, 0.4f, 0f), Quaternion.Euler(0, 90f, 0));
            g.player.Teleport(home, 90f);
            g.ToTitle();
        }

        /// <summary>Game.ToTitle'dan: haritadayken ana menuye donuluyorsa temizle.</summary>
        public static void OnToTitle()
        {
            if (Active && I != null && Game.I != null && Game.I.state != GameState.Title) { }
        }

        // ---------------------------------------------------------------- duzenleme
        public void SetView(float h, float lx, float lz) { camH = h; tgt = O + new Vector3(lx, 0f, lz); }

        void PlaceCam()
        {
            Game g = Game.I;
            Transform ct = g.cam.transform;
            Quaternion r = Quaternion.Euler(0f, camYaw, 0f);
            ct.position = tgt + r * new Vector3(0f, camH, -camH * 0.7f);
            ct.rotation = Quaternion.LookRotation(tgt - ct.position);
            g.cam.fieldOfView = 55f;
            g.cam.farClipPlane = Mathf.Max(g.cam.farClipPlane, 1500f);
        }

        bool GroundHit(Vector2 screen, out Vector3 p)
        {
            Camera c = Game.I.cam;
            Ray ray = c.ScreenPointToRay(new Vector3(screen.x, screen.y, 0f));
            p = Vector3.zero;
            if (Mathf.Abs(ray.direction.y) < 0.001f) return false;
            float t = (O.y - ray.origin.y) / ray.direction.y;
            if (t < 0f) return false;
            p = ray.origin + ray.direction * t;
            return true;
        }

        Inst PickInst(Vector2 screen)
        {
            Camera c = Game.I.cam;
            Ray ray = c.ScreenPointToRay(new Vector3(screen.x, screen.y, 0f));
            RaycastHit[] hs = Physics.RaycastAll(ray, 2500f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide);
            Array.Sort(hs, (a, b) => a.distance.CompareTo(b.distance));
            foreach (RaycastHit h in hs)
                foreach (Inst i in insts) if (i.go != null && h.collider.gameObject == i.go) return i;
            return null;
        }

        bool OverUi(Vector2 touchPos)
        {
            Vector2 gp = new Vector2(touchPos.x, Screen.height - touchPos.y);
            foreach (Rect r in uiRects) if (r.Contains(gp)) return true;
            return false;
        }

        static float Snap(float v, float g) { return Mathf.Round(v / g) * g; }

        public void Select(Inst i)
        {
            sel = i;
            selMark.SetActive(i != null);
            if (i != null) UpdateSelMark();
        }

        void UpdateSelMark()
        {
            if (sel == null || sel.go == null) { selMark.SetActive(false); return; }
            Bounds b = new Bounds(sel.go.transform.position, Vector3.zero);
            foreach (Collider c in sel.go.GetComponents<Collider>()) b.Encapsulate(c.bounds);
            float r = Mathf.Max(3f, Mathf.Max(b.size.x, b.size.z) * 0.6f);
            selMark.transform.position = new Vector3(sel.go.transform.position.x, 0.05f, sel.go.transform.position.z);
            selMark.transform.localScale = new Vector3(r * 2f, 1f, r * 2f);
        }

        public Inst PlaceAt(int type, Vector3 world)
        {
            if (insts.Count >= MaxObj) { Say("En fazla " + MaxObj + " parça koyabilirsin."); return null; }
            Obj d = new Obj { t = type, s = 1f, v = UnityEngine.Random.Range(0, 6) };
            SmartSnap(d, world.x - O.x, world.z - O.z, null);
            cur.o.Add(d);
            Inst it = Spawn(d);
            Select(it);
            return it;
        }


        // ---------------------------------------------------------------- akilli hizalama (yollar birbirine tam oturur)
        const float RoadLen = 12f, JunHalf = 7f;

        static void Joints(Obj o, List<Vector4> outJ)   // x,y = nokta (x,z), z,w = disari yon
        {
            if (o.t == 0)
            {
                float r = o.yaw * Mathf.Deg2Rad;
                Vector2 dir = new Vector2(Mathf.Cos(r), -Mathf.Sin(r));
                outJ.Add(new Vector4(o.x + dir.x * RoadLen, o.z + dir.y * RoadLen, dir.x, dir.y));
                outJ.Add(new Vector4(o.x - dir.x * RoadLen, o.z - dir.y * RoadLen, -dir.x, -dir.y));
            }
            else if (o.t == 1)
            {
                outJ.Add(new Vector4(o.x + JunHalf, o.z, 1f, 0f)); outJ.Add(new Vector4(o.x - JunHalf, o.z, -1f, 0f));
                outJ.Add(new Vector4(o.x, o.z + JunHalf, 0f, 1f)); outJ.Add(new Vector4(o.x, o.z - JunHalf, 0f, -1f));
            }
        }

        /// <summary>d'nin x,z (ve yol ise yon) degerini verilen konuma gore hizalar. lx,lz = arena yerel konumu.</summary>
        void SmartSnap(Obj d, float lx, float lz, Obj ignore)
        {
            float lim = HALF - 4f;
            if (d.t <= 1)
            {
                List<Vector4> js = new List<Vector4>();
                foreach (Obj o in cur.o) if (o != d && o != ignore && o.t <= 1) Joints(o, js);
                float best = 24f; bool found = false; float bx = 0, bz = 0, byaw = d.yaw;
                foreach (Vector4 j in js)
                {
                    float off = d.t == 0 ? RoadLen : JunHalf;
                    float cx = j.x + j.z * off, cz = j.y + j.w * off;
                    float dist = Mathf.Sqrt((cx - lx) * (cx - lx) + (cz - lz) * (cz - lz));
                    if (dist >= best) continue;
                    bool taken = false;
                    foreach (Obj o in cur.o) if (o != d && o != ignore && o.t <= 1 && Mathf.Abs(o.x - cx) < 1.5f && Mathf.Abs(o.z - cz) < 1.5f) { taken = true; break; }
                    if (taken) continue;
                    best = dist; found = true; bx = cx; bz = cz;
                    if (d.t == 0) byaw = Mathf.Repeat(Mathf.Atan2(-j.w, j.z) * Mathf.Rad2Deg, 180f);
                }
                if (found) { d.x = Mathf.Clamp(bx, -lim, lim); d.z = Mathf.Clamp(bz, -lim, lim); if (d.t == 0) d.yaw = byaw; return; }
                d.x = Mathf.Clamp(Snap(lx, 1f), -lim, lim); d.z = Mathf.Clamp(Snap(lz, 1f), -lim, lim);
                if (d.t == 0) d.yaw = Mathf.Round(d.yaw / 90f) * 90f;
                return;
            }
            d.x = Mathf.Clamp(Snap(lx, 2f), -lim, lim); d.z = Mathf.Clamp(Snap(lz, 2f), -lim, lim);
        }

        // ---------------------------------------------------------------- otomatik sehir (kurallara dayali kucuk "yapay zeka")
        // Yollar 24 m, kavsaklar 14 m: iki kavsak arasi 2 yol parcasi = 62 m. Bloklar 48x48 m.
        public string AutoCity(int nodes, int seed)
        {
            if (cur == null || !Editing) return "Önce editörü aç.";
            const float PITCH = 62f;
            nodes = Mathf.Clamp(nodes, 3, 13);
            System.Random r = new System.Random(seed);
            List<Obj> n = new List<Obj>();
            float c0 = (nodes - 1) / 2f;
            for (int i = 0; i < nodes; i++)
                for (int j = 0; j < nodes; j++)
                {
                    float x = (i - c0) * PITCH, z = (j - c0) * PITCH;
                    n.Add(new Obj { t = 1, x = x, z = z, s = 1f });
                    if (i < nodes - 1) { n.Add(new Obj { t = 0, x = x + 19f, z = z, yaw = 0f, s = 1f }); n.Add(new Obj { t = 0, x = x + 43f, z = z, yaw = 0f, s = 1f }); }
                    if (j < nodes - 1) { n.Add(new Obj { t = 0, x = x, z = z + 19f, yaw = 90f, s = 1f }); n.Add(new Obj { t = 0, x = x, z = z + 43f, yaw = 90f, s = 1f }); }
                    // kavsak koselerine lamba
                    foreach (float sx in new[] { -9f, 9f }) foreach (float sz in new[] { -9f, 9f })
                        if (r.NextDouble() < 0.6) n.Add(new Obj { t = 12, x = x + sx, z = z + sz, yaw = Mathf.Atan2(sx, sz) * Mathf.Rad2Deg + 180f, s = 1f });
                }
            float rad = (nodes - 1) * PITCH * 0.5f + 1f;
            for (int i = 0; i < nodes - 1; i++)
                for (int j = 0; j < nodes - 1; j++)
                {
                    float bx = (i - c0 + 0.5f) * PITCH, bz = (j - c0 + 0.5f) * PITCH;   // blok merkezi (48x48 ic alan)
                    float dd = Mathf.Sqrt(bx * bx + bz * bz) / Mathf.Max(1f, rad);     // 0 merkez .. 1 kenar
                    double roll = r.NextDouble();
                    if (dd < 0.28f && roll < 0.8)
                        n.Add(new Obj { t = 4, x = bx, z = bz, yaw = 0f, s = 1f, v = r.Next(0, 6) });                       // gokdelen
                    else if (dd < 0.6f && roll < 0.85)
                    {
                        for (int a = -1; a <= 1; a += 2) for (int b = -1; b <= 1; b += 2)
                        {
                            float ax = bx + a * 12f, az = bz + b * 12.5f;
                            if (r.NextDouble() < 0.7) n.Add(new Obj { t = 3, x = ax, z = az, yaw = (b > 0 ? 180f : 0f), s = 1f, v = r.Next(0, 6) }); // apartmanlar (20x16)
                            else { n.Add(new Obj { t = 6, x = ax - 4f, z = az, s = 1f }); n.Add(new Obj { t = 6, x = ax + 4f, z = az + 3f, s = 1f }); n.Add(new Obj { t = 7, x = ax, z = az - 4f, s = 1f }); }
                        }
                    }
                    else if (roll < 0.1) { n.Add(new Obj { t = 14, x = bx, z = bz, s = 1f }); n.Add(new Obj { t = 6, x = bx - 20f, z = bz - 18f, s = 1f }); n.Add(new Obj { t = 6, x = bx + 20f, z = bz + 18f, s = 1f }); }   // havuzlu park
                    else if (roll < 0.2) { n.Add(new Obj { t = 13, x = bx, z = bz - 12f, s = 1f }); n.Add(new Obj { t = 13, x = bx, z = bz + 12f, s = 1f }); }                                   // otopark
                    else if (dd > 0.7f && roll < 0.35) n.Add(new Obj { t = 5, x = bx, z = bz, yaw = 0f, s = 1f, v = r.Next(0, 6) });                                                         // depo (34x22)
                    else if (roll < 0.45) n.Add(new Obj { t = 16, x = bx, z = bz, yaw = 0f, s = 1f });                                                                                          // benzinlik
                    else
                    {
                        for (int a = -1; a <= 1; a++) for (int b = -1; b <= 1; b++)
                        {
                            double q = r.NextDouble();
                            float hx = bx + a * 16f, hz = bz + b * 16f;
                            if (q < 0.72) n.Add(new Obj { t = 2, x = hx, z = hz, yaw = (b >= 0 ? 180f : 0f), s = 1f, v = r.Next(0, 6) });  // evler (12x10)
                            else if (q < 0.9) n.Add(new Obj { t = r.Next(0, 2) == 0 ? 6 : 7, x = hx, z = hz, s = 1f });
                        }
                    }
                    // blok kenarlarina agac sirasi
                    if (r.NextDouble() < 0.7) for (float t = -20f; t <= 20f; t += 10f) n.Add(new Obj { t = 6, x = bx + t, z = bz - 22.5f, s = 1f, v = r.Next(0, 6) });
                }
            int free = MaxObj - cur.o.Count;
            if (n.Count > free) return "Çok büyük: en fazla " + free + " parça sığar. Daha küçük seç.";
            foreach (Obj o in n) { if (Mathf.Abs(o.x) > HALF - 4f || Mathf.Abs(o.z) > HALF - 4f) continue; cur.o.Add(o); Spawn(o); }
            cur.sx = 0f; cur.sz = Mathf.Round(c0) == c0 ? 19f : 0f;
            if (nodes % 2 == 0) { cur.sx = -PITCH * 0.5f; cur.sz = -PITCH * 0.5f + 19f; }
            startMark.transform.localPosition = new Vector3(cur.sx, 0f, cur.sz);
            Select(null);
            Say("Şehir kuruldu: " + n.Count + " parça. Kaydetmeyi unutma.");
            return null;
        }

        public void ClearAll()
        {
            foreach (Inst i in insts) if (i.go != null) Destroy(i.go);
            insts.Clear(); cur.o.Clear(); Select(null);
            Say("Harita temizlendi.");
        }

        public void Rotate(float deg) { if (sel == null) return; if (sel.d.t <= 1) deg = 90f; sel.d.yaw = Mathf.Repeat(sel.d.yaw + deg, 360f); sel.go.transform.localRotation = Quaternion.Euler(0f, sel.d.yaw, 0f); UpdateSelMark(); }
        public void Scale(float k)
        {
            if (sel == null || sel.d.t <= 1) return;
            sel.d.s = Mathf.Clamp(sel.d.s * k, 0.4f, 4f);
            sel.go.transform.localScale = Vector3.one * sel.d.s;
            UpdateSelMark();
        }
        public void Delete()
        {
            if (sel == null) return;
            cur.o.Remove(sel.d); insts.Remove(sel); Destroy(sel.go);
            Select(null);
        }
        public void Duplicate()
        {
            if (sel == null || insts.Count >= MaxObj) return;
            Obj n = new Obj { t = sel.d.t, x = Mathf.Clamp(sel.d.x + 6f, -HALF + 4f, HALF - 4f), z = sel.d.z, yaw = sel.d.yaw, s = sel.d.s, v = sel.d.v };
            cur.o.Add(n);
            Select(Spawn(n));
        }

        public string Save()
        {
            if (cur == null) return null;
            if (string.IsNullOrEmpty(cur.name.Trim())) cur.name = Loc.T("Yeni harita");
            try { SaveMine(cur); return Loc.T("Kaydedildi."); }
            catch (Exception e) { return "Kaydedilemedi: " + e.Message; }
        }

        void LateUpdate()
        {
            if (statusT > 0f) statusT -= Time.unscaledDeltaTime;
            Game g = Game.I;
            if (g == null || !Active) return;
            if (g.state != GameState.Editor || !Editing || cur == null) return;
            // dokunma: 1 parmak = kaydir / (secili parcayi) tasi / dokun = koy ya da sec; 2 parmak = yakinlastir + dondur
            float k = camH / Mathf.Max(300f, Screen.height) * 1.25f;
            if (Input.touchCount >= 2)
            {
                Touch a = Input.GetTouch(0), b = Input.GetTouch(1);
                if (!OverUi(a.position) && !OverUi(b.position) || pinching)
                {
                    float dist = Vector2.Distance(a.position, b.position);
                    float ang = Mathf.Atan2(b.position.y - a.position.y, b.position.x - a.position.x) * Mathf.Rad2Deg;
                    if (pinching)
                    {
                        camH = Mathf.Clamp(camH * (lastPinch / Mathf.Max(10f, dist)), 14f, 520f);
                        camYaw -= Mathf.DeltaAngle(lastAng, ang);
                    }
                    pinching = true; lastPinch = dist; lastAng = ang; touchId = -1;
                }
            }
            else
            {
                pinching = false;
                if (Input.touchCount == 1)
                {
                    Touch t = Input.GetTouch(0);
                    if (t.phase == TouchPhase.Began && !OverUi(t.position))
                    {
                        touchId = t.fingerId; touchStart = t.position; touchMoved = false; touchT = Time.unscaledTime; touchDragObj = false;
                        if (sel != null && armed < 0)
                        {
                            Inst h = PickInst(t.position);
                            Vector3 sp = Game.I.cam.WorldToScreenPoint(sel.go.transform.position);
                            float near = Mathf.Max(110f, Screen.height * 0.2f);
                            touchDragObj = h == sel || (sp.z > 0f && Vector2.Distance(new Vector2(sp.x, sp.y), t.position) < near);
                            Vector3 g0;
                            if (touchDragObj && GroundHit(t.position, out g0)) grabOff = new Vector2(sel.d.x + O.x - g0.x, sel.d.z + O.z - g0.z); else grabOff = Vector2.zero;
                        }
                    }
                    else if (t.fingerId == touchId)
                    {
                        if (t.phase == TouchPhase.Moved || t.phase == TouchPhase.Stationary)
                        {
                            if (!touchMoved && Vector2.Distance(t.position, touchStart) > 18f) touchMoved = true;
                            if (touchMoved)
                            {
                                if (touchDragObj && sel != null)
                                {
                                    Vector3 gp;
                                    if (GroundHit(t.position, out gp))
                                    {
                                        SmartSnap(sel.d, gp.x + grabOff.x - O.x, gp.z + grabOff.y - O.z, sel.d);
                                        sel.go.transform.localPosition = new Vector3(sel.d.x, 0f, sel.d.z);
                                        sel.go.transform.localRotation = Quaternion.Euler(0f, sel.d.yaw, 0f);
                                        UpdateSelMark();
                                    }
                                }
                                else
                                {
                                    Quaternion r = Quaternion.Euler(0f, camYaw, 0f);
                                    Vector3 d = r * new Vector3(-t.deltaPosition.x, 0f, -t.deltaPosition.y) * k;
                                    tgt = new Vector3(Mathf.Clamp(tgt.x + d.x, O.x - HALF, O.x + HALF), 0f, Mathf.Clamp(tgt.z + d.z, O.z - HALF, O.z + HALF));
                                }
                            }
                        }
                        else if (t.phase == TouchPhase.Ended)
                        {
                            if (!touchMoved && Time.unscaledTime - touchT < 0.6f) Tap(t.position);
                            touchId = -1;
                        }
                        else if (t.phase == TouchPhase.Canceled) touchId = -1;
                    }
                }
                else touchId = -1;
            }
            if (!Application.isMobilePlatform) EditorMouse();
            PlaceCam();
        }

        // bilgisayarda deneme: sol tik = dokun, sag tus surukle = kaydir, tekerlek = yakinlastir
        Vector3 lastMouse;
        void EditorMouse()
        {
            float k = camH / Mathf.Max(300f, Screen.height) * 1.25f;
            Vector3 m = Input.mousePosition;
            if (Input.GetMouseButton(1))
            {
                Vector3 dm = m - lastMouse;
                Quaternion r = Quaternion.Euler(0f, camYaw, 0f);
                Vector3 d = r * new Vector3(-dm.x, 0f, -dm.y) * k;
                tgt += new Vector3(d.x, 0f, d.z);
            }
            camH = Mathf.Clamp(camH - Input.mouseScrollDelta.y * camH * 0.1f, 14f, 520f);
            if (Input.GetMouseButtonDown(0) && !OverUi(m)) Tap(m);
            lastMouse = m;
        }

        void Tap(Vector2 pos)
        {
            Vector3 gp;
            if (armed == StartId)
            {
                if (GroundHit(pos, out gp)) { cur.sx = Mathf.Clamp(Snap(gp.x - O.x, 2f), -HALF + 20f, HALF - 20f); cur.sz = Mathf.Clamp(Snap(gp.z - O.z, 2f), -HALF + 20f, HALF - 20f); startMark.transform.localPosition = new Vector3(cur.sx, 0f, cur.sz); }
                armed = -1;
                return;
            }
            if (armed >= 0)
            {
                if (GroundHit(pos, out gp)) PlaceAt(armed, gp);
                return;
            }
            Select(PickInst(pos));
        }

        public void CaptureCoverAsync() { StartCoroutine(CoverRoutine()); }
        System.Collections.IEnumerator CoverRoutine()
        {
            yield return new WaitForEndOfFrame();
            if (cur != null) { cur.cover = CaptureCover(); Say("Kapak fotoğrafı alındı."); }
        }

        public void TestPlay() { readOnly = false; fromEditor = true; StartPlaying(); }

        // ---------------------------------------------------------------- test yardimcilari
        public void DebugBuild(int count, int seed)
        {
            System.Random r = new System.Random(seed);
            for (int i = 0; i < count; i++)
                cur.o.Add(new Obj { t = r.Next(0, Names.Length), x = Snap((float)(r.NextDouble() * 400 - 200), 2f), z = Snap((float)(r.NextDouble() * 400 - 200), 2f) + 60f, yaw = r.Next(0, 4) * 90f, s = 1f, v = r.Next(0, 6) });
        }
    }
}
