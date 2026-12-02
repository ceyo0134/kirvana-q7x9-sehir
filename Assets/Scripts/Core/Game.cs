using UnityEngine;
using UnityEngine.Rendering.PostProcessing;
using UnityEngine.Rendering;

namespace Kirvana
{
    public enum GameState { Playing, Dead, Busted, Paused, Shop, Map, Cutscene }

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
        public bool inCar;
        public GameState state = GameState.Playing;
        public int money, peopleHit, missionsDone;
        public float health = 100f, armor;
        public bool hasGun;
        public int ammo;
        public bool hasWaypoint;
        public Vector3 waypoint;
        float bonusMsgT;
        public string msg = "", bigText = "";
        public float msgT, bigT;
        public Color bigColor = Color.white;
        Light sun;
        ReflectionProbe probe;
        PostProcessLayer ppLayer;
        AmbientOcclusion ppAO;
        Bloom ppBloom;
        public const int CarLayer = 9;
        float downT, lastHurt, hornCd, nearScan, saveT;
        Vector3 respawnAt;
        int nativeW, nativeH;

        public Vector3 PlayerPos { get { return inCar && car != null ? car.transform.position : player.transform.position; } }
        public Vector3 PlayerVel { get { return inCar && car != null ? car.rb.velocity : (player != null && player.cc != null ? player.cc.velocity : Vector3.zero); } }

        void Awake()
        {
            I = this;
        }

        void Start()
        {
            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 0;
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
            }
            cam.nearClipPlane = 0.25f;
            cam.farClipPlane = 430f;
            cam.allowHDR = true;
            cam.allowMSAA = false;
            cam.fieldOfView = 60f;

            SetupEnvironment();
            city = new GameObject("Sehir").AddComponent<City>();
            city.Build(20261202);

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
            TourBot.TryStart(gameObject);

            Vehicle first = CarLib.Spawn(CarLib.Starter, new Vector3(City.BC(3) + 4f, City.CURB + 0.35f, City.BC(3) - 22.5f), 180f);
            first.isParked = true;
            first.handbrake = 1f;
            first.brake = 1f;
            first.health = 650f;
            Population.I.Release(first);

