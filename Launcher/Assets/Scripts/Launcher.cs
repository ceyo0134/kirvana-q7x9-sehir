using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Networking;
using UnityEngine.UI;
using Process = System.Diagnostics.Process;
using ProcessStartInfo = System.Diagnostics.ProcessStartInfo;

namespace CeyoLauncher
{
    /// <summary>
    /// Ceyo Launcher: surum listesini indirme deposundan ceker, imzasini dogrular, indirir, kurar ve oyunu acar.
    /// Her surum ayri klasorde durur; eskiler silinmeden oynanabilir.
    /// </summary>
    public class Launcher : MonoBehaviour
    {
        const string Depo = "https://github.com/ceyo0134/ceyo-city-indir";
        const string Discord = "https://discord.gg/u8y9trJrpX";
        const float W = 1200f, H = 675f;

        enum Is { Bos, Indiriyor, Kontrol, Kuruyor, Oyunda }

        readonly List<Bilgi> liste = new List<Bilgi>();
        Bilgi sec;
        Is isler = Is.Bos;
        bool internet = true, listeGeldi, durdur, otoDenendi;
        string hata = "", kaynak;
        float sonBakis = -999f;
        long ilerleme;                  // baska is parcacigindan yazilir (Interlocked)
        Process oyun;
        float oyunBasi;

        // arayuz
        RawImage[] fon = new RawImage[2];
        Texture2D[] fonlar;
        int fonNo;
        float fonT;
        Text surumYazi, surumAlt, durumYazi, ayrintiYazi, anaYazi, notBaslik, notYazi;
        Button ana, surumDugme;
        Image cubukArka, cubuk;
        GameObject perde, yeniLauncher;
        RectTransform satirlar;
        Text otoYazi;
        Image otoIsaret;
        string silinecek = "";

        static string Kok
        {
            get
            {
                string b = Application.platform == RuntimePlatform.WindowsPlayer ? Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData) : Application.persistentDataPath;
                return Path.Combine(b, "Ceyo City");
            }
        }
        static string Klasor(Bilgi b) { return Path.Combine(Path.Combine(Kok, "surumler"), b.surum); }
        static string Exe(Bilgi b) { return Path.Combine(Klasor(b), "CeyoCity.exe"); }
        static bool Kurulu(Bilgi b) { return b != null && File.Exists(Path.Combine(Klasor(b), "bilgi.json")) && File.Exists(Exe(b)); }
        static string Parca(Bilgi b) { return Path.Combine(Path.Combine(Kok, "indirilen"), b.surum + ".zip.part"); }
        bool EnYeni(Bilgi b) { return liste.Count > 0 && b == liste[0]; }
        static bool Oto { get { return PlayerPrefs.GetInt("oto", 1) == 1; } set { PlayerPrefs.SetInt("oto", value ? 1 : 0); PlayerPrefs.Save(); } }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot() { new GameObject("Launcher").AddComponent<Launcher>(); }

        void Awake()
        {
            Application.runInBackground = true;
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = 60;
            Pencere.Bul();
            string[] a = Environment.GetCommandLineArgs();
            string test = null;
            for (int i = 0; i + 1 < a.Length; i++) { if (a[i] == "-kaynak") kaynak = a[i + 1].TrimEnd('/'); if (a[i] == "-ltest") test = a[i + 1]; }
            // buyuk (2K/4K) ekranda pencere kucucuk kalmasin
            if (test == null)
            {
                int ew = Display.main.systemWidth, eh = Display.main.systemHeight;
                float k = Mathf.Clamp(Mathf.Floor(eh / 1080f * 2f) / 2f, 1f, 2.5f);
                k = Mathf.Max(0.6f, Mathf.Min(k, Mathf.Min((ew - 20) / W, (eh - 90) / H)));      // kucuk ekrana sigsin
                Screen.SetResolution((int)(W * k), (int)(H * k), FullScreenMode.Windowed);
            }
            Ui.Hazirla();
            Kur();
            YukluleriOku();
            Sec(null);
            StartCoroutine(Bak());
            if (test != null) StartCoroutine(Test(test));
        }

        // ================================================================ surum listesi
        /// <summary>Diskte kurulu surumler (internet yokken de oynanabilsin).</summary>
        void YukluleriOku()
        {
            try
            {
                string d = Path.Combine(Kok, "surumler");
                if (!Directory.Exists(d)) return;
                foreach (string k in Directory.GetDirectories(d))
                {
                    string f = Path.Combine(k, "bilgi.json");
                    if (!File.Exists(f)) continue;
                    Bilgi b = Imza.Ac(JsonUtility.FromJson<Imzali>(File.ReadAllText(f)));
                    if (b != null && b.surum == Path.GetFileName(k)) Ekle(b);
                }
            }
            catch (Exception e) { Debug.LogWarning("kurulu surumler: " + e.Message); }
            Sirala();
        }

