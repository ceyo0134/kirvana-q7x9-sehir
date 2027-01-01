using UnityEngine;
using UnityEngine.Rendering.PostProcessing;
using UnityEngine.Rendering;

namespace Kirvana
{
    public enum GameState { Playing, Dead, Busted, Paused, Shop, Map, Cutscene, Phone, Taxi, Title, Photo, Replay, Editor }

    /// <summary>Oyunun merkezi: kurulum, arac binme/inme, can, para, olum/yakalanma.</summary>
    public class Game : MonoBehaviour
    {
        public static Game I;
        public System.Random rnd = new System.Random();
        public City city;
        public Camera cam;
        public CameraRig rig;
        public PlayerOnFoot player;
        public Vehicle car, nearCar;
        public Vehicle rideCar, nearRemote;
        public Vehicle lastCar;                // en son indigimiz araba (online'da park halinde arkadasa gorunur)    // online: arkadasin arabasinda yolcu koltugu
        public bool riding;                    // yolcu koltugunda (araba bir an kaybolsa bile durum korunur)
        public int rideId = -1;                // hangi oyuncunun arabasi
        public bool Riding { get { return riding; } }
        public bool inCar;
        public GameState state = GameState.Playing;
        public int money, peopleHit, missionsDone;
        public float health = 100f, armor;
        public bool hasGun;
        public int ammo;
        public bool hasWaypoint;
        public Vector3 waypoint;
        public Vector3 wpDirectPt = new Vector3(1e9f, 0f, 1e9f);   // yol agi disi (kurs vb.) GPS noktasi
        public string wpLabel = "";
        float bonusMsgT;
        public string msg = "", bigText = "";
        public float msgT, bigT;
        public Color bigColor = Color.white;
        Light sun;
        ReflectionProbe probe;
        PostProcessLayer ppLayer;
        AmbientOcclusion ppAO;
        Bloom ppBloom;
        ColorGrading ppGrade;
        Vignette ppVig;
        float gradeExp = 0.55f;
        float bloomBase = -1f;
        bool bloomSoft;
        /// <summary>Epilepsi guvenli modda bloom (parlama) yumusatilir.</summary>
        /// <summary>Oyun saati (dakika). Gece-gunduz dongusu eklenince ona baglanir.</summary>
        public int ClockMinutes() { return Gece.Minutes; }
        public string WeatherText() { return Hava.Text; }

        public void SoftBloom()
        {
            if (ppBloom == null || bloomBase < 0f || bloomSoft == Ayarlar.epi) return;
            bloomSoft = Ayarlar.epi;
            ppBloom.intensity.value = Ayarlar.epi ? bloomBase * 0.35f : bloomBase;
        }
        public const int CarLayer = City.LayerCar;
        Vector3 probePos = new Vector3(0f, -999f, 0f);
        float probeT;
        int probeId = -1;
        int probeRes = 128;
        float downT, lastHurt, hornCd, nearScan, saveT;
        Vector3 respawnAt;
        int nativeW, nativeH;

        public Vector3 PlayerPos { get { return inCar && car != null ? car.transform.position : (player != null ? player.transform.position : Vector3.zero); } }
        public Vector3 PlayerVel { get { return inCar && car != null ? car.rb.velocity : (player != null && player.cc != null ? player.cc.velocity : Vector3.zero); } }

        public float loadProgress;
        public bool Loaded { get { return loaded; } }
        float titleYaw;

        void Awake()
        {
            // kemik basina 1 agirlik (OneBone) ozel karakterin el/ayak eklemlerini parcaliyordu: 4 kemik
            QualitySettings.skinWeights = SkinWeights.FourBones;
            I = this;
            Ayarlar.Load();
            gameObject.AddComponent<Loader>();
        }

        System.Collections.IEnumerator Start()
        {
            loadProgress = 0.01f;
            yield return null;
            yield return null;
            QualitySettings.vSyncCount = 0;
            QualitySettings.pixelLightCount = 1;
            ApplyFps(PlayerPrefs.GetInt("fps", 90));
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            nativeW = Display.main.systemWidth;
            nativeH = Display.main.systemHeight;
            Sfx.Init(gameObject);

            GameObject cgo = GameObject.Find("Kamera");
            if (cgo == null)
            {
                cgo = new GameObject("Kamera");
                cgo.tag = "MainCamera";
                cgo.AddComponent<Camera>();
                cgo.AddComponent<AudioListener>();
            }
            cam = cgo.GetComponent<Camera>();
            ppLayer = cgo.GetComponent<PostProcessLayer>();
            PostProcessVolume vol = FindObjectOfType<PostProcessVolume>();
            if (vol != null && vol.sharedProfile != null)
            {
                vol.sharedProfile.TryGetSettings(out ppAO);
                vol.sharedProfile.TryGetSettings(out ppBloom);
                vol.sharedProfile.TryGetSettings(out ppGrade);
                vol.sharedProfile.TryGetSettings(out ppVig);
            }
            cam.nearClipPlane = 0.25f;
            cam.farClipPlane = 430f;
            cam.allowHDR = true;
            cam.allowMSAA = false;
            cam.fieldOfView = 60f;

            SetupEnvironment();
            city = new GameObject("Sehir").AddComponent<City>();
            yield return StartCoroutine(city.BuildRoutine(20261202, f => loadProgress = f));
            yield return null;

            GameObject pgo = new GameObject("Oyuncu");
            player = pgo.AddComponent<PlayerOnFoot>();
            player.Init();
            player.Teleport(new Vector3(City.BC(3) - 3f, City.CURB + 0.1f, City.BC(3) - 30.5f), 90f);

            rig = gameObject.AddComponent<CameraRig>();
            rig.Init(cam);
            gameObject.AddComponent<Wanted>();
            gameObject.AddComponent<Population>();
            gameObject.AddComponent<Missions>().Init(city);
            gameObject.AddComponent<Shops>().Init();
            gameObject.AddComponent<Story>().Init();
            gameObject.AddComponent<Hud>();
            gameObject.AddComponent<Calls>();
            gameObject.AddComponent<PhotoMode>();
            new GameObject("HaritaYap").AddComponent<HaritaYap>();
            gameObject.AddComponent<Replay>();
            gameObject.AddComponent<Economy>();
            gameObject.AddComponent<Erisim>();
            gameObject.AddComponent<Arkadas>();
            gameObject.AddComponent<Telefon>();
            gameObject.AddComponent<Kurucu>();
            gameObject.AddComponent<Mekanlar>();
            gameObject.AddComponent<Gece>();
            gameObject.AddComponent<Hava>();
            gameObject.AddComponent<Radyo>();
            gameObject.AddComponent<Muzik>();
            gameObject.AddComponent<YeniMekanik>();
            gameObject.AddComponent<YeniHarita>();
            gameObject.AddComponent<YeniOnline>();
            gameObject.AddComponent<Isler>();
            gameObject.AddComponent<Atolye>();
            gameObject.AddComponent<Bolumler>();
            gameObject.AddComponent<SuperAv>();
            gameObject.AddComponent<Galerici>();
            gameObject.AddComponent<Beta>();
            gameObject.AddComponent<Otopilot>();
            gameObject.AddComponent<OnlineSosyal>();
            gameObject.AddComponent<Account>();
            gameObject.AddComponent<Online>();
            gameObject.AddComponent<Race>();
            gameObject.AddComponent<Garages>();
            gameObject.AddComponent<Yansima>();
            Skids.Ensure();
            loadProgress = 0.86f;
            yield return null;
            bool tour = TourBot.TryStart(gameObject);

            SaveGuard.Check();
            startCar = SpawnMainCar();

            money = PlayerPrefs.GetInt("para2", 500);
            hasGun = PlayerPrefs.GetInt("silah", 0) == 1;
            ammo = PlayerPrefs.GetInt("mermi", 0);
            armor = PlayerPrefs.GetFloat("zirh", 0f);
            ApplyQuality(QualityLevel());
            rig.SnapBehind();
            loadProgress = 0.92f;
            yield return null;
            Population.I.Warm();
            if (probe != null) probe.RenderProbe();
            loadProgress = 1f;
            yield return null;
            loaded = true;
            if (tour) StartPlay();
            else
            {
                // acilis menusu: sehir arkada canli, kamera yavasca doner
                state = GameState.Title;
                rig.manual = true;
                titleYaw = 200f;
            }
        }

