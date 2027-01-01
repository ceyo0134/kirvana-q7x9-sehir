using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using Unity.Services.Core;
using Unity.Services.Authentication;
using Unity.Services.CloudSave;

namespace Kirvana
{
    /// <summary>Bulutta saklanan oyun kaydi (tek anahtar: daha az yazma islemi).</summary>
    [Serializable]
    public class CloudSaveData
    {
        public int ver = 1;
        public long ts;                // son degisiklik (yerel saat, saniye)
        public int money, ammo, story, missions;
        public bool gun;
        public float armor;
        public List<string> owned = new List<string>();
        public List<string> modKeys = new List<string>();
        public List<string> modVals = new List<string>();
        public List<int> garajAl = new List<int>();          // satin alinan garajlar
        public List<string> garajIc = new List<string>();    // her garajdaki arabalar ("model,model")
        public float pistRekor;
        public string kod = "";        // kaydin geldigi telefonun 8 haneli kodu
        public string anaAraba = "";   // en son binilen kendi araba (oyun acilinca o gelir)
        public int banka, gunlukSon = -10, gunlukSeri, sigortaBitis, faizGun;
        public float zipSn; public int zipSms; public string zipSinirsiz = "0", uygulamalar = "";
        public string basarim = "", bolumler = "", avlar = "";
        public string karakter = "";     // karakter ozellestirmesi
    }

    /// <summary>
    /// Unity hesabi: kullanici adi + sifre ile kayit/giris, ilerlemenin buluta kaydi (Cloud Save).
    /// Internet yoksa oyun cevrimdisi devam eder. "ceyo0134" kurucu hesabidir (kurucu paneli).
    /// </summary>
    public class Account : MonoBehaviour
    {
        public static Account I;
        public const string FounderName = "ceyo0134";
        public bool ready, busy, signedIn;
        public string username = "", playerId = "", status = "";
        float checkT = 20f, saveCd;
        string lastJson = "";
        bool saving;
        string cloudLock;              // bulut kaydinin yazma kilidi: baska cihaz/eski kayit ustune yazamaz
        public bool synced;            // bu oturumda bulut kaydi okundu (pazar icin sart)

        public static bool SignedIn { get { return I != null && I.signedIn; } }
        /// <summary>Onemli degisiklikten sonra (para gonderme, paket alma) bulut kaydini kisa surede tetikler.</summary>
        public void MarkDirty() { checkT = Mathf.Min(checkT, 4f); }
        public static bool testFounder;   // sadece test turu (ekran goruntusu) icin
        public bool IsFounder { get { return testFounder || (signedIn && string.Equals(username, FounderName, StringComparison.OrdinalIgnoreCase)); } }

        void Awake() { I = this; }

        // ---------------------------------------------------------------- bulut bakimi (servis limiti / kesinti)
        // Unity servisleri (hesap, bulut kaydi) kota/limit/kesinti hatasi verirse oyun cevrimdisi oynanir; ilerleme
        // telefonda saklanir ve servisler acilinca hesaba yuklenir. Internet yoksa bu mod ACILMAZ (hile yolu olmasin).
        public bool cloudDown;
        float downRetryT;
        public const string DownText = "Bulut sistemlerimiz şu an bakımda. Yerel kayıtların (save) duruyor ama hesabına kaydolmuyor, lütfen oyunu silme! Sistemlerimiz açılınca kayıtların otomatik olarak hesabına kaydolacak.";
        public bool OfflineMode { get { return (cloudDown || outdated) && !Ready; } }

        // ---------------------------------------------------------------- canli surum kontrolu
        // Her yeni APK yayinlaninca derleme sistemi Unity'ye (Cloud Save oyun verisi "surum" / "en_dusuk") yeni surumu yazar.
        // Daha eski surumler online'a ve bulut kaydina giremez; cevrimdisi oynanir, guncelleyince ilerleme hesaba gecer.
        public bool outdated;
        public string latestVersion = "";
        public const string OutdatedText = "Yeni sürüm çıktı! Online ve bulut kaydı için oyunu güncelle. Şimdilik çevrimdışı oynayabilirsin; güncelleyince ilerlemen otomatik olarak hesabına geçecek.";

        public static int CompareVersion(string a, string b)
        {
            string[] x = (a ?? "0").Split('.'), y = (b ?? "0").Split('.');
            for (int i = 0; i < Mathf.Max(x.Length, y.Length); i++)
            {
                int xi = 0, yi = 0;
                if (i < x.Length) int.TryParse(x[i], out xi);
                if (i < y.Length) int.TryParse(y[i], out yi);
                if (xi != yi) return xi.CompareTo(yi);
            }
            return 0;
        }

        // Kurucunun (ceyo0134) oyuncu kimligi: kurucu yeni surumle her girdiginde surumu kendi herkese acik verisine yazar,
        // diger oyuncular oradan okur (Unity paneli gerekmez). Kurucu panelinde gorunur; bos ise sadece panel yolu calisir.
        public const string FounderPlayerId = "";