        void Ekle(Bilgi b) { liste.RemoveAll(x => x.no == b.no); liste.Add(b); }
        void Sirala() { liste.Sort((x, y) => y.no.CompareTo(x.no)); }

        IEnumerator Bak()
        {
            while (true)
            {
                if (isler != Is.Indiriyor && isler != Is.Kontrol && isler != Is.Kuruyor) yield return ListeCek();
                float t = 0f;
                while (t < 180f && sonBakis > 0f) { t += Time.unscaledDeltaTime; yield return null; }
            }
        }

        void OnApplicationFocus(bool f) { if (f && Time.realtimeSinceStartup - sonBakis > 45f) sonBakis = -1f; }

        IEnumerator ListeCek()
        {
            sonBakis = Time.realtimeSinceStartup;
            string u = kaynak != null ? kaynak + "/surumler.json" : Depo + "/releases/latest/download/surumler.json";
            using (UnityWebRequest r = UnityWebRequest.Get(u))
            {
                r.timeout = 20;
                yield return r.SendWebRequest();
                internet = r.result == UnityWebRequest.Result.Success;
                if (internet)
                {
                    int eskiYeni = liste.Count > 0 ? liste[0].no : 0;
                    int once = sec != null ? sec.no : 0;
                    bool yeniSecili = sec == null || sec.no == eskiYeni;
                    try
                    {
                        Liste l = JsonUtility.FromJson<Liste>(r.downloadHandler.text);
                        int gecersiz = 0;
                        if (l != null && l.surumler != null)
                            foreach (Imzali k in l.surumler) { Bilgi b = Imza.Ac(k); if (b != null) Ekle(b); else gecersiz++; }
                        if (gecersiz > 0) Debug.LogWarning("imzasi tutmayan surum: " + gecersiz);
                    }
                    catch (Exception e) { Debug.LogWarning("liste: " + e.Message); }
                    Sirala();
                    listeGeldi = true;
                    sec = yeniSecili ? liste.FirstOrDefault() : liste.Find(x => x.no == once) ?? liste.FirstOrDefault();
                    if (liste.Count > 0 && liste[0].no != eskiYeni) { hata = ""; otoDenendi = false; }
                }
                else Debug.LogWarning("liste alinamadi: " + r.error + " " + r.responseCode);
            }
            Yenile();
            // daha once kurmus oyuncuda yeni surum kendiliginden iner (ayardan kapatilabilir); ilk kurulum dugmeyle
            if (internet && Oto && !otoDenendi && isler == Is.Bos && liste.Count > 1 && !Kurulu(liste[0]) && liste.Any(Kurulu)) { otoDenendi = true; Sec(liste[0]); StartCoroutine(Indir(liste[0])); }
        }

        // ================================================================ indirme
        class Yazici : DownloadHandlerScript
        {
            readonly string yol; readonly UnityWebRequest rq; FileStream f;
            public long toplam; public string hata; public bool bastan;
            public Yazici(string y, UnityWebRequest r) : base(new byte[1 << 20]) { yol = y; rq = r; }
            protected override bool ReceiveData(byte[] d, int n)
            {
                if (d == null || n <= 0) return true;
                try
                {
                    if (f == null)
                    {
                        bool devam = rq.responseCode == 206;                      // sunucu kaldigi yerden vermediyse bastan yaz
                        if (rq.responseCode != 200 && !devam) return true;       // yonlendirme / hata sayfasi
                        f = new FileStream(yol, devam ? FileMode.Append : FileMode.Create, FileAccess.Write, FileShare.Read, 1 << 20);
                        toplam = f.Length;
                    }
                    f.Write(d, 0, n); toplam += n;
                    return true;
                }
                catch (Exception e) { hata = e.Message; return false; }
            }
            public void Kapat() { if (f != null) { f.Dispose(); f = null; } }
        }