        public Vehicle startCar;
        public float refreshT;          // hesap yuklenince kisa "yenileniyor" ekrani
        public int refreshCount;

        static bool InAnyGarage(string model)
        {
            for (int i = 0; i < Garages.Names.Length; i++) if (Garages.Stored(i).Contains(model)) return true;
            return false;
        }

        /// <summary>Ana arabayi (en son bindigin kendi araban; yoksa ilk/en iyi araban) baslangic yerine, modifiyeleriyle koyar.</summary>
        Vehicle SpawnMainCar()
        {
            CarDef d = null;
            string m = PlayerPrefs.GetString("ana_araba", "");
            if (!string.IsNullOrEmpty(m) && Shops.Owned(m) && !InAnyGarage(m)) d = CarLib.Find(m);
            if (d == null && Shops.Owned(CarLib.Starter.model) && !InAnyGarage(CarLib.Starter.model)) d = CarLib.Starter;
            if (d == null) foreach (CarDef c in Shops.OwnedCars()) if (!InAnyGarage(c.model)) { d = c; break; }
            bool own = d != null;
            if (d == null) d = CarLib.Starter;   // hic araban yoksa (veya hepsi garajda) sokakta sahipsiz bir araba durur
            Vehicle v = CarLib.Spawn(d, new Vector3(City.BC(3) + 4f, City.CURB + 0.35f, City.BC(3) - 22.5f), 180f);
            v.isParked = true;
            v.handbrake = 1f;
            v.brake = 1f;
            v.health = 1000f;
            Population.I.Release(v);
            if (own)
            {
                if (Shops.I != null) Shops.I.Track(v);
                CarMods.ApplySaved(v);
            }
            else v.owned = false;
            return v;
        }

        /// <summary>Hesap buluttan yuklendi: oyunu kapatmadan yenile (para, arabalar, modifiyeler, ana araba).</summary>
        public void AfterLogin()
        {
            refreshCount++;
            if (TourBot.Active) return;
            if (!loaded || state != GameState.Title) { RefreshOwnedCars(); return; }   // oyun icindeyken isinlama yok
            StopCoroutine("RefreshRoutine");
            StartCoroutine("RefreshRoutine");
        }

        void RefreshOwnedCars()
        {
            foreach (Vehicle v in FindObjectsOfType<Vehicle>())
            {
                if (v == null || v.remote || v.def == null || !v.owned) continue;
                if (Shops.Owned(v.def.model)) CarMods.ApplySaved(v);
                else { CarMods.Apply(v, new ModData()); v.owned = false; }
            }
        }

        System.Collections.IEnumerator RefreshRoutine()
        {
            refreshT = 1.4f;
            yield return new WaitForSecondsRealtime(0.35f);   // ekran karardi
            if (inCar) ExitCar(true);
            if (startCar != null && startCar != car) Destroy(startCar.gameObject);
            if (lastCar == startCar) lastCar = null;
            yield return null;
            RefreshOwnedCars();
            startCar = SpawnMainCar();
            lastCar = startCar;
            money = PlayerPrefs.GetInt("para2", 500);
            hasGun = PlayerPrefs.GetInt("silah", 0) == 1;
            ammo = PlayerPrefs.GetInt("mermi", 0);
            armor = PlayerPrefs.GetFloat("zirh", 0f);
            if (Story.I != null && !Story.I.active) Story.I.progress = PlayerPrefs.GetInt("hikaye", Story.I.progress);
            player.Teleport(new Vector3(City.BC(3) - 3f, City.CURB + 0.1f, City.BC(3) - 30.5f), 90f);
            yield return new WaitForSecondsRealtime(0.5f);
        }

        /// <summary>Acilis menusunden oyuna gec.</summary>
        /// <summary>Disaridan atilmis kayit reddedildi: her seyi sifirla, yeni oyun.</summary>
        public void RejectForeignSave()
        {
            SaveGuard.Wipe();
            money = 500; hasGun = false; ammo = 0; armor = 0f; missionsDone = 0;
            if (Story.I != null) Story.I.progress = 0;
            foreach (Vehicle v in FindObjectsOfType<Vehicle>()) if (v.owned) { CarMods.Apply(v, new ModData()); v.owned = Shops.Owned(v.def.model); }
            SaveAll();
            StartPlay();
        }

        public void StartPlay()
        {
            rig.manual = false;
            rig.SnapBehind();
            SetState(GameState.Playing);
            if (Story.I.progress == 0) Story.I.Intro();
            else Message("Ceyo City'ye tekrar hoş geldin!", 3f);
        }

        /// <summary>Duraklatma menusunden acilis menusune don.</summary>
        public void ToTitle()
        {
            if (HaritaYap.Active && HaritaYap.I != null) { HaritaYap.I.Leave(); return; }
            SaveAll();
            Hud.menuPage = 0;
            SetState(GameState.Title);
            rig.manual = true;
            titleYaw = cam.transform.eulerAngles.y + 180f;
        }

        /// <summary>Ana menu: ana arabanin etrafinda yavas donen sinematik kamera (yoksa oyuncunun cevresi).</summary>
        void TitleCam()
        {
            titleYaw += Time.unscaledDeltaTime * (Ayarlar.CalmCamera ? 3f : 7f);
            Vehicle tc = startCar != null ? startCar : (inCar ? car : null);
            Vector3 c; float dist, hgt;
            if (tc != null) { c = tc.transform.position + Vector3.up * 0.6f; dist = tc.length * 0.85f + 3.2f; hgt = 1.3f + 0.4f * Mathf.Sin(titleYaw * 0.02f); }
            else { c = player != null ? player.transform.position : Vector3.zero; dist = 26f; hgt = 11f; }
            Quaternion r = Quaternion.Euler(0f, titleYaw, 0f);
            Vector3 p = c + r * new Vector3(0f, 0f, -dist) + Vector3.up * hgt;
            cam.transform.position = p;
            // araba ekranin sagina dussun (sol tarafta menu var)
            Vector3 look = c + (tc != null ? cam.transform.right * -1.6f : Vector3.up * 2f);
            cam.transform.rotation = Quaternion.LookRotation(look - p);
            cam.fieldOfView = tc != null ? 50f : 55f;
        }

        /// <summary>Ana menudeki garajdan ana araba secildi.</summary>
        public void SetMainCar(string model)
        {
            if (!Shops.Owned(model)) return;
            PlayerPrefs.SetString("ana_araba", model);
            PlayerPrefs.Save();
            if (state != GameState.Title || inCar) return;
            if (startCar != null) Destroy(startCar.gameObject);
            startCar = SpawnMainCar();
            lastCar = startCar;
        }