        async Task CheckVersion()
        {
            string v = "";
            try
            {
                Dictionary<string, Unity.Services.CloudSave.Models.Item> r = await CloudSaveService.Instance.Data.Custom.LoadAsync("surum", new HashSet<string> { "en_dusuk" });
                Unity.Services.CloudSave.Models.Item it;
                if (r != null && r.TryGetValue("en_dusuk", out it) && it != null) v = (it.Value.GetAs<string>() ?? "").Trim();
            }
            catch (Exception e) { Debug.LogWarning("surum kontrolu (panel): " + e.Message); }
            if (!string.IsNullOrEmpty(FounderPlayerId))
            {
                try
                {
                    Dictionary<string, Unity.Services.CloudSave.Models.Item> r2 = await CloudSaveService.Instance.Data.Player.LoadAsync(new HashSet<string> { "surum" },
                        new Unity.Services.CloudSave.Models.Data.Player.LoadOptions(new Unity.Services.CloudSave.Models.Data.Player.PublicReadAccessClassOptions(FounderPlayerId)));
                    Unity.Services.CloudSave.Models.Item it2;
                    if (r2 != null && r2.TryGetValue("surum", out it2) && it2 != null)
                    {
                        string fv = (it2.Value.GetAs<string>() ?? "").Trim();
                        if (CompareVersion(fv, v) > 0) v = fv;
                    }
                }
                catch (Exception e) { Debug.LogWarning("surum kontrolu (kurucu): " + e.Message); }
            }
            latestVersion = v;
            outdated = !TourBot.Active && v.Length > 0 && CompareVersion(Application.version, v) < 0;
        }

        /// <summary>Kurucu yeni surumle girince surumu herkese acik veriye yazar: eski surumler kapanir.</summary>
        async Task PublishVersion()
        {
            if (!IsFounder || testFounder) return;
            try
            {
                string cur = "";
                Dictionary<string, Unity.Services.CloudSave.Models.Item> r = await CloudSaveService.Instance.Data.Player.LoadAsync(new HashSet<string> { "surum" },
                    new Unity.Services.CloudSave.Models.Data.Player.LoadOptions(new Unity.Services.CloudSave.Models.Data.Player.PublicReadAccessClassOptions()));
                Unity.Services.CloudSave.Models.Item it;
                if (r != null && r.TryGetValue("surum", out it) && it != null) cur = (it.Value.GetAs<string>() ?? "").Trim();
                if (CompareVersion(Application.version, cur) <= 0) return;
                await CloudSaveService.Instance.Data.Player.SaveAsync(new Dictionary<string, object> { { "surum", Application.version } },
                    new Unity.Services.CloudSave.Models.Data.Player.SaveOptions(new Unity.Services.CloudSave.Models.Data.Player.PublicWriteAccessClassOptions()));
                if (Game.I != null) Game.I.Message("Yeni sürüm (" + Application.version + ") yayınlandı: eski sürümler artık online'a giremez.", 4f);
            }
            catch (Exception e) { Debug.LogWarning("surum yayinlama: " + e.Message); }
        }

        static bool IsDownError(Exception e)
        {
            if (e == null || Application.internetReachability == NetworkReachability.NotReachable) return false;
            RequestFailedException rf = e as RequestFailedException;
            if (rf != null && rf.ErrorCode == CommonErrorCodes.TooManyRequests) return true;
            string m = e.ToString().ToLowerInvariant();
            if (m.Contains("password") || m.Contains("username")) return false;
            return m.Contains("429") || m.Contains("too many") || m.Contains("quota") || m.Contains("limit exceeded") || m.Contains("rate limit") || m.Contains("exceed")
                || m.Contains("billing") || m.Contains("payment") || m.Contains("suspend") || m.Contains("503") || m.Contains("502") || m.Contains("500 ")
                || m.Contains("service unavailable") || m.Contains("internal server error") || m.Contains("bad gateway");
        }

        void MarkDown(Exception e)
        {
            if (!IsDownError(e)) return;
            cloudDown = true;
            downRetryT = 120f;
            status = DownText;
        }

        async void AutoSignIn()
        {
            if (busy) return;
            busy = true;
            try
            {
                if (!ready) { await UnityServices.InitializeAsync(Sesli.Ayar()); ready = true; }
                if (AuthenticationService.Instance.SessionTokenExists)
                {
                    if (!AuthenticationService.Instance.IsSignedIn) await AuthenticationService.Instance.SignInAnonymouslyAsync();
                    await AfterSignIn();
                    if (synced) { cloudDown = false; status = "Bulut sistemleri açıldı, kaydın hesabına yüklendi."; if (Game.I != null) Game.I.Message(status, 4f); }
                }
            }
            catch (Exception e) { MarkDown(e); Debug.LogWarning("bulut tekrar: " + e.Message); }
            finally { busy = false; }
        }