            money = PlayerPrefs.GetInt("para2", 500);
            hasGun = PlayerPrefs.GetInt("silah", 0) == 1;
            ammo = PlayerPrefs.GetInt("mermi", 0);
            armor = PlayerPrefs.GetFloat("zirh", 0f);
            ApplyQuality(PlayerPrefs.GetInt("kalite", 1));
            rig.SnapBehind();
            Population.I.Warm();
            if (probe != null) probe.RenderProbe();
            if (Story.I.progress == 0) Message("Ceyo City'ye hoş geldin!\nHaritadaki B işaretine git: eski dostun Baran seni bekliyor.", 7f);
            else Message("Ceyo City'ye tekrar hoş geldin!", 3f);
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
            if (RenderSettings.skybox != null)
            {
                RenderSettings.ambientMode = AmbientMode.Skybox;
                RenderSettings.ambientIntensity = 1.05f;
            }
            else
            {
                RenderSettings.ambientMode = AmbientMode.Trilight;
                RenderSettings.ambientSkyColor = new Color(0.62f, 0.7f, 0.82f);
                RenderSettings.ambientEquatorColor = new Color(0.55f, 0.56f, 0.58f);
                RenderSettings.ambientGroundColor = new Color(0.3f, 0.29f, 0.27f);
            }
            RenderSettings.reflectionIntensity = 1f;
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
            probe.cullingMask = ~(1 << CarLayer);
            probe.shadowDistance = 60f;
        }

        public void ApplyQuality(int q)
        {
            Population pop = Population.I;
            ApplyFx(q);
            if (q == 0)
            {
                QualitySettings.shadows = ShadowQuality.Disable;
                QualitySettings.antiAliasing = 0;
                if (sun != null) sun.shadows = LightShadows.None;
                if (pop != null) { pop.trafficTarget = 12; pop.pedTarget = 18; }
                cam.farClipPlane = 320f;
                RenderSettings.fogStartDistance = 90f;
                RenderSettings.fogEndDistance = 310f;
                SetRes(0.7f);
            }
            else if (q == 1)
            {
                QualitySettings.shadows = ShadowQuality.All;
                QualitySettings.shadowDistance = 60f;
                QualitySettings.shadowCascades = 1;
                QualitySettings.shadowResolution = ShadowResolution.High;
                QualitySettings.antiAliasing = 0;
                if (sun != null) sun.shadows = LightShadows.Soft;
                if (pop != null) { pop.trafficTarget = 20; pop.pedTarget = 30; }
                cam.farClipPlane = 430f;
                RenderSettings.fogStartDistance = 150f;
                RenderSettings.fogEndDistance = 420f;
                SetRes(0.85f);
            }
            else
            {
                QualitySettings.shadows = ShadowQuality.All;
                QualitySettings.shadowDistance = 95f;
                QualitySettings.shadowCascades = 2;
                QualitySettings.shadowResolution = ShadowResolution.VeryHigh;
                QualitySettings.antiAliasing = 0;
                if (sun != null) sun.shadows = LightShadows.Soft;
                if (pop != null) { pop.trafficTarget = 26; pop.pedTarget = 40; }
                cam.farClipPlane = 430f;
                RenderSettings.fogStartDistance = 160f;
                RenderSettings.fogEndDistance = 430f;
                SetRes(1f);
            }
        }

        /// <summary>Goruntu efektleri: parlama (bloom), ACES renk, golge (AO), kameraya bagli canli yansima.</summary>
        void ApplyFx(int q)
        {
            QualitySettings.anisotropicFiltering = q >= 1 ? AnisotropicFiltering.ForceEnable : AnisotropicFiltering.Disable;
            QualitySettings.lodBias = q == 2 ? 2f : 1.2f;
            if (ppLayer != null) ppLayer.enabled = q >= 1;
            if (cam != null) cam.allowHDR = q >= 1;
            if (ppAO != null) ppAO.enabled.value = q >= 2;
            if (ppBloom != null) ppBloom.fastMode.value = q < 2;
            if (probe != null)
            {
                if (q == 0)
                {
                    probe.refreshMode = ReflectionProbeRefreshMode.ViaScripting;
                    probe.resolution = 64;
                }
                else
                {
                    probe.refreshMode = ReflectionProbeRefreshMode.EveryFrame;
                    probe.timeSlicingMode = q == 2 ? ReflectionProbeTimeSlicingMode.AllFacesAtOnce : ReflectionProbeTimeSlicingMode.IndividualFaces;
                    probe.resolution = q == 2 ? 256 : 128;
                    probe.farClipPlane = q == 2 ? 300f : 200f;
                }
                probe.RenderProbe();
            }
        }

        void LateUpdate()
        {
            // yansima probu kamerayla gezer: arabalar ve camlar etraftaki binalari yansitir
            if (probe != null && cam != null && probe.refreshMode == ReflectionProbeRefreshMode.EveryFrame)
            {
                Vector3 c = PlayerPos;
                probe.transform.position = new Vector3(c.x, Mathf.Max(2.5f, c.y + 2.5f), c.z);
            }
        }

        void SetRes(float s)
        {
            if (!Application.isMobilePlatform || nativeW <= 0) return;
            int w = Mathf.RoundToInt(nativeW * s), h = Mathf.RoundToInt(nativeH * s);
            if (Screen.width != w) Screen.SetResolution(w, h, true);
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (msgT > 0f) msgT -= dt;
            if (bigT > 0f) bigT -= dt;
            if (state == GameState.Dead || state == GameState.Busted)
            {
                downT -= dt;
                if (downT <= 0f) Respawn(respawnAt, "");
                return;
            }
            if (state != GameState.Playing) return;
            if (Hud.menuTap) { Pause(true); return; }
            if (Hud.mapTap) { SetState(GameState.Map); return; }
            if (hasWaypoint && Util.FlatDist(PlayerPos, waypoint) < 15f) { hasWaypoint = false; Message("Hedefe vardın.", 1.5f); }
            if (inCar && car == null) { inCar = false; player.body.gameObject.SetActive(true); player.cc.enabled = true; }

            // yakindaki araba
            nearScan -= dt;
            if (!inCar && nearScan <= 0f)
            {
                nearScan = 0.15f;
                nearCar = null;
                float best = 999f;
                Collider[] cs = Physics.OverlapSphere(player.transform.position + Vector3.up, 4.2f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                foreach (Collider c in cs)
                {
                    Rigidbody r = c.attachedRigidbody;
                    if (r == null) continue;
                    Vehicle v = r.GetComponent<Vehicle>();
                    if (v == null) continue;
                    float d = Vector3.Distance(v.transform.position, player.transform.position);
                    if (d < best) { best = d; nearCar = v; }
                }
            }
            if (inCar) nearCar = null;
            if (Hud.enterTap)
            {
                if (inCar) ExitCar();
                else if (nearCar != null) EnterCar(nearCar);
            }
            if (inCar && car != null)
            {
                car.steer = Hud.steer;
                car.nitroIn = Hud.nitro;
                float fwd = car.ForwardSpeed;
                if (Hud.gas) { car.throttle = 1f; car.brake = 0f; }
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
                    Sfx.Play(Sfx.horn, car.transform.position, 0.9f);
                    foreach (Pedestrian p in Pedestrian.All)
                        if (p != null && Vector3.Distance(p.transform.position, car.transform.position) < 14f) p.Flee(car.transform.position);
                }
                player.transform.position = car.transform.position;
            }
            // GPS
            Vector3? gt = null;
            bool gmis = false;
            if (Missions.I != null && Missions.I.hasTarget) { gt = Missions.I.target; gmis = true; }
            else if (hasWaypoint) gt = waypoint;
            Vector3 fw = inCar && car != null ? Util.Flat(car.transform.forward) : Util.Flat(player.transform.forward);
            Gps.Tick(PlayerPos, fw.sqrMagnitude > 0.01f ? fw.normalized : Vector3.forward, inCar && car != null && car.Speed > 3f, gt, gmis);
            if (health < 100f && Time.time - lastHurt > 6f) health = Mathf.Min(100f, health + dt * 2f);
            saveT -= dt;
            if (saveT <= 0f) { saveT = 10f; PlayerPrefs.SetInt("para2", money); SaveGear(); }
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
                Wanted.I.Crime(v.isPolice ? 1.5f : 0.5f, vp);
                if (ai != null) Destroy(ai);
                if (pai != null) Destroy(pai);
                Message(v.isPolice ? "Polis aracını çaldın!" : "Arabayı çaldın!", 1.5f);
            }
            if (v.isPolice) v.SetSiren(false);
            Population.I.Release(v);
            car = v;
            inCar = true;
            v.isParked = false;
            v.SetPlayer(true);
            player.cc.enabled = false;
            player.body.gameObject.SetActive(false);
            rig.SnapBehind();
            Message(v.def.name, 1.6f);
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
            PlayerPrefs.SetInt("para2", money);
        }

        void Wasted()
        {
            health = 0f;
            state = GameState.Dead;
            downT = 4f;
            Big("ÖLDÜN", new Color(0.9f, 0.15f, 0.12f), 4f);
            Sfx.UI(Sfx.wasted, 1f);
            int fee = Mathf.Min(money, 100);
            AddMoney(-fee);
            Message("Hastane masrafı: " + Util.Money(fee), 4f);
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
            int fee = Mathf.Min(money, 250);
            AddMoney(-fee);
            Message("Ceza: " + Util.Money(fee), 4f);
            respawnAt = city.policeSpawn;
            Missions.I.OnPlayerDown();
            Story.I.OnPlayerDown();
            if (hasGun && ammo > 0) { ammo = 0; Message("Ceza: " + Util.Money(fee) + "\nSilahına el konuldu, mermilerin gitti.", 4f); }
            if (inCar) ExitCar(true);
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
            bool frozen = s == GameState.Paused || s == GameState.Shop || s == GameState.Map;
            Time.timeScale = frozen ? 0f : 1f;
            AudioListener.pause = s == GameState.Paused;
        }

        public void SaveGear()
        {
            PlayerPrefs.SetInt("silah", hasGun ? 1 : 0);
            PlayerPrefs.SetInt("mermi", ammo);
            PlayerPrefs.SetFloat("zirh", armor);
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
            int r = Mathf.RoundToInt(score * 1.2f / 10f) * 10;
            if (r <= 0) return;
            AddMoney(r);
            Message("DRİFT! +" + Util.Money(r), 1.6f);
            Sfx.UI(Sfx.cash, 0.5f);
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
            if (paused) { PlayerPrefs.SetInt("para2", money); SaveGear(); PlayerPrefs.Save(); }
            if (paused && state == GameState.Playing) Pause(true);
        }
    }
}