        void SetupEnvironment()
        {
            GameObject sg = GameObject.Find("Gunes");
            if (sg == null) sg = new GameObject("Gunes");
            sun = sg.GetComponent<Light>();
            if (sun == null) sun = sg.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.45f;
            sun.color = new Color(1f, 0.93f, 0.82f);
            sun.shadowStrength = 0.8f;
            sun.shadowBias = 0.06f;
            sun.shadowNormalBias = 0.5f;
            sg.transform.rotation = Quaternion.Euler(48f, -38f, 0f);
            RenderSettings.sun = sun;
#if UNITY_2022_1_OR_NEWER
            // Unity 2022+: gokyuzu ortam isigi oyunda kendiliginden hesaplanmiyor (golgeler kapkara kaliyordu) -> acik renkler
            if (false)
#else
            if (RenderSettings.skybox != null)
#endif
            {
                RenderSettings.ambientMode = AmbientMode.Skybox;
                RenderSettings.ambientIntensity = 1.05f;
            }
            else
            {
                RenderSettings.ambientMode = AmbientMode.Trilight;
                RenderSettings.ambientSkyColor = new Color(0.66f, 0.75f, 0.9f);
                RenderSettings.ambientEquatorColor = new Color(0.62f, 0.64f, 0.66f);
                RenderSettings.ambientGroundColor = new Color(0.36f, 0.34f, 0.31f);
            }
            RenderSettings.reflectionIntensity = 1f;
            Goruntu.Hazirla();
            if (GetComponent<Goruntu>() == null) new GameObject("Goruntu").AddComponent<Goruntu>();
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.68f, 0.77f, 0.89f);
            RenderSettings.fogStartDistance = 150f;
            RenderSettings.fogEndDistance = 420f;
            if (RenderSettings.skybox == null)
            {
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = RenderSettings.fogColor;
            }
            else cam.clearFlags = CameraClearFlags.Skybox;
            QualitySettings.realtimeReflectionProbes = true;
            DynamicGI.UpdateEnvironment();
            GameObject pg = new GameObject("Yansima");
            pg.transform.position = new Vector3(0f, 25f, 0f);
            probe = pg.AddComponent<ReflectionProbe>();
            probe.mode = ReflectionProbeMode.Realtime;
            probe.refreshMode = ReflectionProbeRefreshMode.ViaScripting;
            probe.timeSlicingMode = ReflectionProbeTimeSlicingMode.NoTimeSlicing;
            probe.size = new Vector3(3000f, 800f, 3000f);
            probe.resolution = 128;
            probe.clearFlags = ReflectionProbeClearFlags.Skybox;
            probe.nearClipPlane = 1f;
            probe.farClipPlane = 600f;
            probe.importance = 0;
            probe.intensity = 1f;
            probe.cullingMask = 1;   // sadece binalar/yol (Default); araba, insan, agac, esya yok
            probe.shadowDistance = 0f;
            probe.hdr = false;
        }

        /// <summary>Kayitli grafik seviyesi; ilk acilista guclu telefona (8+ cekirdek, 6+ GB) YUKSEK verilir.</summary>
        public static int QualityLevel()
        {
            if (!Application.isMobilePlatform && !TourBot.Active)
            {
                // bilgisayar: ekran kartina gore (dahili kart ORTA, normal kart YUKSEK, 4 GB+ kart ULTRA)
                int vm = SystemInfo.graphicsMemorySize;
                string gn = (SystemInfo.graphicsDeviceName ?? "").ToLowerInvariant();
                bool dahili = (gn.Contains("intel") && !gn.Contains("arc")) || gn.Contains("radeon(tm) graphics") || gn.Contains("radeon graphics") || gn.Contains("basic render");
                int pd = dahili || vm < 1800 ? 1 : (vm >= 3800 && SystemInfo.systemMemorySize >= 7000 ? 3 : 2);
                return Mathf.Clamp(PlayerPrefs.GetInt("kalite2", pd), 0, 3);
            }
            int def = SystemInfo.processorCount >= 8 && SystemInfo.systemMemorySize >= 5500 ? 2 : (SystemInfo.systemMemorySize < 4500 || SystemInfo.processorCount < 8 ? 0 : 1);   // eski/zayif telefon: DUSUK
            return Mathf.Clamp(PlayerPrefs.GetInt("kalite2", def), 0, 3);
        }

        /// <summary>Gece Ultra'da ekran kararmasin: gunduz 0.55, gece +1.7'ye kadar (Gece.cs cagirir).</summary>
        public void SetNightExposure(float day)
        {
            if (ppGrade == null) return;
            float e = Mathf.Lerp(1.7f, 0.55f, Mathf.Clamp01(day));
            gradeExp = Mathf.Lerp(gradeExp, e, 0.1f);
            ppGrade.postExposure.value = gradeExp;
        }

        public void ApplyQuality(int q)
        {
            Population pop = Population.I;
            ApplyFx(q);
            // keskinlik: YUKSEK/ULTRA'da FXAA (bulaniklastirir) yerine donanim MSAA
            int msaa = q == 3 ? 2 : 0;   // 4x MSAA ve YUKSEK'te 2x cok agirdi: sadece ULTRA'da 2x
            QualitySettings.antiAliasing = msaa;
            cam.allowMSAA = msaa > 0;
            if (ppLayer != null)
                ppLayer.antialiasingMode = msaa > 0 ? PostProcessLayer.Antialiasing.None : (q == 1 ? PostProcessLayer.Antialiasing.FastApproximateAntialiasing : PostProcessLayer.Antialiasing.None);
            curQ = q;
            if (probe != null) probe.enabled = true;   // yansima her kalitede acik (dusukte kucuk harita + seyrek yenileme)
            if (q == 0)
            {
                QualitySettings.shadows = ShadowQuality.Disable;
                if (sun != null) sun.shadows = LightShadows.None;
                if (pop != null) { pop.trafficTarget = 6; pop.pedTarget = 8; }
                cam.farClipPlane = 230f;
                RenderSettings.fogStartDistance = 60f;
                RenderSettings.fogEndDistance = 220f;
                SetRes(0.5f);
            }
            else if (q == 1)
            {
                QualitySettings.shadows = ShadowQuality.HardOnly;
                QualitySettings.shadowDistance = 45f;
                QualitySettings.shadowCascades = 1;
                QualitySettings.shadowResolution = ShadowResolution.Medium;
                if (sun != null) sun.shadows = LightShadows.Hard;
                if (pop != null) { pop.trafficTarget = 13; pop.pedTarget = 22; }
                cam.farClipPlane = 340f;
                RenderSettings.fogStartDistance = 115f;
                RenderSettings.fogEndDistance = 335f;
                SetRes(0.72f);
            }
            else if (q == 2)
            {
                QualitySettings.shadows = ShadowQuality.All;
                QualitySettings.shadowDistance = 60f;
                QualitySettings.shadowCascades = 1;                                // tek kademe + 2K: ekran derinligi gecisi gerekmez
                QualitySettings.shadowResolution = ShadowResolution.High;
                if (sun != null) sun.shadows = LightShadows.Soft;
                if (pop != null) { pop.trafficTarget = 16; pop.pedTarget = 28; }
                cam.farClipPlane = 400f;
                RenderSettings.fogStartDistance = 140f;
                RenderSettings.fogEndDistance = 395f;
                SetRes(0.8f);
            }
            else
            {
                // ULTRA (hafifletildi): 4 kademeli/4K golge yerine 2 kademe 2K golge, AO kapali,
                // tam cozunurluk yerine %90 (fark gozle secilmez, GPU yuku ~%20 azalir)
                QualitySettings.shadows = ShadowQuality.All;
                QualitySettings.shadowDistance = GucluGpu ? 75f : 60f;
                QualitySettings.shadowCascades = 1;
                QualitySettings.shadowResolution = ShadowResolution.High;
                if (sun != null) sun.shadows = LightShadows.Soft;
                if (pop != null) { pop.trafficTarget = 18; pop.pedTarget = 30; }
                cam.farClipPlane = 450f;
                RenderSettings.fogStartDistance = 165f;
                RenderSettings.fogEndDistance = 445f;
                SetRes(0.75f);
            }
            cozK = PlayerPrefs.GetFloat("cozK" + q, 1f);
            if (cozK < 0.99f) SetRes(CozTaban(q) * cozK);
            cozT = 0f;
            baseFar = cam.farClipPlane; baseFogS = RenderSettings.fogStartDistance; baseFogE = RenderSettings.fogEndDistance;
            viewK = -1f;
            lodTaban = QualitySettings.lodBias; golgeTaban = QualitySettings.shadowDistance; akK = 1f; akMs = 14f; akT = -4f;
        }