        IEnumerator Indir(Bilgi b)
        {
            hata = ""; durdur = false; isler = Is.Indiriyor;
            string p = Parca(b), hedef = Klasor(b), gecici = hedef + ".tmp";
            string h = null;
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(p)); Directory.CreateDirectory(Path.GetDirectoryName(hedef));
                long bos = new DriveInfo(Path.GetPathRoot(Path.GetFullPath(p))).AvailableFreeSpace, gerek = b.boyut + b.acik + 200L * 1024 * 1024 - (File.Exists(p) ? new FileInfo(p).Length : 0);
                if (bos < gerek) h = "Diskte yer yok: " + Boy(gerek - bos) + " daha boşalt.";
            }
            catch (Exception e) { h = "Klasör açılamadı: " + e.Message; }
            if (h != null) { Bitti(h); yield break; }

            int deneme = 0;
            while (true)
            {
                long var = File.Exists(p) ? new FileInfo(p).Length : 0;
                if (var > b.boyut) { File.Delete(p); var = 0; }
                if (var < b.boyut)
                {
                    string u = kaynak != null ? kaynak + "/" + b.no + "/CeyoCity-PC.zip" : Depo + "/releases/download/build-" + b.no + "/CeyoCity-PC.zip";
                    using (UnityWebRequest r = new UnityWebRequest(u, "GET"))
                    {
                        Yazici y = new Yazici(p, r);
                        r.downloadHandler = y;
                        if (var > 0) r.SetRequestHeader("Range", "bytes=" + var + "-");
                        y.toplam = var;
                        UnityWebRequestAsyncOperation op = r.SendWebRequest();
                        float hizT = 0f, sessiz = 0f; long hizB = var, son = var; double hiz = 0;
                        while (!op.isDone)
                        {
                            if (durdur) r.Abort();
                            float dt = Time.unscaledDeltaTime;
                            hizT += dt;
                            if (y.toplam != son) { son = y.toplam; sessiz = 0f; } else { sessiz += dt; if (sessiz > 45f) r.Abort(); }
                            if (hizT >= 1f) { double an = (y.toplam - hizB) / hizT; hiz = hiz <= 0 ? an : hiz * 0.7 + an * 0.3; hizB = y.toplam; hizT = 0f; }
                            float o = Mathf.Clamp01(y.toplam / (float)b.boyut);
                            Cubuk(o);
                            durumYazi.text = b.surum + " indiriliyor  %" + Mathf.FloorToInt(o * 100f);
                            ayrintiYazi.text = Boy(y.toplam) + " / " + Boy(b.boyut) + (hiz > 1000 ? "   •   " + Boy((long)hiz) + "/sn   •   " + Sure((b.boyut - y.toplam) / hiz) : "");
                            yield return null;
                        }
                        y.Kapat();
                        long yeni = File.Exists(p) ? new FileInfo(p).Length : 0;
                        if (durdur) { Bitti(""); yield break; }
                        if (y.hata != null) { Bitti("Dosya yazılamadı: " + y.hata); yield break; }
                        if (yeni < b.boyut)
                        {
                            if (r.responseCode == 404) { Bitti("Bu sürümün dosyası bulunamadı."); yield break; }
                            if (r.responseCode == 416) { try { File.Delete(p); } catch { } }
                            if (yeni > var) deneme = 0;
                            if (++deneme > 5) { Bitti("İndirme yarım kaldı. İnternetini kontrol et, DEVAM ET ile kaldığı yerden sürer."); yield break; }
                            durumYazi.text = "Bağlantı koptu, tekrar deneniyor...";
                            yield return new WaitForSecondsRealtime(2f * deneme);
                            continue;
                        }
                    }
                }
                break;
            }

            // imzali listede yazan parmak iziyle karsilastir
            isler = Is.Kontrol; Yenile(); Say(0);
            Task<string> sha = Task.Run(() => Imza.Sha(p, Say));
            while (!sha.IsCompleted) { float o = Oku() / (float)b.boyut; Cubuk(o); durumYazi.text = "Dosya doğrulanıyor  %" + Mathf.FloorToInt(o * 100f); ayrintiYazi.text = "İmza kontrolü"; yield return null; }
            if (sha.IsFaulted || sha.Result != b.sha256)
            {
                Debug.LogWarning("sha tutmadi: " + (sha.IsFaulted ? sha.Exception.Message : sha.Result));
                try { File.Delete(p); } catch { }
                Bitti("Dosya bozuk ya da değiştirilmiş, kurulmadı. Tekrar indir."); yield break;
            }

            isler = Is.Kuruyor; Yenile(); Say(0);
            Task ac = Task.Run(() => Ac(p, gecici, hedef, b));
            while (!ac.IsCompleted) { float o = Mathf.Clamp01(Oku() / (float)Math.Max(1, b.acik)); Cubuk(o); durumYazi.text = "Kuruluyor  %" + Mathf.FloorToInt(o * 100f); ayrintiYazi.text = "Birazdan hazır"; yield return null; }
            if (ac.IsFaulted)
            {
                Debug.LogWarning("kurulum: " + ac.Exception);
                Bitti("Kurulamadı: " + ac.Exception.GetBaseException().Message); yield break;
            }
            try { File.Delete(p); } catch { }
            Bitti("");
        }

        void Say(long n) { System.Threading.Interlocked.Exchange(ref ilerleme, n); }
        long Oku() { return System.Threading.Interlocked.Read(ref ilerleme); }

        void Ac(string zip, string gecici, string hedef, Bilgi b)
        {
            if (Directory.Exists(gecici)) Directory.Delete(gecici, true);
            Directory.CreateDirectory(gecici);
            string kok = Path.GetFullPath(gecici).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
            byte[] buf = new byte[1 << 20];
            long t = 0;
            using (ZipArchive z = ZipFile.OpenRead(zip))
                foreach (ZipArchiveEntry e in z.Entries)
                {
                    string y = Path.GetFullPath(Path.Combine(kok, e.FullName));
                    if (!y.StartsWith(kok, StringComparison.Ordinal)) throw new IOException("ZIP içinde geçersiz yol");
                    if (e.FullName.EndsWith("/")) { Directory.CreateDirectory(y); continue; }
                    Directory.CreateDirectory(Path.GetDirectoryName(y));
                    using (Stream s = e.Open())
                    using (FileStream f = new FileStream(y, FileMode.Create, FileAccess.Write, FileShare.None, 1 << 20))
                    {
                        int n;
                        while ((n = s.Read(buf, 0, buf.Length)) > 0) { f.Write(buf, 0, n); t += n; Say(t); }
                    }
                }
            if (!File.Exists(Path.Combine(gecici, "CeyoCity.exe"))) throw new IOException("oyun dosyası eksik");
            File.WriteAllText(Path.Combine(gecici, "bilgi.json"), JsonUtility.ToJson(b.kaynak));
            if (Directory.Exists(hedef)) Directory.Delete(hedef, true);
            Directory.Move(gecici, hedef);
        }

        void Bitti(string h) { hata = h; isler = Is.Bos; Yenile(); }

        // ================================================================ oyun
        void Oyna(Bilgi b)
        {
            hata = Kayit.Hazirla(EnYeni(b) ? Kayit.Guncel : b.surum) ?? "";
            if (hata != "") { Yenile(); return; }
            try
            {
                string kendi = Process.GetCurrentProcess().MainModule.FileName;
                oyun = Process.Start(new ProcessStartInfo(Exe(b), "-launcher \"" + kendi + "\"") { UseShellExecute = false, WorkingDirectory = Klasor(b) });
                oyunBasi = Time.realtimeSinceStartup;
                isler = Is.Oyunda;
                StartCoroutine(OyunIzle());
            }
            catch (Exception e) { hata = "Oyun açılamadı: " + e.Message; }
            Yenile();
        }

        IEnumerator OyunIzle()
        {
            yield return new WaitForSecondsRealtime(4f);
            if (oyun != null && !oyun.HasExited) { Pencere.Kucult(); Application.targetFrameRate = 5; }
            while (oyun != null && !oyun.HasExited) yield return new WaitForSecondsRealtime(0.5f);
            Application.targetFrameRate = 60;
            int kod = 0;
            try { kod = oyun.ExitCode; } catch { }
            bool hemen = Time.realtimeSinceStartup - oyunBasi < 20f;
            oyun = null; isler = Is.Bos;
            hata = kod != 0 && hemen ? "Oyun açılır açılmaz kapandı. Ekran kartı sürücünü güncelleyip tekrar dene." : "";
            Pencere.Getir();
            Yenile();
            sonBakis = -1f;    // oyun kapaninca yeni surum var mi hemen bak
        }

        // ================================================================ arayuz
        void Kur()
        {
            Camera cam = new GameObject("Kamera").AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Ui.Gece; cam.cullingMask = 0;
            GameObject eg = new GameObject("Olaylar"); eg.AddComponent<EventSystem>(); eg.AddComponent<StandaloneInputModule>();
            Canvas c = new GameObject("Tuval").AddComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler cs = c.gameObject.AddComponent<CanvasScaler>();
            cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; cs.referenceResolution = new Vector2(W, H); cs.matchWidthOrHeight = 0.5f;
            c.gameObject.AddComponent<GraphicRaycaster>();
            Transform k = c.transform;

            fonlar = Resources.LoadAll<Texture2D>("Fon").OrderBy(x => x.name).ToArray();
            for (int i = 0; i < 2; i++)
            {
                fon[i] = Ui.Yeni<RawImage>(k, "fon" + i); Ui.Doldur(fon[i]); fon[i].raycastTarget = false;
                fon[i].texture = fonlar.Length > 0 ? fonlar[Mathf.Min(i, fonlar.Length - 1)] : null;
                fon[i].color = new Color(1, 1, 1, i == 0 && fonlar.Length > 0 ? 1f : 0f);
            }
            RawImage sol = Ui.Yeni<RawImage>(k, "sol"); Ui.Yer(sol, 0, 0, 820, H); sol.raycastTarget = false;
            Color g0 = Ui.Gece; g0.a = 0.97f; Color g1 = Ui.Gece; g1.a = 0f;
            sol.texture = Ui.Gecis(false, g0, g1, 1.7f);
            RawImage al = Ui.Yeni<RawImage>(k, "alt"); Ui.Yer(al, 0, 390, W, 175); al.raycastTarget = false;
            al.texture = Ui.Gecis(true, new Color(g0.r, g0.g, g0.b, 0.85f), g1, 0.8f);

            Image logo = Ui.Yeni<Image>(k, "logo"); logo.raycastTarget = false; logo.preserveAspect = true;
            Texture2D lt = Resources.Load<Texture2D>("logo");
            if (lt != null) logo.sprite = Sprite.Create(lt, new Rect(0, 0, lt.width, lt.height), new Vector2(0.5f, 0.5f));
            Ui.Yer(logo, 44, 58, 400, 111);

            notBaslik = Ui.Metin(k, "", Ui.Kalin, 22, Ui.Yazi, 50, 216, 460, 30);
            notYazi = Ui.Metin(k, "", Ui.Orta, 18, Ui.Hex(0xDDD3EA), 50, 254, 460, 260);
            notYazi.lineSpacing = 1.12f;

            // sag ust
            Ufak(k, "Klasörü aç", 878, 26, 130, () => { try { Directory.CreateDirectory(Path.Combine(Kok, "surumler")); } catch { } Application.OpenURL("file:///" + Path.Combine(Kok, "surumler").Replace('\\', '/')); });
            Ufak(k, "Discord", 1020, 26, 130, () => Application.OpenURL(Discord));
            Button yl = Ui.Dugme(k, Ui.Dolgu, Color.white, 878, 76, 272, 40, () => Application.OpenURL(Depo + "/releases/latest"));
            Ui.Metin(yl.transform, "Launcher'ın yenisi çıktı, indir", Ui.Kalin, 17, Ui.Koyu, 0, 0, 272, 38, TextAnchor.MiddleCenter);
            yeniLauncher = yl.gameObject; yeniLauncher.SetActive(false);

            // alt serit
            Image alt = Ui.Kare(k, Ui.Panel, 0, 563, W, 112, false);
            Ui.Kare(alt.transform, Ui.Cizgi, 0, 0, W, 1, false).raycastTarget = false;
            surumDugme = Ui.Dugme(alt.transform, Ui.Kutu, Ui.Panel2, 44, 24, 262, 64, () => PerdeAc(true));
            surumYazi = Ui.Metin(surumDugme.transform, "", Ui.Kalin, 23, Ui.Yazi, 18, 7, 200, 28);
            surumAlt = Ui.Metin(surumDugme.transform, "", Ui.Orta, 16, Ui.Soluk, 18, 35, 210, 22);
            Image ok = Ui.Yeni<Image>(surumDugme.transform, "ok"); ok.sprite = Ui.Ok; ok.color = Ui.Soluk; ok.raycastTarget = false; Ui.Yer(ok, 222, 20, 24, 24);

            durumYazi = Ui.Metin(alt.transform, "", Ui.Kalin, 19, Ui.Yazi, 340, 22, 540, 26);
            ayrintiYazi = Ui.Metin(alt.transform, "", Ui.Orta, 16, Ui.Soluk, 340, 68, 540, 24);
            cubukArka = Ui.Kare(alt.transform, Ui.Panel2, 340, 54, 540, 8);
            cubuk = Ui.Kare(cubukArka.transform, Ui.Sari, 0, 0, 8, 8);

            ana = Ui.Dugme(alt.transform, Ui.Dolgu, Color.white, 916, 20, 240, 72, AnaBas);
            anaYazi = Ui.Metin(ana.transform, "", Ui.Baslik, 33, Ui.Koyu, 0, 0, 240, 70, TextAnchor.MiddleCenter);

            // surum listesi penceresi
            Image pr = Ui.Yeni<Image>(k, "perde"); Ui.Doldur(pr); pr.color = new Color(0, 0, 0, 0.35f);
            pr.gameObject.AddComponent<Button>().onClick.AddListener(() => PerdeAc(false));
            pr.GetComponent<Button>().transition = Selectable.Transition.None;
            perde = pr.gameObject;
            Image cr = Ui.Kare(pr.transform, Ui.Cizgi, 43, 145, 512, 430);
            Image kt = Ui.Kare(cr.transform, Ui.Panel, 1, 1, 510, 428);
            Ui.Metin(kt.transform, "Sürümler", Ui.Kalin, 22, Ui.Yazi, 22, 16, 300, 30);
            Image gor = Ui.Yeni<Image>(kt.transform, "gorunum"); Ui.Yer(gor, 12, 58, 486, 304); gor.color = new Color(0, 0, 0, 0.004f);
            gor.gameObject.AddComponent<RectMask2D>();
            GameObject ic = new GameObject("satirlar", typeof(RectTransform)); ic.transform.SetParent(gor.transform, false);
            satirlar = (RectTransform)ic.transform; satirlar.anchorMin = new Vector2(0, 1); satirlar.anchorMax = Vector2.one; satirlar.pivot = new Vector2(0.5f, 1); satirlar.anchoredPosition = Vector2.zero; satirlar.sizeDelta = Vector2.zero;
            ScrollRect sr = gor.gameObject.AddComponent<ScrollRect>();
            sr.content = satirlar; sr.viewport = (RectTransform)gor.transform; sr.horizontal = false; sr.scrollSensitivity = 28f; sr.movementType = ScrollRect.MovementType.Clamped;
            Ui.Kare(kt.transform, Ui.Cizgi, 0, 372, 510, 1, false);
            Button ot = Ui.Dugme(kt.transform, Ui.Kutu, new Color(1, 1, 1, 0.001f), 12, 380, 486, 40, () => { Oto = !Oto; OtoYaz(); });
            otoIsaret = Ui.Kare(ot.transform, Ui.Sari, 10, 10, 20, 20); otoIsaret.raycastTarget = false;
            otoYazi = Ui.Metin(ot.transform, "Yeni sürüm çıkınca kendiliğinden indir", Ui.Orta, 17, Ui.Yazi, 42, 0, 420, 38, TextAnchor.MiddleLeft);
            OtoYaz();
            perde.SetActive(false);
        }

        void Ufak(Transform k, string s, float x, float y, float w, Action a)
        {
            Button b = Ui.Dugme(k, Ui.Kutu, new Color(Ui.Panel.r, Ui.Panel.g, Ui.Panel.b, 0.86f), x, y, w, 38, a);
            Ui.Metin(b.transform, s, Ui.Kalin, 17, Ui.Yazi, 0, 0, w, 36, TextAnchor.MiddleCenter);
        }

        void OtoYaz() { otoIsaret.color = Oto ? Ui.Sari : Ui.Panel2; otoYazi.color = Oto ? Ui.Yazi : Ui.Soluk; }

        void PerdeAc(bool a)
        {
            silinecek = "";
            perde.SetActive(a);
            if (a) { satirlar.anchoredPosition = Vector2.zero; Satirlar(); }
        }

        void Satirlar()
        {
            foreach (Transform t in satirlar) Destroy(t.gameObject);
            float y = 0f;
            foreach (Bilgi b in liste)
            {
                Bilgi s = b;
                bool kur = Kurulu(b);
                Button r = Ui.Dugme(satirlar, Ui.Kutu, b == sec ? Ui.Panel2 : new Color(1, 1, 1, 0.012f), 0, y, 486, 62, () => { Sec(s); PerdeAc(false); });
                Ui.Metin(r.transform, "Sürüm " + b.surum, Ui.Kalin, 20, Ui.Yazi, 14, 8, 250, 26);
                Ui.Metin(r.transform, (EnYeni(b) ? "En yeni  •  " : "") + b.tarih + "  •  " + Boy(kur ? b.acik : b.boyut), Ui.Orta, 16, Ui.Soluk, 14, 34, 300, 22);
                if (kur)
                {
                    bool emin = silinecek == b.surum;
                    if (!emin) Ui.Metin(r.transform, "Yüklü", Ui.Kalin, 16, Ui.Yesil, 290, 0, 80, 62, TextAnchor.MiddleRight);
                    if (isler == Is.Bos)
                    {
                        Button x = Ui.Dugme(r.transform, Ui.Kutu, emin ? Ui.Kirmizi : Ui.Cizgi, emin ? 344 : 390, 14, emin ? 130 : 84, 34, () =>
                        {
                            if (silinecek != s.surum) { silinecek = s.surum; Satirlar(); return; }
                            silinecek = "";
                            try { Directory.Delete(Klasor(s), true); } catch (Exception e) { hata = "Silinemedi: " + e.Message; }
                            Yenile(); Satirlar();
                        });
                        Ui.Metin(x.transform, emin ? "Sil, eminim" : "Sil", Ui.Kalin, 16, emin ? Ui.Koyu : Ui.Yazi, 0, 0, emin ? 130 : 84, 32, TextAnchor.MiddleCenter);
                    }
                }
                y += 66f;
            }
            satirlar.sizeDelta = new Vector2(0, y);
        }

        void Sec(Bilgi b) { sec = b ?? liste.FirstOrDefault(); if (isler == Is.Bos) hata = ""; Yenile(); }

        void AnaBas()
        {
            if (isler == Is.Indiriyor) { durdur = true; return; }
            if (isler != Is.Bos) return;
            if (sec == null) { sonBakis = -1f; durumYazi.text = "Sürümler alınıyor..."; ayrintiYazi.text = ""; return; }
            if (Kurulu(sec)) Oyna(sec); else StartCoroutine(Indir(sec));
            Yenile();
        }

        void Cubuk(float o) { ((RectTransform)cubuk.transform).sizeDelta = new Vector2(Mathf.Max(8f, 540f * Mathf.Clamp01(o)), 8f); }

        void Yenile()
        {
            Bilgi b = sec;
            bool kur = Kurulu(b), mesgul = isler == Is.Indiriyor || isler == Is.Kontrol || isler == Is.Kuruyor;
            bool eski = b != null && !EnYeni(b);
            surumYazi.text = b != null ? "Sürüm " + b.surum : "Sürüm yok";
            surumAlt.text = b == null ? "" : (EnYeni(b) ? "En yeni sürüm" : "Eski sürüm");
            surumDugme.interactable = liste.Count > 0 && !mesgul && isler != Is.Oyunda;
            notBaslik.text = b != null ? (EnYeni(b) ? "Bu sürümde yeni" : b.surum + " sürümünde gelenler") : "";
            notYazi.text = b != null && b.notlar != null ? string.Join("\n", b.notlar.Take(7).Select(x => "•  " + x)) : "";
            cubukArka.gameObject.SetActive(mesgul);
            if (mesgul) Cubuk(0f);
            ana.interactable = isler == Is.Bos || isler == Is.Indiriyor;
            Text dy = durumYazi, ay = ayrintiYazi;
            Ui.Yer(dy, 340, mesgul ? 22 : 30, 540, 26); Ui.Yer(ay, 340, mesgul ? 68 : 57, 540, 24);
            ay.color = Ui.Soluk;
            if (isler == Is.Indiriyor) { anaYazi.text = "DURDUR"; return; }
            if (mesgul) { anaYazi.text = "BEKLE"; return; }
            if (isler == Is.Oyunda) { anaYazi.text = "OYUN AÇIK"; dy.text = "İyi oyunlar!"; ay.text = "Oyun kapanınca burası geri gelir."; return; }
            bool yarim = b != null && !kur && File.Exists(Parca(b));
            anaYazi.text = b == null ? "TEKRAR DENE" : kur ? "OYNA" : yarim ? "DEVAM ET" : EnYeni(b) && liste.Any(Kurulu) ? "GÜNCELLE" : "İNDİR";
            if (b == null) { dy.text = listeGeldi ? "Henüz sürüm yayınlanmamış." : internet ? "Sürümler alınıyor..." : "İnternete bağlanılamadı."; ay.text = listeGeldi || internet ? "" : "Bağlantını kontrol edip tekrar dene."; }
            else if (hata != "") { dy.text = "Olmadı"; ay.text = hata; ay.color = Ui.Kirmizi; }
            else
            {
                dy.text = kur ? "Oynamaya hazır" : yarim ? "İndirme yarım kaldı" : EnYeni(b) && liste.Any(Kurulu) ? "Yeni sürüm çıktı" : "İndirilmeye hazır";
                ay.text = eski ? "Eski sürüm çevrimdışı oynanır, kaydı güncel oyundan ayrıdır." : !internet ? "İnternet yok, yüklü sürümü oynayabilirsin." : kur ? "Son sürüm yüklü." : Boy(b.boyut) + " inecek, " + Boy(b.acik) + " yer kaplar.";
            }
            string ls = liste.Count > 0 ? liste[0].launcher : null;
            Version v1, v2;
            yeniLauncher.SetActive(Version.TryParse(ls ?? "", out v1) && Version.TryParse(Application.version, out v2) && v1 > v2);
        }

        static string Boy(long b) { return b >= 1024L * 1024 * 1000 ? (b / 1073741824.0).ToString("0.0").Replace('.', ',') + " GB" : b >= 10485760 ? (b / 1048576.0).ToString("0") + " MB" : (b / 1048576.0).ToString("0.0").Replace('.', ',') + " MB"; }
        static string Sure(double sn) { if (sn < 60) return Math.Max(1, (int)sn) + " sn kaldı"; if (sn < 3600) return (int)Math.Ceiling(sn / 60) + " dk kaldı"; return "1 saatten uzun"; }

        void Update()
        {
            // arka plan: yavas yaklasma ve 9 sn'de bir yumusak gecis
            if (fonlar.Length == 0) return;
            fonT += Time.unscaledDeltaTime;
            if (fonT > 9f && fonlar.Length > 1) { fonT = 0f; fonNo++; fon[fonNo % 2].texture = fonlar[fonNo % fonlar.Length]; fon[fonNo % 2].transform.SetSiblingIndex(1); fon[(fonNo + 1) % 2].transform.SetSiblingIndex(0); }
            RawImage ust = fon[fonNo % 2], dip = fon[(fonNo + 1) % 2];
            ust.color = new Color(1, 1, 1, fonNo == 0 ? 1f : Mathf.SmoothStep(0f, 1f, fonT / 1.6f));
            if (fonNo > 0) dip.color = Color.white;
            float z = 0.965f - 0.03f * Mathf.Clamp01(fonT / 11f);
            ust.uvRect = new Rect((1f - z) * 0.5f, (1f - z) * 0.5f, z, z);
        }

        void OnApplicationQuit() { durdur = true; }

        // ================================================================ otomatik deneme (sanal Windows makinesi)
        IEnumerator Cek(string d, string ad)
        {
            yield return new WaitForEndOfFrame();
            Texture2D t = ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Path.Combine(d, ad + ".png"), t.EncodeToPNG());
            Destroy(t);
            Debug.Log("[TEST] " + ad + " durum=" + durumYazi.text + " | " + ayrintiYazi.text + " | dugme=" + anaYazi.text);
        }

        IEnumerator Test(string d)
        {
            Directory.CreateDirectory(d);
            float t = 0f;
            while (!listeGeldi && t < 30f) { t += Time.unscaledDeltaTime; yield return null; }
            yield return new WaitForSecondsRealtime(1.5f);
            Debug.Log("[TEST] surum sayisi=" + liste.Count + " internet=" + internet);
            bool eskiT = Array.IndexOf(Environment.GetCommandLineArgs(), "-eski") >= 0;
            if (eskiT) Sec(liste[liste.Count - 1]);
            yield return Cek(d, eskiT ? "e1_eski" : "l1_ilk");
            if (sec == null) { Application.Quit(); yield break; }
            if (eskiT || Kurulu(sec))
            {
                if (!Kurulu(sec)) AnaBas();
                t = 0f; while (isler != Is.Bos && t < 900f) { t += Time.unscaledDeltaTime; yield return null; }
                PerdeAc(true); yield return null; yield return Cek(d, eskiT ? "e2_liste" : "y1_liste"); PerdeAc(false);
                AnaBas(); Debug.Log("[TEST] acilan=" + sec.surum + " " + durumYazi.text + " " + ayrintiYazi.text); yield break;
            }
            if (!Kurulu(sec) && isler == Is.Bos) AnaBas();
            t = 0f; while (ilerleme == 0 && !(isler == Is.Indiriyor && ((RectTransform)cubuk.transform).sizeDelta.x > 60f) && isler != Is.Bos && t < 60f) { t += Time.unscaledDeltaTime; yield return null; }
            yield return Cek(d, "l2_iniyor");
            t = 0f; while (isler != Is.Bos && t < 900f) { t += Time.unscaledDeltaTime; yield return null; }
            yield return Cek(d, "l3_kuruldu");
            PerdeAc(true); yield return null; yield return Cek(d, "l4_liste"); PerdeAc(false);
            if (liste.Count > 1) { Sec(liste[liste.Count - 1]); yield return Cek(d, "l5_eski"); Sec(liste[0]); }
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-oyna") >= 0 && Kurulu(sec)) { AnaBas(); yield return Cek(d, "l6_oyunda"); yield break; }
            Application.Quit();
        }
    }

    /// <summary>Windows penceresi: oyun acikken kucult, kapaninca geri getir.</summary>
    public static class Pencere
    {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("user32.dll")] static extern IntPtr GetActiveWindow();
        [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool ShowWindow(IntPtr h, int n);
        [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr h);
        static IntPtr pen;
        public static void Bul() { pen = GetActiveWindow(); }
        public static void Kucult() { if (pen == IntPtr.Zero) Bul(); if (pen != IntPtr.Zero) ShowWindow(pen, 6); }
        public static void Getir() { if (pen != IntPtr.Zero) { ShowWindow(pen, 9); SetForegroundWindow(pen); } }
#else
        public static void Bul() { }
        public static void Kucult() { }
        public static void Getir() { }
#endif
    }
}