        async void Start()
        {
            try
            {
                if (UnityServices.State == ServicesInitializationState.Uninitialized)
                {
                    // ayni cihazda ikinci kopya (test): ayri profil = ayri oturum
                    string prof = null;
                    string[] a = Environment.GetCommandLineArgs();
                    for (int i = 0; i + 1 < a.Length; i++) if (a[i] == "-profil") prof = a[i + 1];
                    InitializationOptions o = new InitializationOptions();
                    if (!string.IsNullOrEmpty(prof)) o.SetProfile(prof);
                    await UnityServices.InitializeAsync(Sesli.Ayar(o));
                }
                ready = true;
                if (AuthenticationService.Instance.SessionTokenExists)
                {
                    status = "Giriş yapılıyor...";
                    await AuthenticationService.Instance.SignInAnonymouslyAsync();
                    await AfterSignIn();
                }
                else status = "";
            }
            catch (Exception e)
            {
                status = "Çevrimdışı: " + Short(e);
                Debug.LogWarning("hesap baslatilamadi: " + e);
                MarkDown(e);
            }
        }

        static string Short(Exception e)
        {
            string m = e.Message ?? "";
            int nl = m.IndexOf('\n');
            if (nl > 0) m = m.Substring(0, nl);
            return m.Length > 90 ? m.Substring(0, 90) : m;
        }