        // ---- kendini ayarlayan akicilik: 60 FPS'in altina dusunce uzak gorus, golge ve model mesafesi yavasca kisalir,
        // rahatlayinca geri acilir. Yakin goruntu hic bozulmaz, cozunurluk oynamaz (takilma yapmaz).
        float akK = 1f, akMs = 14f, akT, lodTaban = 1f, golgeTaban = 60f;
        float cozK = 1f, cozT;
        static float CozTaban(int q) { return q == 0 ? 0.5f : q == 1 ? 0.72f : q == 2 ? 0.8f : 0.75f; }

        void Akici(float dt)
        {
            if (TourBot.Active || dt > 0.2f || state == GameState.Paused) return;
            akMs = Mathf.Lerp(akMs, dt * 1000f, 0.04f);
            akT += dt;
            if (akT < 1.2f) return;
            akT = 0f;
            // gorus kisaltmak yetmediyse sorun ekran kartinda: cozunurluk bir basamak iner ve hatirlanir (tekrar takilmasin)
            if (Application.isMobilePlatform && akK <= 0.61f && akMs > 20.5f) cozT += 1.2f; else cozT = 0f;
            if (cozT > 5f && cozK > 0.73f && curQ > 0)
            {
                cozT = -4f; cozK -= 0.09f;
                PlayerPrefs.SetFloat("cozK" + curQ, cozK);
                SetRes(CozTaban(curQ) * cozK);
            }
            float eski = akK;
            if (akMs > 19.5f) akK = Mathf.Max(0.6f, akK - 0.06f);
            else if (akMs < 17.3f) akK = Mathf.Min(1f, akK + 0.03f);
            if (Mathf.Approximately(eski, akK)) return;
            QualitySettings.lodBias = lodTaban * Mathf.Lerp(0.6f, 1f, (akK - 0.6f) / 0.4f);
            if (golgeTaban > 0f) QualitySettings.shadowDistance = golgeTaban * akK;
        }

        // sehir disinda (otoban, dag, pist) bina az: gorus mesafesi acilir
        float baseFar, baseFogS, baseFogE, viewK = -1f;
        int curQ = 1;
        void ViewRange(float dt)
        {
            if (baseFar <= 0f || cam == null || (TourBot.Active && rig != null && rig.manual)) return;
            Vector3 p = PlayerPos;
            float outside = Mathf.Clamp01((Mathf.Max(Mathf.Abs(p.x), Mathf.Abs(p.z)) - 300f) / 120f);
            float hk = Mathf.Clamp01(p.y / 120f);
            float want = 1f + 0.9f * Mathf.Max(outside, hk);
            viewK = viewK < 0f ? want : Mathf.MoveTowards(viewK, want, dt * 0.5f);
            Akici(dt);
            cam.farClipPlane = baseFar * viewK * akK;
            RenderSettings.fogStartDistance = baseFogS * viewK * akK;
            RenderSettings.fogEndDistance = baseFogE * viewK * akK;
        }

        /// <summary>Tam ekran efektleri (parlama, HDR) kaldirabilen ekran karti mi? Orta sinif telefonlarda (Adreno 6xx/710/720, Mali-G5x/6x) ULTRA'yi 20 FPS'e dusuruyordu.</summary>
        public static bool telefonGibi;       // olcum: bilgisayarda telefon ayarini dene
        static int guclu = -1;
        public static bool GucluGpu
        {
            get
            {
                if (telefonGibi) return false;
                if (guclu >= 0) return guclu == 1;
                bool g = !Application.isMobilePlatform;
                string n = (SystemInfo.graphicsDeviceName ?? "").ToLowerInvariant();
                if (!g)
                {
                    System.Text.RegularExpressions.Match m = System.Text.RegularExpressions.Regex.Match(n, "adreno.*?([0-9]{3})");
                    int no;
                    if (m.Success && int.TryParse(m.Groups[1].Value, out no)) g = (no >= 730 && no < 800) || no >= 830 || no == 660;
                    else g = n.Contains("immortalis") || n.Contains("mali-g715") || n.Contains("mali-g720") || n.Contains("mali-g725") || n.Contains("mali-g925") || n.Contains("xclipse");
                }
                guclu = g ? 1 : 0;
                Debug.Log("Ekran karti: " + n + (g ? " (guclu)" : " (orta)"));
                return g;
            }
        }

        /// <summary>Goruntu efektleri ve performans ayarlari (Snapdragon 7 serisinde 60+ FPS hedefi).</summary>
        void ApplyFx(int q)
        {
            QualitySettings.anisotropicFiltering = q >= 2 ? AnisotropicFiltering.ForceEnable : AnisotropicFiltering.Disable;
            QualitySettings.lodBias = q == 3 ? 1.0f : (q == 2 ? 0.85f : (q == 1 ? 0.7f : 0.5f));   // 1.8 (Ultra) tum arabalari 70 m'ye kadar tam modelde tutuyordu
            QualitySettings.shadowProjection = ShadowProjection.CloseFit;
            bool pp = q >= 3 && ppLayer != null && GucluGpu;
            Goruntu.TonAyari(pp);   // YUKSEK ve altinda ton esleme golgelendiricide (ekstra gecis yok)
            if (ppLayer != null) ppLayer.enabled = pp;   // post-process (bloom, ton esleme) Adreno 710 de agir: sadece ULTRA
            if (cam != null)
            {
                cam.allowHDR = pp;
                float[] cull = new float[32];
                float k = q == 3 ? 1.25f : (q == 2 ? 1f : (q == 1 ? 0.8f : 0.45f));
                cull[City.LayerCar] = 260f * k;
                cull[City.LayerFurn] = 85f * k;
                cull[City.LayerPeople] = 110f * k;
                cull[City.LayerTree] = 150f * k;
                cam.layerCullDistances = cull;
                cam.layerCullSpherical = true;
            }
            if (ppAO != null) ppAO.enabled.value = false;    // AO mobilde cok pahali (Ultra'daki kasmanin ana sebebi)
            // model kademesi: DUSUK'te arabalar hep sade (LOD1) model, digerlerinde yakinda tam model
            QualitySettings.maximumLODLevel = q == 0 ? 1 : 0;
            CarTextureTier(q);
            if (ppBloom != null) { ppBloom.fastMode.value = true; bloomBase = ppBloom.intensity.value; }
            probeRes = q >= 2 ? 128 : (q == 1 ? 64 : 32);
            if (ppGrade != null)
            {
                // ACES + yuksek kontrast/doygunluk araba renklerini kaydiriyor ve geceyi kapatiyordu: dogal ton esleme
                ppGrade.tonemapper.value = Tonemapper.Neutral;
                ppGrade.contrast.value = 5f;
                ppGrade.saturation.value = 6f;
                ppGrade.temperature.value = 0f;
            }
            if (ppVig != null) ppVig.intensity.value = 0.16f;
            if (probe != null)
            {
                probe.refreshMode = ReflectionProbeRefreshMode.ViaScripting;
                probe.timeSlicingMode = ReflectionProbeTimeSlicingMode.IndividualFaces;
                probe.resolution = probeRes;
                probe.farClipPlane = q >= 2 ? (GucluGpu ? 240f : 150f) : 160f;
                probe.cullingMask = q >= 2 ? (1 | (1 << City.LayerFurn)) : 1;   // yuksekte sokak lambalari/tabelalar da yansir
                probePos = new Vector3(0f, -999f, 0f);
            }
        }

        /// <summary>
        /// Araba dokusu kademesi (mipmap limit gruplari): ULTRA 4K, YUKSEK 2K, ORTA 1K, DUSUK 512.
        /// "Arac4K" grubu 4096'lik, "Arac" grubu 2048 ve altindaki araba dokulari. Sehir dokulari etkilenmez.
        /// </summary>
        public static void CarTextureTier(int q)
        {
#if UNITY_2022_2_OR_NEWER
            int b4 = 3 - q;                    // 4096 -> 4096/2048/1024/512
            int b2 = Mathf.Max(0, 2 - q);      // 2048 -> 2048/2048/1024/512
            QualitySettings.globalTextureMipmapLimit = q == 0 ? 1 : 0;   // DUSUK: tum dokular yari boy (bellek + bant genisligi)
            try
            {
                QualitySettings.SetTextureMipmapLimitSettings("Arac4K", new TextureMipmapLimitSettings { limitBias = b4, limitBiasMode = TextureMipmapLimitBiasMode.OffsetGlobalLimit });
                QualitySettings.SetTextureMipmapLimitSettings("Arac", new TextureMipmapLimitSettings { limitBias = b2, limitBiasMode = TextureMipmapLimitBiasMode.OffsetGlobalLimit });
            }
            catch (System.Exception e) { Debug.Log("Doku kademesi ayarlanamadi: " + e.Message); }
#endif
        }

        public void ApplyFps(int fps)
        {
            fps = fps >= 120 ? 120 : (fps >= 90 ? 90 : 60);
            PlayerPrefs.SetInt("fps", fps);
            Application.targetFrameRate = fps;
            RequestRefresh(fps);
        }

        /// <summary>Android: ekranin yuksek yenileme hizini (90/120 Hz) iste.</summary>
        static void RequestRefresh(float hz)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                AndroidJavaClass up = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                AndroidJavaObject act = up.GetStatic<AndroidJavaObject>("currentActivity");
                act.Call("runOnUiThread", new AndroidJavaRunnable(() =>
                {
                    try
                    {
                        AndroidJavaObject win = act.Call<AndroidJavaObject>("getWindow");
                        AndroidJavaObject lp = win.Call<AndroidJavaObject>("getAttributes");
                        try
                        {
                            AndroidJavaObject disp = act.Call<AndroidJavaObject>("getWindowManager").Call<AndroidJavaObject>("getDefaultDisplay");
                            AndroidJavaObject cur = disp.Call<AndroidJavaObject>("getMode");
                            int cw = cur.Call<int>("getPhysicalWidth"), ch = cur.Call<int>("getPhysicalHeight");
                            AndroidJavaObject[] modes = disp.Call<AndroidJavaObject[]>("getSupportedModes");
                            int best = -1;
                            float bestHz = 0f;
                            foreach (AndroidJavaObject m in modes)
                            {
                                if (m.Call<int>("getPhysicalWidth") != cw || m.Call<int>("getPhysicalHeight") != ch) continue;
                                float r = m.Call<float>("getRefreshRate");
                                if (r <= hz + 1f && r > bestHz) { bestHz = r; best = m.Call<int>("getModeId"); }
                            }
                            if (best >= 0) lp.Set("preferredDisplayModeId", best);
                        }
                        catch (System.Exception) { }
                        lp.Set("preferredRefreshRate", hz);
                        win.Call("setAttributes", lp);
                    }
                    catch (System.Exception e) { Debug.Log("Yenileme hizi istenemedi: " + e.Message); }
                }));
            }
            catch (System.Exception e) { Debug.Log("Yenileme hizi istenemedi: " + e.Message); }