        // ---------------------------------------------------------------- kurallar
        public static string CheckUser(string u)
        {
            if (string.IsNullOrEmpty(u) || u.Length < 3 || u.Length > 20) return "Kullanıcı adı 3-20 karakter olmalı.";
            foreach (char c in u)
                if (!((c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || c == '.' || c == '-' || c == '@' || c == '_')) return "Kullanıcı adında sadece küçük harf, rakam ve . - @ _ olabilir.";
            return null;
        }

        public static string CheckPass(string p)
        {
            if (string.IsNullOrEmpty(p) || p.Length < 8 || p.Length > 30) return "Şifre 8-30 karakter olmalı.";
            bool up = false, lo = false, di = false, sy = false;
            foreach (char c in p)
            {
                if (char.IsUpper(c)) up = true;
                else if (char.IsLower(c)) lo = true;
                else if (char.IsDigit(c)) di = true;
                else sy = true;
            }
            if (!up || !lo || !di || !sy) return "Şifrede büyük harf, küçük harf, rakam ve sembol olmalı (ör: Araba.2027)";
            return null;
        }

        static string Err(Exception e)
        {
            string m = (e.Message ?? "").ToLowerInvariant();
            RequestFailedException rf = e as RequestFailedException;
            int code = rf != null ? rf.ErrorCode : -1;
            if (code == CommonErrorCodes.TransportError || m.Contains("network") || m.Contains("connect")) return "İnternet bağlantısı yok.";
            if (m.Contains("exist") || code == CommonErrorCodes.Conflict) return "Bu kullanıcı adı alınmış.";
            if (m.Contains("wrong") || m.Contains("invalid username or password") || m.Contains("username or password") || code == CommonErrorCodes.InvalidToken) return "Kullanıcı adı veya şifre yanlış.";
            if (code == AuthenticationErrorCodes.BannedUser) return "Bu hesap engellenmiş.";
            if (code == CommonErrorCodes.TooManyRequests) return "Çok fazla deneme, biraz bekle.";
            return "Hata: " + Short(e);
        }

        // ---------------------------------------------------------------- giris / kayit / cikis
        public async void SignUp(string user, string pass)
        {
            if (busy) return;
            user = (user ?? "").Trim().ToLowerInvariant();
            string bad = CheckUser(user) ?? CheckPass(pass);
            if (bad != null) { status = bad; return; }
            busy = true; status = "Kayıt olunuyor...";
            try
            {
                if (!ready) { await UnityServices.InitializeAsync(Sesli.Ayar()); ready = true; }
                if (AuthenticationService.Instance.IsSignedIn) AuthenticationService.Instance.SignOut(true);
                await AuthenticationService.Instance.SignUpWithUsernamePasswordAsync(user, pass);
                username = user;
                await AfterSignIn();
                status = "Hesap açıldı! Hoş geldin " + username;
            }
            catch (Exception e) { status = Err(e); Debug.LogWarning("kayit: " + e); MarkDown(e); }
            finally { busy = false; }
        }

        public async void SignIn(string user, string pass)
        {
            if (busy) return;
            user = (user ?? "").Trim().ToLowerInvariant();
            if (string.IsNullOrEmpty(user) || string.IsNullOrEmpty(pass)) { status = "Kullanıcı adı ve şifre yaz."; return; }
            busy = true; status = "Giriş yapılıyor...";
            try
            {
                if (!ready) { await UnityServices.InitializeAsync(Sesli.Ayar()); ready = true; }
                if (AuthenticationService.Instance.IsSignedIn) AuthenticationService.Instance.SignOut(true);
                await AuthenticationService.Instance.SignInWithUsernamePasswordAsync(user, pass);
                username = user;
                await AfterSignIn();
                status = "Giriş yapıldı: " + username;
            }
            catch (Exception e) { status = Err(e); Debug.LogWarning("giris: " + e); MarkDown(e); }
            finally { busy = false; }
        }

        // ---------------------------------------------------------------- e-posta (Unity Player Accounts)
        public bool emailLinked, needName;
        bool paHooked, paLink;

        /// <summary>E-postayla gir (link=false) ya da girili hesaba e-posta bagla (link=true). Unity'nin giris sayfasi acilir.</summary>
        public async void EmailStart(bool link)
        {
            if (busy) return;
            if (link && !signedIn) { status = "Önce hesabına gir."; return; }
            busy = true; paLink = link;
            status = "E-posta giriş sayfası açılıyor...";
            try
            {
                if (!ready) { await UnityServices.InitializeAsync(Sesli.Ayar()); ready = true; }
                if (!paHooked)
                {
                    paHooked = true;
                    Unity.Services.Authentication.PlayerAccounts.PlayerAccountService.Instance.SignedIn += OnEmailSignedIn;
                    Unity.Services.Authentication.PlayerAccounts.PlayerAccountService.Instance.SignInFailed += e => { busy = false; status = "E-posta girişi olmadı: " + Short(e); };
                }
                if (Unity.Services.Authentication.PlayerAccounts.PlayerAccountService.Instance.IsSignedIn) { busy = false; OnEmailSignedIn(); return; }
                await Unity.Services.Authentication.PlayerAccounts.PlayerAccountService.Instance.StartSignInAsync();
                status = "Tarayıcıda e-postanla gir, sonra oyuna dön.";
            }
            catch (Exception e) { busy = false; status = "E-posta girişi açılamadı: " + Short(e); Debug.LogWarning("e-posta: " + e); }
        }

        async void OnEmailSignedIn()
        {
            string tok = Unity.Services.Authentication.PlayerAccounts.PlayerAccountService.Instance.AccessToken;
            busy = true;
            try
            {
                if (paLink && signedIn && AuthenticationService.Instance.IsSignedIn)
                {
                    await AuthenticationService.Instance.LinkWithUnityAsync(tok);
                    emailLinked = true;
                    status = "E-posta hesabına bağlandı! Artık e-postanla da girebilirsin.";
                }
                else
                {
                    status = "E-postayla giriliyor...";
                    if (AuthenticationService.Instance.IsSignedIn) AuthenticationService.Instance.SignOut(true);
                    username = "";
                    await AuthenticationService.Instance.SignInWithUnityAsync(tok);
                    await AfterSignIn();
                    if (!needName) status = "Giriş yapıldı: " + username;
                }
            }
            catch (AuthenticationException e) when (e.ErrorCode == AuthenticationErrorCodes.AccountAlreadyLinked)
            {
                status = "Bu e-posta başka bir hesaba bağlı. O hesaba e-postayla girebilirsin.";
            }
            catch (Exception e) { status = Err(e); Debug.LogWarning("e-posta giris: " + e); MarkDown(e); }
            finally { busy = false; try { Unity.Services.Authentication.PlayerAccounts.PlayerAccountService.Instance.SignOut(); } catch { } }
        }

        /// <summary>E-postayla yeni acilan hesap: oyunda gorunecek kullanici adi + sifre (sonra onlarla da girilir).</summary>
        public async void ChooseName(string user, string pass)
        {
            if (busy || !needName) return;
            user = (user ?? "").Trim().ToLowerInvariant();
            string bad = CheckUser(user) ?? CheckPass(pass);
            if (bad != null) { status = bad; return; }
            busy = true; status = "Kullanıcı adı kaydediliyor...";
            try
            {
                await AuthenticationService.Instance.AddUsernamePasswordAsync(user, pass);
                username = user; needName = false;
                await AfterSignIn();
                status = "Hesap açıldı! Hoş geldin " + username;
            }
            catch (Exception e) { status = Err(e); Debug.LogWarning("isim: " + e); }
            finally { busy = false; }
        }

        public async void SignOut()
        {
            if (busy) return;
            busy = true;
            try { if (Ready) await CloudSave(false); }   // son dakika ilerlemesi kaybolmasin
            finally { busy = false; }
            try { if (ready && AuthenticationService.Instance.IsSignedIn) AuthenticationService.Instance.SignOut(true); } catch { }
            signedIn = false; synced = false; cloudLock = null; username = ""; playerId = ""; needName = false; emailLinked = false;
            status = "Çıkış yapıldı. İlerlemen bu telefonda duruyor.";
        }

        /// <summary>Hesabi kalici siler: bulut kaydi + Unity hesabi + telefondaki ilerleme (Play Store sarti).</summary>
        public async void DeleteAccount()
        {
            if (busy || !signedIn) return;
            if (IsFounder) { status = "Kurucu hesabı oyundan silinemez."; return; }
            busy = true; status = "Hesap siliniyor...";
            for (int i = 0; i < 50 && saving; i++) await Task.Delay(100);
            saving = true;   // silerken arka plandaki kayit veriyi geri yazmasin
            try
            {
                await CloudSaveService.Instance.Data.Player.DeleteAllAsync(new Unity.Services.CloudSave.Models.Data.Player.DeleteAllOptions());
                await AuthenticationService.Instance.DeleteAccountAsync();
                try { AuthenticationService.Instance.ClearSessionToken(); } catch { }
                signedIn = false; synced = false; cloudLock = null; username = ""; playerId = ""; needName = false; emailLinked = false; lastJson = "";
                PlayerPrefs.DeleteKey("hesap_adi");
                YeniKayit();
                if (Online.InRoom) Online.I.Leave();
                if (Game.I != null && Game.I.state != GameState.Title) Game.I.ToTitle();
                status = "Hesabın ve tüm kayıtların silindi.";
            }
            catch (Exception e) { status = "Hesap silinemedi: " + Short(e); Debug.LogWarning("hesap silme: " + e); }
            finally { saving = false; busy = false; }
        }

        /// <summary>Telefondaki ilerlemeyi sifirlar (ayarlar kalir).</summary>
        static void YeniKayit()
        {
            SaveGuard.Wipe();
            Game g = Game.I;
            if (g != null) { g.money = 500; g.hasGun = false; g.ammo = 0; g.armor = 0f; g.missionsDone = 0; }
            if (Story.I != null) Story.I.progress = 0;
        }

        async Task AfterSignIn()
        {
            signedIn = true;
            playerId = AuthenticationService.Instance.PlayerId;
            bool infoOk = false;
            try
            {
                PlayerInfo info = await AuthenticationService.Instance.GetPlayerInfoAsync();
                if (info != null)
                {
                    infoOk = true;
                    if (!string.IsNullOrEmpty(info.Username)) username = info.Username;
                    emailLinked = false;
                    if (info.Identities != null) foreach (Identity idn in info.Identities) if (idn != null && idn.TypeId == "unity") emailLinked = true;
                }
            }
            catch (Exception e) { Debug.LogWarning("oyuncu bilgisi: " + e.Message); }
            if (infoOk && string.IsNullOrEmpty(username))
            {
                // e-postayla yeni acilmis hesap: once kullanici adi secilmeli (bulut kaydi o zaman acilir)
                needName = true; synced = false;
                status = "E-postanla hesap açıldı. Oyunda görünecek kullanıcı adını ve şifreni seç.";
                return;
            }
            needName = false;
            if (string.IsNullOrEmpty(username)) username = PlayerPrefs.GetString("hesap_adi", "");
            PlayerPrefs.SetString("hesap_adi", username);
            PlayerPrefs.Save();
            await CheckVersion();
            if (outdated) { synced = false; status = OutdatedText; PlayerPrefs.SetInt("cevrimdisi", 1); return; }   // eski surum: bulut yok
            await CloudLoad();
            await PublishVersion();
        }

        // ---------------------------------------------------------------- bulut kaydi
        static long Now() { return DateTimeOffset.UtcNow.ToUnixTimeSeconds(); }

        CloudSaveData Export()
        {
            Game g = Game.I;
            CloudSaveData d = new CloudSaveData();
            d.ts = PlayerPrefs.GetInt("kayit_ts", 0);
            d.money = g != null ? g.money : PlayerPrefs.GetInt("para2", 500);
            d.gun = g != null ? g.hasGun : PlayerPrefs.GetInt("silah", 0) == 1;
            d.ammo = g != null ? g.ammo : PlayerPrefs.GetInt("mermi", 0);
            d.armor = g != null ? g.armor : PlayerPrefs.GetFloat("zirh", 0f);
            d.story = Story.I != null ? Story.I.progress : PlayerPrefs.GetInt("hikaye", 0);
            d.missions = g != null ? g.missionsDone : 0;
            d.ver = 2;   // 2: galerideki tum arabalar kayitta (1'de yeni modeller yoktu)
            foreach (CarDef c in CarLib.ForSale()) Collect(d, c.model);
            for (int i = 0; i < Garages.Names.Length; i++)
            {
                d.garajAl.Add(PlayerPrefs.GetInt("garaj_al_" + i, 0));
                d.garajIc.Add(PlayerPrefs.GetString("garaj_" + i, ""));
            }
            d.pistRekor = PlayerPrefs.GetFloat("pist_rekor", 0f);
            d.kod = PlayerPrefs.GetString("save_kod", "");
            d.anaAraba = PlayerPrefs.GetString("ana_araba", "");
            d.banka = PlayerPrefs.GetInt("banka", 0);
            d.gunlukSon = PlayerPrefs.GetInt("gunluk_son", -10);
            d.gunlukSeri = PlayerPrefs.GetInt("gunluk_seri", 0);
            d.sigortaBitis = PlayerPrefs.GetInt("sigorta_bitis", 0);
            d.faizGun = PlayerPrefs.GetInt("banka_faiz_gun", 0);
            d.zipSn = PlayerPrefs.GetFloat("zip_sn", 0f);
            d.zipSms = PlayerPrefs.GetInt("zip_sms", 0);
            d.zipSinirsiz = PlayerPrefs.GetString("zip_sinirsiz", "0");
            System.Text.StringBuilder ub = new System.Text.StringBuilder();
            foreach (ZipMarket.App ap in ZipMarket.Apps) { if (ZipMarket.Installed(ap.id)) ub.Append(ap.id).Append(','); if (PlayerPrefs.GetInt("app_" + ap.id + "_olu", 0) == 1) ub.Append('!').Append(ap.id).Append(','); }
            d.uygulamalar = ub.ToString();
            d.basarim = Basarim.Export();
            d.karakter = Karakter.Kod;
            System.Text.StringBuilder bb = new System.Text.StringBuilder();
            for (int c = 0; c < Bolumler.Cats.Length; c++) for (int l = 0; l < Bolumler.Counts[c]; l++) { int st = Bolumler.Stars(c, l); if (st > 0) bb.Append(c).Append('_').Append(l).Append('=').Append(st).Append(';'); }
            d.bolumler = bb.ToString();
            d.avlar = SuperAv.Export();
            return d;
        }

        static void Collect(CloudSaveData d, string model)
        {
            if (Shops.Owned(model)) d.owned.Add(model);
            string m = PlayerPrefs.GetString("mod_" + model, "");
            if (!string.IsNullOrEmpty(m)) { d.modKeys.Add(model); d.modVals.Add(m); }
        }

        void Import(CloudSaveData d)
        {
            Game g = Game.I;
            PlayerPrefs.SetInt("para2", d.money);
            PlayerPrefs.SetInt("silah", d.gun ? 1 : 0);
            PlayerPrefs.SetInt("mermi", d.ammo);
            PlayerPrefs.SetFloat("zirh", d.armor);
            PlayerPrefs.SetInt("hikaye", d.story);
            PlayerPrefs.SetString("ana_araba", d.anaAraba ?? "");
            PlayerPrefs.SetInt("banka", d.banka);
            if (d.gunlukSon > PlayerPrefs.GetInt("gunluk_son", -10)) { PlayerPrefs.SetInt("gunluk_son", d.gunlukSon); PlayerPrefs.SetInt("gunluk_seri", d.gunlukSeri); }
            PlayerPrefs.SetInt("sigorta_bitis", Mathf.Max(d.sigortaBitis, PlayerPrefs.GetInt("sigorta_bitis", 0)));
            if (d.faizGun > 0) PlayerPrefs.SetInt("banka_faiz_gun", Mathf.Max(d.faizGun, PlayerPrefs.GetInt("banka_faiz_gun", 0)));
            PlayerPrefs.SetFloat("zip_sn", d.zipSn);
            PlayerPrefs.SetInt("zip_sms", d.zipSms);
            if (!string.IsNullOrEmpty(d.zipSinirsiz)) PlayerPrefs.SetString("zip_sinirsiz", d.zipSinirsiz);
            Basarim.Import(d.basarim);
            if (!string.IsNullOrEmpty(d.karakter)) Karakter.Kod = d.karakter;
            SuperAv.Import(d.avlar);
            if (!string.IsNullOrEmpty(d.bolumler))
                foreach (string bp in d.bolumler.Split(';'))
                {
                    int e = bp.IndexOf('=');
                    if (e <= 0) continue;
                    int st; int.TryParse(bp.Substring(e + 1), out st);
                    if (st > PlayerPrefs.GetInt("bolum_" + bp.Substring(0, e), 0)) PlayerPrefs.SetInt("bolum_" + bp.Substring(0, e), st);
                }
            if (d.uygulamalar != null)
                foreach (string u in d.uygulamalar.Split(','))
                {
                    if (u.Length == 0) continue;
                    if (u[0] == '!') PlayerPrefs.SetInt("app_" + u.Substring(1) + "_olu", 1); else PlayerPrefs.SetInt("app_" + u, 1);
                }
            // eski bulut kaydinda (ver 1) yeni modeller hic yazilmamis: ayni hesapsa telefondaki sahiplik korunur, silinmez
            bool ayniHesap = PlayerPrefs.GetString("kayit_hesap", "") == playerId;
            foreach (CarDef c in CarLib.ForSale())
            {
                if (d.ver < 2 && ayniHesap && c.model.StartsWith("k_")) continue;
                PlayerPrefs.SetInt("own_" + c.model, d.owned.Contains(c.model) ? 1 : 0);
                if (!ayniHesap) PlayerPrefs.DeleteKey("mod_" + c.model);   // baska hesabin modifiyesi kalmasin
            }
            for (int i = 0; i < d.modKeys.Count && i < d.modVals.Count; i++) PlayerPrefs.SetString("mod_" + d.modKeys[i], d.modVals[i]);
            for (int i = 0; i < Garages.Names.Length; i++)
            {
                if (d.garajAl != null && i < d.garajAl.Count) PlayerPrefs.SetInt("garaj_al_" + i, d.garajAl[i]);
                if (d.garajIc != null && i < d.garajIc.Count) PlayerPrefs.SetString("garaj_" + i, d.garajIc[i] ?? "");
            }
            if (d.pistRekor > 0f && (PlayerPrefs.GetFloat("pist_rekor", 0f) <= 0f || d.pistRekor < PlayerPrefs.GetFloat("pist_rekor", 0f))) PlayerPrefs.SetFloat("pist_rekor", d.pistRekor);
            PlayerPrefs.SetInt("kayit_ts", (int)d.ts);
            PlayerPrefs.Save();
            if (g != null)
            {
                g.money = d.money; g.hasGun = d.gun; g.ammo = d.ammo; g.armor = d.armor;
                if (d.missions > g.missionsDone) g.missionsDone = d.missions;
            }
            if (Story.I != null && !Story.I.active) Story.I.progress = d.story;
            if (g != null && g.inCar && g.car != null && g.car.owned) CarMods.ApplySaved(g.car);
        }

        async Task CloudLoad()
        {
            try
            {
                Dictionary<string, Unity.Services.CloudSave.Models.Item> r = await CloudSaveService.Instance.Data.Player.LoadAsync(new HashSet<string> { "kayit" });
                Unity.Services.CloudSave.Models.Item it;
                string acc = PlayerPrefs.GetString("kayit_hesap", "");
                if (r != null && r.TryGetValue("kayit", out it) && it != null)
                {
                    CloudSaveData d = JsonUtility.FromJson<CloudSaveData>(it.Value.GetAs<string>());
                    cloudLock = it.WriteLock;
                    bool offlinePlay = PlayerPrefs.GetInt("cevrimdisi", 0) == 1 && acc == playerId && !SaveGuard.Foreign;
                    bool sameBase = PlayerPrefs.GetString("kayit_surum", "") == (it.WriteLock ?? "");
                    if (offlinePlay && sameBase)
                    {
                        // bakim sirasinda oynanan ilerleme: bulut o zamandan beri degismediyse telefondaki yuklenir
                        synced = true;
                        await CloudSave(true);
                        if (Game.I != null) Game.I.Message("Bakımdayken oynadığın ilerleme hesabına kaydedildi.", 4f);
                    }
                    // hesap buluttadir: telefondaki kayit (yedekten geri yuklenmis olsa bile) bulutla ezilir
                    else if (d != null)
                    {
                        Import(d);
                        if (Game.I != null) Game.I.Message(offlinePlay ? "Hesabında daha yeni bir kayıt vardı, o yüklendi." : "Hesabın yüklendi.", 3f);
                    }
                    else { CleanForeign(); await CloudSave(true); }   // buluttaki kayit okunamadi (bozuk): telefondaki (temizse) yuklenir
                    PlayerPrefs.SetInt("cevrimdisi", 0);
                    PlayerPrefs.SetString("kayit_surum", cloudLock ?? "");
                }
                else { cloudLock = null; CleanForeign(acc.Length > 0 && acc != playerId); await CloudSave(true); PlayerPrefs.SetInt("cevrimdisi", 0); }
                synced = true;
                cloudDown = false;
                SaveGuard.Stamp();   // hesap yuklendi: kayit artik bu telefonun
                PlayerPrefs.SetString("kayit_hesap", playerId);
                PlayerPrefs.Save();
                lastJson = JsonUtility.ToJson(Export());
                if (Game.I != null) Game.I.AfterLogin();   // oyun kapanmadan yenilenir
            }
            catch (Exception e) { Debug.LogWarning("bulut yukleme: " + e); status = "Bulut kaydı okunamadı: " + Short(e); MarkDown(e); }
        }

        /// <summary>Hesaba ilk kez yuklenecek telefon kaydi baska telefondan atilmissa yuklenmez, once silinir.</summary>
        void CleanForeign(bool baskaHesap = false)
        {
            if (!SaveGuard.Foreign && !baskaHesap) return;
            YeniKayit();
            Game g = Game.I;
            if (g != null) { g.Message(baskaHesap ? "Yeni hesap sıfırdan başladı. Eski ilerlemen diğer hesabında duruyor." : "Telefondaki kayıt bu telefona ait değildi, hesaba yüklenmedi. Hazır save olmaz!", 4f); }
        }

        public async Task CloudSave(bool force)
        {
            if (!signedIn || saving || outdated) return;
            CloudSaveData d = Export();
            string body = JsonUtility.ToJson(d);
            if (!force && body == lastJson) return;
            saving = true;
            try
            {
                d.ts = Now();
                PlayerPrefs.SetInt("kayit_ts", (int)d.ts);
                string js = JsonUtility.ToJson(d);
                Dictionary<string, string> res = await CloudSaveService.Instance.Data.Player.SaveAsync(new Dictionary<string, Unity.Services.CloudSave.Models.SaveItem> { { "kayit", new Unity.Services.CloudSave.Models.SaveItem(js, cloudLock) } });
                string wl;
                if (res != null && res.TryGetValue("kayit", out wl)) { cloudLock = wl; PlayerPrefs.SetString("kayit_surum", wl ?? ""); }
                lastJson = JsonUtility.ToJson(Export());
                lastSaveOk = true;
            }
            catch (Exception e)
            {
                lastSaveOk = false;
                Debug.LogWarning("bulut kayit: " + e.Message);
                MarkDown(e);
                if (cloudDown) { PlayerPrefs.SetInt("cevrimdisi", 1); synced = false; }
                string m = e.ToString().ToLowerInvariant();
                // baska bir yerden (ikinci telefon / eski kayit) yazilmis: bulut kazanir
                if (m.Contains("conflict") || m.Contains("409") || m.Contains("lock")) { saving = false; synced = false; await CloudLoad(); }
            }
            finally { saving = false; }
        }

        public bool lastSaveOk;

        /// <summary>Kaydet ve sonucu bekle (pazar satisi gibi geri alinamaz islemler icin).</summary>
        /// <summary>Hesap zorunlu: oyuna girmek icin giris + bulut kaydi okunmus olmali.</summary>
        public bool Ready { get { return signedIn && synced; } }
        public bool syncing;
        public async void RetrySync()
        {
            if (!signedIn || syncing) return;
            syncing = true; status = "Hesap yükleniyor...";
            await CloudLoad();
            syncing = false;
            if (synced) status = "Hesabın yüklendi.";
        }

        public async Task<bool> SaveStrict()
        {
            if (!signedIn || !synced) return false;
            for (int i = 0; i < 20 && saving; i++) await Task.Delay(100);
            await CloudSave(true);
            return lastSaveOk;
        }

        public async void SaveNow()
        {
            status = "Kaydediliyor...";
            await CloudSave(true);
            status = signedIn ? "Buluta kaydedildi." : "Önce giriş yap.";
        }

        void Update()
        {
            if (outdated)
            {
                if (Game.I != null && Game.I.state != GameState.Title) PlayerPrefs.SetInt("cevrimdisi", 1);
                return;
            }
            if (cloudDown)
            {
                // bakimda oynaniyor: ilerleme telefonda; ara ara servisler acildi mi dene
                if (Game.I != null && Game.I.state != GameState.Title) PlayerPrefs.SetInt("cevrimdisi", 1);
                downRetryT -= Time.unscaledDeltaTime;
                if (downRetryT <= 0f) { downRetryT = 120f; AutoSignIn(); }
                return;
            }
            if (!signedIn) return;
            checkT -= Time.unscaledDeltaTime;
            if (checkT <= 0f) { checkT = 60f; Fire(); }
        }

        async void Fire() { await CloudSave(false); }

        void OnApplicationPause(bool p) { if (p && signedIn) Fire(); }

        // ---------------------------------------------------------------- kurucu paneli
        public string FounderAction(int what)
        {
            if (!IsFounder) return "Bu panel sadece kurucuya açık.";
            Game g = Game.I;
            switch (what)
            {
                case 0: g.AddMoney(100000); return "+$100.000";
                case 1: g.AddMoney(1000000); return "+$1.000.000";
                case 2: if (Story.I != null) Story.I.FinishAll(); return "Tüm hikâye görevleri bitti!";
                case 3: if (Wanted.I != null) Wanted.I.Clear(); return "Aranma silindi.";
                case 4:
                    foreach (CarDef c in CarLib.Heroes) PlayerPrefs.SetInt("own_" + c.model, 1);
                    foreach (CarDef c in CarLib.Civil) PlayerPrefs.SetInt("own_" + c.model, 1);
                    foreach (CarDef c in KCars.All) PlayerPrefs.SetInt("own_" + c.model, 1);
                    PlayerPrefs.Save();
                    return "Tüm arabalar senin!";
                case 6: if (Story.I != null) Story.I.ResetAll(); return "Görevler sıfırlandı.";
                case 5:
                    g.health = 100f; g.armor = 100f; g.hasGun = true; g.ammo += 200; g.SaveGear();
                    if (g.inCar && g.car != null) { g.car.health = 1000f; g.car.engineOn = true; g.car.nitro = 1f; }
                    return "Can, zırh, silah ve araba tam!";
            }
            return null;
        }
    }
}