#endif
        }

        void LateUpdate()
        {
            if (!loaded) return;
            if (state == GameState.Title) TitleCam();
            // yansima: oyuncu 35 m ilerleyince ya da 8 sn'de bir, yuzleri karelere bolerek yenilenir
            if (probe == null || cam == null || state == GameState.Paused || curQ == 0) return;
            if (probeId >= 0 && !probe.IsFinishedRendering(probeId)) return;
            Vector3 c = PlayerPos;
            probeT -= Time.unscaledDeltaTime;
            // orta ekran kartinda surerken 35 m'de bir yenilemek sehri surekli ikinci kez cizdiriyordu
            float mes = Util.FlatDist(c, probePos);
            if (probeT <= 0f || (GucluGpu ? mes > 35f : mes > 90f && probeT < 3f) || mes > 300f)
            {
                probeT = curQ == 0 ? 22f : 8f;
                probePos = c;
                probe.transform.position = new Vector3(c.x, Mathf.Max(2.5f, c.y + 2.5f), c.z);
                probeId = probe.RenderProbe();
            }
        }

        public void SetResPublic(float s) { SetRes(s); }
        void SetRes(float s)
        {
            if (!Application.isMobilePlatform || nativeW <= 0) return;
            int w = Mathf.RoundToInt(nativeW * s), h = Mathf.RoundToInt(nativeH * s);
            if (Screen.width != w) Screen.SetResolution(w, h, true);
        }

        /// <summary>Korna: modifiyedeki korna tipine gore (kalin, ince, cift nota, hava kornasi).</summary>
        void PlayHorn(Vehicle car)
        {
            int m = car != null ? car.hornMode : 0;
            Vector3 pos = car.transform.position;
            float pt = m > 0 && m < CarMods.HornPitch.Length ? CarMods.HornPitch[m] : 1f;
            if (m == 0) { Sfx.Play(Sfx.horn, pos, 0.9f); return; }
            Sfx.PlayPitch(m == 4 ? Sfx.hornAir : Sfx.horn, pos, m == 4 ? 1f : 0.9f, m == 4 ? 0.85f : pt);
            if (m == 3) StartCoroutine(SecondHorn(car));
        }

        System.Collections.IEnumerator SecondHorn(Vehicle car)
        {
            yield return new WaitForSeconds(0.04f);
            if (car != null) Sfx.PlayPitch(Sfx.horn, car.transform.position, 0.8f, 1.26f);
        }

        void Update()
        {
            if (!loaded) return;
            float dt = Time.unscaledDeltaTime;
            ViewRange(dt);
            if (msgT > 0f) msgT -= dt;
            if (bigT > 0f) bigT -= dt;
            if (state == GameState.Dead || state == GameState.Busted)
            {
                downT -= dt;
                if (downT <= 0f) Respawn(respawnAt, "");
                return;
            }
            if (state == GameState.Taxi) { TaxiTick(dt); return; }
            if (state != GameState.Playing) return;
            Basarim.Tick(this);
            if (Hud.phoneTap) { Hud.phonePage = 0; SetState(GameState.Phone); return; }
            if (Hud.menuTap) { Hud.menuPage = 0; Pause(true); return; }
            if (Hud.mapTap) { SetState(GameState.Map); return; }
            if (hasWaypoint && Util.FlatDist(PlayerPos, waypoint) < 15f) { hasWaypoint = false; Message("Hedefe vardın.", 1.5f); }
            if (inCar && car == null) { inCar = false; player.body.gameObject.SetActive(true); player.cc.enabled = true; }
            FallGuard(dt);

            // yakindaki araba
            nearScan -= dt;
            if (!inCar && nearScan <= 0f)
            {
                nearScan = 0.15f;
                nearCar = null; nearRemote = null;
                float best = 999f, bestR = 999f;
                Collider[] cs = Physics.OverlapSphere(player.transform.position + Vector3.up, 4.2f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                foreach (Collider c in cs)
                {
                    Rigidbody r = c.attachedRigidbody;
                    if (r == null) continue;
                    Vehicle v = r.GetComponent<Vehicle>();
                    if (v == null) continue;
                    float d = Vector3.Distance(v.transform.position, player.transform.position);
                    if (v.remote) { if (v.name.StartsWith("online_") && d < bestR) { bestR = d; nearRemote = v; } continue; }
                    if (d < best) { best = d; nearCar = v; }
                }
                // arkadasin arabasi daha yakinsa yolcu binilir (kendi arabasi yanda dursa bile)
                if (nearRemote != null && nearCar != null) { if (bestR <= best + 0.6f) nearCar = null; else nearRemote = null; }
            }
            if (inCar || Riding) { nearCar = null; nearRemote = null; }
            if (Riding && (Online.I == null || !Online.InRoom)) StopRide(null);
            if (Hud.enterTap)
            {
                if (inCar) ExitCar();
                else if (Riding) StopRide(null);
                else if (nearCar != null) EnterCar(nearCar);
                else if (nearRemote != null) StartRide(nearRemote);
            }
            if (inCar && car != null)
            {
                car.steer = Hud.steer;
                car.nitroIn = Hud.nitro;
                float fwd = car.ForwardSpeed;
                bool gasIn = Hud.gas || ((Ayarlar.autoGas || Ayarlar.oneHand) && !Hud.brake && state == GameState.Playing);
                if (gasIn)
                {
                    car.throttle = 1f; car.brake = 0f;
                    // surus yardimi: hizliyken keskin donuste gazi kes, gerekirse hafif fren
                    if (Ayarlar.assist && Mathf.Abs(Hud.steer) > 0.5f && !Hud.handbrake)
                    {
                        if (fwd > 30f) { car.throttle = 0f; car.brake = 0.35f; }
                        else if (fwd > 22f) car.throttle = 0.25f;
                    }
                }
                else if (Hud.brake)
                {
                    if (fwd > 1f) { car.throttle = 0f; car.brake = 1f; }
                    else { car.throttle = -1f; car.brake = 0f; }
                }
                else { car.throttle = 0f; car.brake = 0.02f; }
                car.handbrake = Hud.handbrake ? 1f : 0f;
                hornCd -= dt;
                if (Hud.horn && hornCd <= 0f)
                {
                    hornCd = 0.55f;
                    PlayHorn(car);
                    foreach (Pedestrian p in Pedestrian.All)
                        if (p != null && Vector3.Distance(p.transform.position, car.transform.position) < 14f) p.Flee(car.transform.position);
                }
                player.transform.position = car.transform.position;
            }
            // GPS
            Vector3? gt = null;
            bool gmis = false;
            bool gdir = false; string glab = ""; Color gcol = new Color(1f, 0.82f, 0.1f);
            if (Missions.I != null && Missions.I.hasTarget) { gt = Missions.I.target; gmis = true; gdir = Missions.I.gpsDirect; glab = Missions.I.gpsLabel; gcol = Missions.I.markerColor; }
            else if (hasWaypoint) { gt = waypoint; if (Util.FlatDist(waypoint, wpDirectPt) < 1f) { gdir = true; glab = wpLabel; } }
            Vector3 fw = inCar && car != null ? Util.Flat(car.transform.forward) : Util.Flat(player.transform.forward);
            Gps.Tick(PlayerPos, fw.sqrMagnitude > 0.01f ? fw.normalized : Vector3.forward, inCar && car != null && car.Speed > 3f, gt, gmis, gdir, glab, gcol);
            if (health < 100f && Time.time - lastHurt > 6f) health = Mathf.Min(100f, health + dt * 2f);
            saveT -= dt;
            if (saveT <= 0f) { saveT = 10f; SaveAll(); }
        }

        public void EnterCar(Vehicle v)
        {
            if (v == null) return;
            Vector3 vp = v.transform.position;
            TrafficAI ai = v.GetComponent<TrafficAI>();
            PoliceAI pai = v.GetComponent<PoliceAI>();
            if (ai != null || pai != null)
            {
                // surucuyu disari at
                Vector3 dp = v.transform.TransformPoint(new Vector3(-(v.width * 0.5f + 0.9f), 0.2f, 0.4f));
                int bx = Mathf.Clamp(Mathf.RoundToInt(vp.x / City.PITCH + (City.N - 1) / 2f), 0, City.N - 1);
                int bz = Mathf.Clamp(Mathf.RoundToInt(vp.z / City.PITCH + (City.N - 1) / 2f), 0, City.N - 1);
                Pedestrian d = Pedestrian.Spawn(rnd, bx, bz, 0, 0f);
                d.transform.position = new Vector3(dp.x, Mathf.Max(0f, dp.y), dp.z);
                d.Flee(vp);
                bool witness = v.isPolice;
                foreach (Pedestrian wp in Pedestrian.All) if (wp != null && !wp.knocked && Util.FlatDist(wp.transform.position, vp) < 20f) { witness = true; break; }
                foreach (PoliceAI pw in PoliceAI.All) if (pw != null && Util.FlatDist(pw.transform.position, vp) < 50f) { witness = true; break; }
                if (witness && !(Story.I != null && Story.I.active)) Wanted.I.Crime(v.isPolice ? 1.5f : 0.4f, vp);
                if (ai != null) Destroy(ai);
                if (pai != null) Destroy(pai);
                Message(v.isPolice ? "Polis aracını çaldın!" : "Arabayı çaldın!", 1.5f);
            }
            if (v.isPolice) v.SetSiren(false);
            Population.I.Release(v);
            car = v;
            inCar = true;
            v.isParked = false;
            bool kapali = v.def == null || (v.def.model != "p_motor" && v.def.model != "p_scooter" && v.def.model != "p_bisiklet");
            bool duran = v.Speed < 1f;
            v.SetPlayer(true);
            if (kapali) Sfx.Play(Sfx.Clip("kapi_kapa"), vp, 0.8f);
            if (duran && v.engineOn && v.health > 0f && MotorKimlik.Al(v.def) != null) Sfx.UI(Sfx.Clip("mars"), 0.45f);
            player.cc.enabled = false;
            player.body.gameObject.SetActive(false);
            rig.SnapBehind();
            Message(v.def.name, 1.6f);
        }

        // ---------------------------------------------------------------- online yolcu koltugu
        Vector3 rideLast;
        public void StartRide(Vehicle v)
        {
            if (v == null || inCar) return;
            rideCar = v;
            riding = true;
            rideId = Online.I != null ? Online.I.OwnerOfCar(v) : -1;
            player.cc.enabled = false;
            player.body.gameObject.SetActive(false);
            FollowRide();
            rig.SnapBehind();
            Message("Arkadaşının arabasına yolcu olarak bindin. İnmek için İN.", 2.5f);
            if (Online.I != null && Online.InRoom) Online.I.Say("Yanına bindim!");
        }

        /// <summary>Arabanin bir an yok oldugu durumda koltuk noktasini surucunun son konumunda tut.</summary>
        public void HoldRide(Vector3 p, float yaw)
        {
            rideLast = p + Vector3.up * 0.4f;
            player.transform.SetPositionAndRotation(rideLast, Quaternion.Euler(0f, yaw, 0f));
        }

        public void FollowRide()
        {
            if (rideCar == null) return;
            Transform t = rideCar.transform;
            rideLast = t.TransformPoint(new Vector3(rideCar.width * 0.22f, 0.35f, rideCar.body.center.z * 0.3f));
            player.transform.SetPositionAndRotation(rideLast, Quaternion.Euler(0f, t.eulerAngles.y, 0f));
        }

        public void StopRide(string why)
        {
            Vehicle v = rideCar;
            rideCar = null;
            if (!riding) return;
            riding = false; rideId = -1;
            Vector3 side = rideLast;
            float yaw = player.transform.eulerAngles.y;
            if (v != null)
            {
                side = v.transform.TransformPoint(new Vector3(v.width * 0.5f + 0.9f, 0.25f, 0.2f));
                if (Blocked(side)) side = v.transform.TransformPoint(new Vector3(-(v.width * 0.5f + 0.9f), 0.25f, 0.2f));
                yaw = v.transform.eulerAngles.y;
            }
            side.y = Mathf.Max(side.y, City.GroundHeight(side.x, side.z) + 0.3f);
            // karakter her durumda geri gelir (arabasi hata ile silinmis olsa bile)
            RaycastHit gh;
            if (Physics.Raycast(side + Vector3.up * 3f, Vector3.down, out gh, 40f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) side.y = gh.point.y + 0.2f;
            player.body.gameObject.SetActive(true);
            player.Teleport(side, yaw);
            player.cc.enabled = true;
            rig.SnapBehind();
            if (!string.IsNullOrEmpty(why)) Message(why, 2f);
        }

        public void ExitCar(bool force = false)
        {
            if (car == null) { inCar = false; return; }
            if (!force && car.Speed > 9f) { Message("Önce yavaşla!", 1f); return; }
            Vector3 side = car.transform.TransformPoint(new Vector3(-(car.width * 0.5f + 0.7f), 0.25f, 0.2f));
            if (Blocked(side)) side = car.transform.TransformPoint(new Vector3(car.width * 0.5f + 0.7f, 0.25f, 0.2f));
            if (Blocked(side)) side = car.transform.position + Vector3.up * (car.roofY + 0.3f);
            Vehicle v = car;
            v.SetPlayer(false);
            if (v.def == null || !v.def.model.StartsWith("p_") || v.def.mass > 1000f) Sfx.Play(Sfx.Clip("kapi_ac"), v.transform.position, 0.8f);
            lastCar = v;
            if (v.owned && !v.remote && v.def != null && Shops.Owned(v.def.model)) PlayerPrefs.SetString("ana_araba", v.def.model);   // ana araba
            car = null;
            inCar = false;
            player.body.gameObject.SetActive(true);
            player.Teleport(side, v.transform.eulerAngles.y);
        }

        static bool Blocked(Vector3 p)
        {
            return Physics.CheckCapsule(p + Vector3.up * 0.4f, p + Vector3.up * 1.6f, 0.3f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        }

        public void HurtPlayer(float dmg)
        {
            if (state != GameState.Playing) return;
            if (NoDamage) return;   // yarista olmezsin
            if (Ayarlar.GodHealth) return;
            if (armor > 0f)
            {
                float a = Mathf.Min(armor, dmg * 0.7f);
                armor -= a;
                dmg -= a;
            }
            health -= dmg;
            lastHurt = Time.time;
            if (health <= 0f) Wasted();
        }

        public void AddMoney(int a)
        {
            money = Mathf.Max(0, money + a);
            if (!loaded) return;
            PlayerPrefs.SetInt("para2", money);
            PlayerPrefs.Save();
        }

        // ---------------------------------------------------------------- telefon: taksi
        public float rideT, rideDur;
        Vector3 rideDest;
        public string rideName = "";
        bool rideMoved;

        /// <summary>Bedava taksi: ekran kararir, oyuncu hedefe birakilir. Hata varsa mesaji dondurur.</summary>
        public bool rideKeepCar;
        public string rideTitle = "TAKSİ YOLDA...";
        Quaternion rideRot = Quaternion.identity;

        /// <summary>Feribot: araba (ya da yaya) karsi iskeleye gecer.</summary>
        public string StartFerry(Vector3 dest, Vector3 faceDir, string name, int price)
        {
            if (state != GameState.Playing) return "Şimdi olmaz.";
            if (Wanted.I != null && Wanted.I.stars > 0) return "Polis seni arıyor, feribota binemezsin!";
            if (money < price) return Loc.T("Yetersiz Cenox!") + " (" + Util.Money(price) + ")";
            money -= price;
            rideDest = dest; rideName = name; rideDur = 7f; rideT = 0f; rideMoved = false;
            rideKeepCar = true; rideTitle = "FERİBOT YOLDA...";
            Basarim.Add("feribot", 1);
            rideRot = Quaternion.LookRotation(faceDir);
            SetState(GameState.Taxi);
            Sfx.UI(Sfx.pickup, 0.6f);
            return null;
        }

        public string StartTaxi(Vector3 dest, string name)
        {
            rideKeepCar = false; rideTitle = "TAKSİ YOLDA...";
            if (state != GameState.Phone && state != GameState.Playing) return "Şimdi olmaz.";
            if (Wanted.I != null && Wanted.I.stars > 0) return "Polis seni arıyor, taksi gelmez! Önce onları atlat.";
            if (Util.FlatDist(PlayerPos, dest) < 30f) return "Zaten oradasın.";
            // dukkan isaretine tam birakma: menu kendiliginden acilmasin, biraz onunde dursun
            if (Shops.I != null)
                foreach (Vector3 sp in Shops.I.pos)
                    if (Util.FlatDist(sp, dest) < 3f)
                    {
                        Vector3 toC = Util.Flat(-dest);
                        dest += (toC.sqrMagnitude > 1f ? toC.normalized : Vector3.right) * 6f;
                        break;
                    }
            RaycastHit h;
            if (Physics.Raycast(dest + Vector3.up * 4f, Vector3.down, out h, 12f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) dest.y = h.point.y + 0.3f;
            else dest.y = City.CURB + 0.4f;
            rideDest = dest;
            rideName = name;
            rideDur = Mathf.Clamp(Util.FlatDist(PlayerPos, dest) / 140f, 2f, 5f);
            rideT = 0f;
            rideMoved = false;
            SetState(GameState.Taxi);
            Sfx.UI(Sfx.pickup, 0.6f);
            return null;
        }

        void TaxiTick(float dt)
        {
            rideT += dt;
            if (!rideMoved && rideT >= rideDur * 0.5f)
            {
                rideMoved = true;
                if (rideKeepCar && inCar && car != null)
                {
                    car.Teleport(rideDest + Vector3.up * 0.5f, rideRot);
                    if (car.rb != null) { car.rb.velocity = Vector3.zero; car.rb.angularVelocity = Vector3.zero; }
                    rig.SnapBehind();
                    return;
                }
                if (rideKeepCar)
                {
                    player.Teleport(rideDest, rideRot.eulerAngles.y);
                    rig.SnapBehind();
                    return;
                }
                if (inCar && car != null) ExitCar(true);
                Vector3 look = Vector3.zero - rideDest;
                player.Teleport(rideDest, Mathf.Atan2(look.x, look.z) * Mathf.Rad2Deg);
                rig.SnapBehind();
            }
            if (rideT >= rideDur)
            {
                SetState(GameState.Playing);
                if (rideKeepCar) Message(Loc.T("Feribot vardı:") + " " + rideName, 3f);
                else Message("Taksi seni bıraktı: " + rideName + "\n(Ücretsiz)", 3.5f);
                rideKeepCar = false;
            }
        }

        void Wasted()
        {
            health = 0f;
            state = GameState.Dead;
            downT = 4f;
            Big("ÖLDÜN", new Color(0.9f, 0.15f, 0.12f), 4f);
            Sfx.UI(Sfx.wasted, 1f);
            int fee = Economy.PocketFee(money, 100);
            AddMoney(-fee);
            Message("Hastane masrafı: " + Util.Money(fee) + "\n(Bankadaki paran güvende.)", 4f);
            respawnAt = city.hospitalSpawn;
            Missions.I.OnPlayerDown();
            Story.I.OnPlayerDown();
            if (inCar) ExitCar(true);
        }

        public void Busted()
        {
            if (state != GameState.Playing) return;
            state = GameState.Busted;
            downT = 4f;
            Big("YAKALANDIN", new Color(0.35f, 0.55f, 1f), 4f);
            Sfx.UI(Sfx.fail, 1f);
            int fee = Economy.PocketFee(money, 250);
            AddMoney(-fee);
            Message("Ceza: " + Util.Money(fee) + "\n(Bankadaki paran güvende.)", 4f);
            respawnAt = city.policeSpawn;
            Missions.I.OnPlayerDown();
            Story.I.OnPlayerDown();
            if (hasGun && ammo > 0) { ammo = 0; Message("Ceza: " + Util.Money(fee) + "\nSilahına el konuldu, mermilerin gitti.", 4f); }
            if (inCar) ExitCar(true);
        }

        /// <summary>Yaris ve yaris benzeri etkinliklerde arabana hasar islemez, patlamazsin (pist, dag, online yaris, drift kapismasi).</summary>
        public bool NoDamage
        {
            get
            {
                if (Race.I != null && Race.I.Active) return true;
                if (Online.InRoom && Online.I != null && Online.I.partyKind == Online.PartyDrift) return true;
                return false;
            }
        }

        float fallT;
        /// <summary>Dunyadan dusme / arazinin altina gecme / harita disina cikma: en yakin yola geri getir.</summary>
        void FallGuard(float dt)
        {
            if (Riding || city == null || Galerici.Active || HaritaYap.Active) return;
            Vector3 p = PlayerPos;
            float gh = City.GroundHeight(p.x, p.z);
            bool outside = !City.InWorld(p);
            bool under = p.y < gh - 4f || p.y < -6f;
            if (outside || under) fallT += dt; else fallT = 0f;
            if (fallT > 0.25f) { fallT = 0f; Rescue("Dünyadan düştün! Seni en yakın yola getirdim."); }
        }

        /// <summary>Oyuncuyu (arabasiyla birlikte) en yakin yola isinlar.</summary>
        public void Rescue(string m)
        {
            Vector3 p = PlayerPos;
            float lim = City.WORLD - 40f;
            p.x = Mathf.Clamp(p.x, City.WORLD_W + 40f, City.WORLD_E - 40f); p.z = Mathf.Clamp(p.z, -lim, lim);
            Vector3 pos, dir; float hw;
            if (!Roads.Nearest(p, 6000f, out pos, out dir, out hw, true)) { pos = city.hospitalSpawn; dir = Vector3.forward; hw = 0f; }
            Vector3 right = new Vector3(dir.z, 0f, -dir.x);
            pos += right * (hw * 0.5f);
            pos.y = Roads.GroundAt(pos);
            if (inCar && car != null)
            {
                car.Teleport(pos + Vector3.up * 0.7f, Quaternion.LookRotation(dir));
                if (car.rb != null) { car.rb.velocity = Vector3.zero; car.rb.angularVelocity = Vector3.zero; }
            }
            else player.Teleport(pos + Vector3.up * 0.3f, Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg);
            if (rig != null) rig.SnapBehind();
            if (!string.IsNullOrEmpty(m)) Message(m, 2.5f);
        }

        public void Respawn(Vector3 at, string m)
        {
            if (inCar) ExitCar(true);
            state = GameState.Playing;
            health = 100f;
            Wanted.I.Clear();
            Population.I.ClearAll();
            player.Teleport(at, 180f);
            rig.SnapBehind();
            if (!string.IsNullOrEmpty(m)) Message(m, 2f);
        }

        public void Pause(bool p)
        {
            if (p && state != GameState.Playing) return;
            if (!p && state != GameState.Paused) return;
            SetState(p ? GameState.Paused : GameState.Playing);
        }

        public void SetState(GameState s)
        {
            state = s;
            bool frozen = s == GameState.Paused || s == GameState.Shop || s == GameState.Map || s == GameState.Phone || s == GameState.Photo
                || (s == GameState.Replay && !Online.InRoom);   // online'da dunya durmaz: oyuncu yerinde bekler, korunur
            Time.timeScale = frozen ? 0f : 1f;
            AudioListener.pause = s == GameState.Paused;
        }

        bool loaded;

        /// <summary>Kayit: yukleme bitmeden yazmaz (acilista odak/duraklatma olayi parayi 0'a ezmesin).</summary>
        public void SaveAll()
        {
            if (!loaded) return;
            PlayerPrefs.SetInt("para2", money);
            SaveGear();
            PlayerPrefs.Save();
        }

        public void SaveGear()
        {
            if (!loaded) return;
            PlayerPrefs.SetInt("silah", hasGun ? 1 : 0);
            PlayerPrefs.SetInt("mermi", ammo);
            PlayerPrefs.SetFloat("zirh", armor);
            PlayerPrefs.Save();
        }

        public void StuntLanded(float air, bool clean)
        {
            if (!clean) { Message("Kötü iniş!", 1.2f); return; }
            int r = Mathf.RoundToInt(air * 220f / 10f) * 10;
            AddMoney(r);
            Big("DUBLÖR ATLAYIŞI!\n+" + Util.Money(r), new Color(1f, 0.85f, 0.25f), 2f);
            Sfx.UI(Sfx.cash, 0.7f);
        }

        public void DriftDone(float score)
        {
            Basarim.Max("drift", score * 10f);
            if (Bolumler.I != null) Bolumler.I.OnDrift(score);
            int r = Mathf.RoundToInt(score * 1.2f / 10f) * 10;
            if (r <= 0) return;
            AddMoney(r);
            Message("DRİFT! +" + Util.Money(r), 1.6f);
            Sfx.UI(Sfx.cash, 0.5f);
            if (Story.I != null) Story.I.OnDrift(score);
            if (Online.I != null) Online.I.OnDrift(score);
            if (YeniMekanik.I != null) YeniMekanik.I.OnDrift(score);
        }

        public void Message(string m, float t)
        {
            msg = m;
            msgT = t;
        }

        public void Big(string t, Color c, float dur)
        {
            bigText = t;
            bigColor = c;
            bigT = dur;
        }

        void OnApplicationPause(bool paused)
        {
            if (paused) { SaveAll(); }
            if (paused && state == GameState.Playing) Pause(true);
        }

        void OnApplicationQuit()
        {
            SaveAll();
        }

        void OnApplicationFocus(bool focus)
        {
            if (!focus) { SaveAll(); }
        }
    }
}
