using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace CeyoRush
{
    // Oyunun merkezi: dunya kurulumu, yaris akisi, siralama, carpismalar, tum sistemlerin guncelleme sirasi.
    public class Game : MonoBehaviour
    {
        public static Game I;
        public enum State { Menu, Countdown, Race, Finished, Results }
        public State state = State.Menu;
        public bool paused;

        public Track track;
        public CityBuilder city;
        public Combat combat;
        public readonly FanRun fanRun = new FanRun();
        public readonly EventMode ev = new EventMode();
        public bool eventSuccess = true;
        public readonly FanDemands demands = new FanDemands();
        public Music music;
        // yonetici paneli
        public bool autopilot, aiFrozen;
        public int adminSpeed;
        public void SetAutopilot(bool on)
        {
            autopilot = on;
            if (player == null) return;
            player.ai = on ? new AIDriver(player, Personality.Dengeli, 0.97f) : null;
            if (!on) { player.throttle = 0; player.steer = 0; player.handbrake = false; }
        }
        public void ApplyTimeScale()
        {
            float sc = new[] { 1f, 0.5f, 0.25f, 0.1f }[Mathf.Clamp(adminSpeed, 0, 3)];
            Time.timeScale = paused ? 0f : sc;
            Time.fixedDeltaTime = (1f / 60f) * sc;   // yavas cekimde de akici fizik
        }
        public readonly Score score = new Score();
        public HUD hud;
        public ChaseCamera cam;
        public PostFX post;
        public readonly PlayerInput input = new PlayerInput();
        public readonly List<Car> cars = new List<Car>();
        public readonly List<Car> standings = new List<Car>();
        public Car player;

        public static int TotalLaps = 3;
        public RaceConfig cfg = new RaceConfig();
        public Car bossCar;
        public Career.Result careerResult;
        int loadedTrack = -1; bool loadedReverse; int loadedTime = -1;
        public int timeMode;   // 0 piste gore, 1 gunduz, 2 gece
        ParticleSystem rain;
        public const int CarCount = 6;   // sen + 5 rakip
        public float raceTime;
        public float countdown;
        public readonly AdFilm adFilm = new AdFilm();
        public float resultsTimer;
        public int selectedModel;
        public int selectedColor;
        // grafik kalitesi: 0 DUSUK, 1 ORTA, 2 YUKSEK, 3 ULTRA
        public int quality = 2;
        public bool autoQ = true;      // FPS dusukse grafigi kendiliginden dusurur (elle secince kapanir)
        float aqT, aqAcc, aqCool; int aqN;
        public static readonly string[] QualityNames = { "DÜŞÜK", "ORTA", "YÜKSEK", "ULTRA" };
        public bool highQuality { get { return quality >= 2; } }
        int nativeW, nativeH;
        public bool blurOn = true;
        public float wrongWayTimer;
        int lastBeep;
        bool throttleEarly;
        float throttleHeld;
        int[] prevIdx = new int[CarCount];
        int finishCount;

        Transform world, carRoot;
        Light sun;
        ReflectionProbe probe; float probeT;

        public static readonly string[] AINames =
        {
            "KARA ŞİMŞEK", "VOLKAN", "RAVEN", "NOVA", "BORA", "TAYFUN", "ZEYNA", "BLAZE", "KOBRA", "ATLAS",
            "MİRA", "ORKUN", "VEGA", "RÜZGAR", "TİTAN", "SERA", "DORUK", "JETT", "LALE"
        };

        public static readonly Color[] PlayerColors =
        {
            new Color(0.55f, 0.18f, 0.62f), new Color(0.08f, 0.32f, 0.85f), new Color(0.85f, 0.1f, 0.12f),
            new Color(0.95f, 0.55f, 0.05f), new Color(0.85f, 0.85f, 0.88f), new Color(0.1f, 0.1f, 0.12f)
        };
        public static readonly string[] PlayerColorNames = { "GECE MORU", "OKYANUS", "KIZIL", "TURUNCU", "BEYAZ", "SİYAH" };

        static readonly Color[] AIColors =
        {
            new Color(0.9f, 0.85f, 0.1f), new Color(0.1f, 0.7f, 0.3f), new Color(0.95f, 0.3f, 0.05f), new Color(0.2f, 0.25f, 0.3f),
            new Color(0.9f, 0.9f, 0.92f), new Color(0.75f, 0.05f, 0.1f), new Color(0.05f, 0.45f, 0.8f), new Color(0.4f, 0.1f, 0.5f),
            new Color(0.95f, 0.45f, 0.65f), new Color(0.1f, 0.6f, 0.65f), new Color(0.55f, 0.55f, 0.58f), new Color(0.05f, 0.05f, 0.06f),
            new Color(0.6f, 0.85f, 0.15f), new Color(0.85f, 0.6f, 0.25f), new Color(0.2f, 0.15f, 0.6f), new Color(0.7f, 0.2f, 0.25f),
            new Color(0.3f, 0.75f, 0.95f), new Color(0.98f, 0.75f, 0.2f), new Color(0.35f, 0.4f, 0.2f)
        };

        void Awake()
        {
            I = this;
            SaveBackup.RestoreIfEmpty();
            Application.targetFrameRate = 60;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            nativeW = Screen.width; nativeH = Screen.height;
            // ilk acilis: cihaza gore (guclu telefon YUKSEK, digerleri ORTA); sonra oyun kendi kendine dusurur
            int defQ = (SystemInfo.systemMemorySize >= 7000 && SystemInfo.processorCount >= 8) ? 2 : 1;
            quality = Mathf.Clamp(PlayerPrefs.GetInt("gq", defQ), 0, 3);
            autoQ = PlayerPrefs.GetInt("autoq", 1) == 1;
            timeMode = Mathf.Clamp(PlayerPrefs.GetInt("tod", 0), 0, 2);
            blurOn = PlayerPrefs.GetInt("blur", 1) == 1;
            selectedModel = Mathf.Clamp(PlayerPrefs.GetInt("model", 0), 0, CarModel.All.Length - 1);
            selectedColor = PlayerPrefs.GetInt("color", 0);
            Sfx.master = PlayerPrefs.GetFloat("vol", 1f);

            Res.Init();
            world = new GameObject("Dunya").transform;
            carRoot = new GameObject("Araclar").transform;
            SetupLighting();
            Car.InitPhysics();
            Career.Load();
            FX.Init(transform);
            Sfx.Init(transform);
            music = Music.Create(transform);
            music.Play(false);
            LoadTrack(Mathf.Clamp(PlayerPrefs.GetInt("track", 0), 0, TrackDef.All.Length - 1), false);

            var camGo = new GameObject("Kamera");
            cam = camGo.AddComponent<ChaseCamera>();
            cam.Init();
            post = camGo.AddComponent<PostFX>();
            camGo.transform.position = track.P[0] + Vector3.up * 8f;
            hud = gameObject.AddComponent<HUD>();
            MakeRain(camGo.transform);
            ApplyTheme(track.def.theme);
            ApplyQuality();
        }

        // Pisti (ve cevresini) yeniden kurar. Ayni pist zaten yukluyse bir sey yapmaz.
        public void LoadTrack(int id, bool reverse)
        {
            if (id == loadedTrack && reverse == loadedReverse && timeMode == loadedTime && track != null) return;
            foreach (var c in cars) if (c != null) Destroy(c.gameObject);
            cars.Clear(); standings.Clear(); player = null; bossCar = null;
            for (int i = world.childCount - 1; i >= 0; i--)
            {
                var ch = world.GetChild(i).gameObject;
                ch.SetActive(false);
                Destroy(ch);
            }
            FX.ClearAll();
            track = new Track(TrackDef.All[id].WithTheme(TrackDef.All[id].theme.ForTime(timeMode)), reverse);
            track.BuildMeshes(world);
            track.BuildColliders(world);
            city = new CityBuilder(track, world);
            city.Build();
            combat = new Combat(track, world);
            loadedTrack = id; loadedReverse = reverse; loadedTime = timeMode;
            PlayerPrefs.SetInt("tod", timeMode);
            PlayerPrefs.SetInt("track", id);
            if (probe != null)
            {
                Vector3 c = Vector3.zero;
                for (int i = 0; i < track.N; i += 10) c += track.P[i];
                c /= Mathf.Max(1, (track.N + 9) / 10);
                probe.transform.position = c + Vector3.up * 30f;
            }
            curTrackId = id;
            if (hud != null) { hud.OnTrackChanged(); ApplyTheme(track.def.theme); }
        }

        int curTrackId;
        // Gercek HDRI gokyuzu fotograflari (Poly Haven, CC0): pist x {gunduz, gece}
        static readonly string[][] Panos =
        {
            new[] { "wide_street_01", "rooftop_night" },                    // Merkez
            new[] { "small_harbour_sunset", "shanghai_bund" },              // Liman
            new[] { "overcast_industrial_courtyard", "cobblestone_street_night" }, // Sanayi
            new[] { "the_sky_is_on_fire", "blue_lagoon_night" },            // Sahil
            new[] { "derelict_highway_midday", "narrow_moonlit_road" },     // Otoban
            new[] { "rooftop_night", "rooftop_night" },                    // Osaka
            new[] { "wide_street_01", "rooftop_night" },                    // Los Angeles
            new[] { "the_sky_is_on_fire", "blue_lagoon_night" },            // San Francisco
            new[] { "wide_street_01", "shanghai_bund" },                    // Tokyo
            new[] { "derelict_highway_midday", "rooftop_night" },           // Barselona
            new[] { "overcast_industrial_courtyard", "cobblestone_street_night" }, // Brighton
            new[] { "overcast_industrial_courtyard", "cobblestone_street_night" }, // Londra
        };
        readonly Dictionary<string, Material> panoMats = new Dictionary<string, Material>();

        void ApplyPano(Theme t)
        {
            if (Res.PanoSh == null || !Res.PanoSh.isSupported) return;
            if (curTrackId < 0 || curTrackId >= Panos.Length) return;
            string name = Panos[curTrackId][t.night ? 1 : 0];
            Material m;
            if (!panoMats.TryGetValue(name, out m))
            {
                var tex = Resources.Load<Texture2D>("Sky/" + name);
                if (tex == null) { panoMats[name] = null; return; }
                tex.wrapModeU = TextureWrapMode.Repeat; tex.wrapModeV = TextureWrapMode.Clamp;
                m = new Material(Res.PanoSh);
                m.SetTexture("_Tex", tex);
                panoMats[name] = m;
            }
            if (m == null) return;
            m.SetFloat("_Exposure", t.night ? 1.0f : 1.05f);
            m.SetFloat("_Rotation", curTrackId * 0.13f);
            RenderSettings.skybox = m;
        }

        void ApplyTheme(Theme t)
        {
            var sky = RenderSettings.skybox;
            if (sky != null && Res.SkySh != null && Res.SkySh.name == "Ceyo/Sky")
            {
                sky.SetColor("_Top", t.skyTop);
                sky.SetColor("_Horizon", t.skyHorizon);
                sky.SetColor("_Bottom", t.skyBottom);
                sky.SetColor("_Cloud", t.cloud);
                sky.SetColor("_CloudLit", t.cloudLit);
                sky.SetVector("_SunDir", new Vector4(t.sunDir.x, t.sunDir.y, t.sunDir.z, 0).normalized);
            }
            RenderSettings.ambientSkyColor = t.ambSky;
            RenderSettings.ambientEquatorColor = t.ambEq;
            RenderSettings.ambientGroundColor = t.ambGround;
            RenderSettings.fogColor = t.fog;
            RenderSettings.fogDensity = t.fogDensity;
            RenderSettings.reflectionIntensity = t.night ? 1f : 0.85f;
            sun.color = t.sunColor;
            sun.intensity = t.sunIntensity;
            sun.transform.rotation = Quaternion.Euler(t.sunEuler);
            sun.shadowStrength = t.night ? 0.45f : 0.75f;
            if (post != null) { post.bloomInt = 0.9f * t.bloom; post.tint = t.grade; }
            if (rain != null)
            {
                var em = rain.emission;
                em.enabled = t.rain;
                if (!t.rain) rain.Clear();
                else rain.Play();
            }
            ApplyPano(t);
            if (probe != null && Time.frameCount > 1) probe.RenderProbe();
        }

        void MakeRain(Transform camT)
        {
            var go = new GameObject("Yagmur");
            go.transform.SetParent(camT, false);
            go.transform.localPosition = new Vector3(0, 10f, 14f);
            rain = go.AddComponent<ParticleSystem>();
            rain.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = rain.main;
            main.loop = true;
            main.startLifetime = 0.9f;
            main.startSpeed = 0f;
            main.startSize = 0.05f;
            main.maxParticles = 1500;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startColor = new Color(0.7f, 0.8f, 0.95f, 0.35f);
            var em = rain.emission;
            em.rateOverTime = 900f;
            var sh = rain.shape;
            sh.shapeType = ParticleSystemShapeType.Box;
            sh.scale = new Vector3(44f, 1f, 44f);
            var vel = rain.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(-1.5f);
            vel.y = new ParticleSystem.MinMaxCurve(-24f);
            vel.z = new ParticleSystem.MinMaxCurve(0f);
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Stretch;
            r.velocityScale = 0.05f;
            r.lengthScale = 2f;
            r.sharedMaterial = Res.Add(new Color(0.75f, 0.85f, 1f, 0.5f), Res.Glow);
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
        }

        void Start()
        {
            if (probe != null) probe.RenderProbe();
            if (AdFilm.Requested()) StartCoroutine(adFilm.Record());
        }

        void SetupLighting()
        {
            var sky = new Material(Res.SkySh);
            if (Res.SkySh != null && Res.SkySh.name == "Ceyo/Sky")
            {
                sky.SetColor("_Top", new Color(0.06f, 0.13f, 0.2f));
                sky.SetColor("_Horizon", new Color(0.36f, 0.5f, 0.58f));
                sky.SetColor("_Bottom", new Color(0.08f, 0.1f, 0.12f));
                sky.SetColor("_Cloud", new Color(0.1f, 0.17f, 0.23f));
                sky.SetColor("_CloudLit", new Color(0.5f, 0.66f, 0.76f));
                sky.SetVector("_SunDir", new Vector4(-0.35f, 0.22f, 0.9f, 0));
            }
            RenderSettings.skybox = sky;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.36f, 0.45f, 0.55f);
            RenderSettings.ambientEquatorColor = new Color(0.28f, 0.31f, 0.34f);
            RenderSettings.ambientGroundColor = new Color(0.12f, 0.12f, 0.13f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogDensity = 0.0024f;
            RenderSettings.fogColor = new Color(0.3f, 0.4f, 0.47f);
            RenderSettings.reflectionIntensity = 0.9f;

            var sg = new GameObject("Gunes");
            sun = sg.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(0.78f, 0.86f, 1f);
            sun.intensity = 0.95f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.75f;
            sun.shadowBias = 0.06f;
            sg.transform.rotation = Quaternion.Euler(32f, 160f, 0f);
            RenderSettings.sun = sun;

            var pg = new GameObject("YansimaProbu");
            pg.transform.position = new Vector3(0, 30, 0);
            probe = pg.AddComponent<ReflectionProbe>();
            probe.mode = ReflectionProbeMode.Realtime;
            probe.refreshMode = ReflectionProbeRefreshMode.ViaScripting;
            probe.timeSlicingMode = ReflectionProbeTimeSlicingMode.AllFacesAtOnce;
            probe.size = new Vector3(3000, 600, 3000);
            probe.resolution = 128;
            probe.farClipPlane = 1500;
            probe.intensity = 1f;
        }

        // FPS 34'un altinda kalirsa grafik bir kademe duser (en fazla 8 sn'de bir); yukselmez.
        void AutoQuality(float dt)
        {
            if (!autoQ || quality <= 0 || state != State.Race || paused || player == null || raceTime < 5f) { aqAcc = 0; aqN = 0; aqT = 0; return; }
            aqCool -= dt;
            aqAcc += dt; aqN++; aqT += dt;
            if (aqT < 5f) return;
            float fps = aqN / Mathf.Max(0.01f, aqAcc);
            aqAcc = 0; aqN = 0; aqT = 0;
            if (fps < 34f && aqCool <= 0f)
            {
                quality--;
                aqCool = 8f;
                ApplyQuality();
                if (hud != null) hud.Feed("Grafik otomatik düşürüldü: " + QualityNames[quality] + "  (" + Mathf.RoundToInt(fps) + " FPS)", new Color(1f, 0.8f, 0.3f));
            }
        }

        public void ApplyQuality()
        {
            int q = quality;
            QualitySettings.vSyncCount = 0;
            //                                   DUSUK                     ORTA                       YUKSEK                     ULTRA
            QualitySettings.shadows          = q == 0 ? ShadowQuality.HardOnly : ShadowQuality.All;
            QualitySettings.shadowDistance   = new[] { 38f, 65f, 105f, 170f }[q];
            QualitySettings.shadowCascades   = new[] { 1, 1, 2, 2 }[q];
            QualitySettings.shadowResolution = new[] { ShadowResolution.Low, ShadowResolution.Medium, ShadowResolution.High, ShadowResolution.VeryHigh }[q];
            QualitySettings.pixelLightCount  = new[] { 1, 2, 3, 6 }[q];
            QualitySettings.antiAliasing     = new[] { 0, 0, 2, 4 }[q];
            QualitySettings.anisotropicFiltering = q >= 3 ? AnisotropicFiltering.ForceEnable : AnisotropicFiltering.Enable;
            QualitySettings.lodBias          = new[] { 0.7f, 1.0f, 1.5f, 2.5f }[q];
            QualitySettings.realtimeReflectionProbes = q >= 1;
            QualitySettings.softParticles = q >= 2;
            if (cam != null) cam.SetHDR(q >= 3);
            FX.quality = new[] { 0.35f, 0.65f, 1f, 1.5f }[q];
            if (post != null) { post.bloom = q >= 1; post.enabledFX = true; }
            if (cam != null) cam.SetMirrorQuality(q >= 2);
            if (cam != null) cam.mirrorEvery = new[] { 4, 3, 2, 1 }[q];
            if (cam != null && cam.cam != null) cam.SetReflQuality(q);
            if (probe != null)
            {
                // arac yansimalari: YUKSEK/ULTRA'da probu oyuncuyu izler, yuzler zamana yayilarak guncellenir
                probe.refreshMode = q >= 3 ? ReflectionProbeRefreshMode.EveryFrame : ReflectionProbeRefreshMode.ViaScripting;
                probe.timeSlicingMode = q >= 2 ? ReflectionProbeTimeSlicingMode.IndividualFaces : ReflectionProbeTimeSlicingMode.AllFacesAtOnce;
                probe.resolution = q >= 3 ? 128 : 64;
            }
            if (cam != null) cam.CamFar(new[] { 900f, 1300f, 1800f, 2600f }[q]);
            // cozunurluk: ULTRA telefonun tam cozunurlugu
            if (Application.isMobilePlatform && nativeH > 0)
            {
                int th = new[] { 576, 720, 900, 1080 }[q];
                th = Mathf.Min(th, nativeH);
                if (Screen.height != th) Screen.SetResolution(Mathf.RoundToInt(nativeW * (float)th / nativeH), th, true);
            }
            PlayerPrefs.SetInt("gq", q);
            PlayerPrefs.SetInt("autoq", autoQ ? 1 : 0);
            PlayerPrefs.SetInt("blur", blurOn ? 1 : 0);
        }

        // ------------------------------------------------------------ yaris kurulumu
        public void StartRace(RaceConfig c0)
        {
            cfg = c0 ?? new RaceConfig();
            if (music != null) music.Play(true);
            careerResult = null;
            TotalLaps = Mathf.Clamp(cfg.laps, 1, 9);
            LoadTrack(cfg.track, cfg.reverse);
            StartRace();
        }

        public void StartRace()
        {
            foreach (var c in cars) Destroy(c.gameObject);
            bossCar = null;
            cars.Clear(); standings.Clear();
            combat.ResetAll(); fanRun.Clear(); demands.Clear(); ev.Clear();
            FX.ClearAll();
            score.Reset();
            eventSuccess = true;
            finishCount = 0;
            raceTime = 0;
            wrongWayTimer = 0;
            throttleEarly = false; throttleHeld = 0;
            PlayerPrefs.SetInt("model", selectedModel);
            PlayerPrefs.SetInt("color", selectedColor);

            int playerGrid = cfg.boss != null ? 3 : 4;
            // rakip araclari oyuncunun aracina yakin siniftan sec (cok hizli NPC olmasin)
            var pm = CarModel.All[Mathf.Clamp(selectedModel, 0, CarModel.All.Length - 1)];
            var pool = new List<CarModel>();
            foreach (var cm in CarModel.All) if (cm.maxSpeed <= pm.maxSpeed + 8f / 3.6f && cm.maxSpeed >= pm.maxSpeed - 22f / 3.6f) pool.Add(cm);
            if (pool.Count < 4) { pool.Clear(); foreach (var cm in CarModel.All) if (cm.maxSpeed <= pm.maxSpeed + 3f) pool.Add(cm); }
            int bossGrid = cfg.boss != null ? 0 : -1;
            var pers = new[] { Personality.Agresif, Personality.Dengeli, Personality.Savunmaci };
            int ai = 0;
            for (int i = 0; i < CarCount; i++)
            {
                int row = i / 2, col = i % 2;
                float back = 12f + row * 9f + col * 4.5f;
                int idx = track.Wrap(-Mathf.RoundToInt(back / Track.Spacing));
                float lat = col == 0 ? -4.8f : 4.8f;
                Vector3 p = track.P[idx] + track.R[idx] * lat;
                float yaw = Mathf.Atan2(track.F[idx].x, track.F[idx].z);
                if (cfg.mode == EventMode.Checkpoint && i != playerGrid) { prevIdx[i] = idx; continue; }   // kontrol noktasi: sadece sen ve saat
                var go = new GameObject(i == playerGrid ? "Oyuncu" : "Rakip" + i);
                go.transform.SetParent(carRoot, false);
                var car = go.AddComponent<Car>();
                if (i == playerGrid)
                {
                    car.Setup(i, "SEN", CarModel.All[Mathf.Clamp(selectedModel, 0, CarModel.All.Length - 1)], PlayerColors[Mathf.Clamp(selectedColor, 0, PlayerColors.Length - 1)], true, Personality.Dengeli);
                    player = car;
                }
                else if (i == bossGrid)
                {
                    var b = cfg.boss;
                    car.Setup(i, b.name, CarModel.All[Mathf.Clamp(b.car, 0, CarModel.All.Length - 1)], b.color, false, b.pers);
                    car.ai = new AIDriver(car, b.pers, b.skill);
                    bossCar = car;
                }
                else
                {
                    var model = pool[Random.Range(0, pool.Count)];
                    var p2 = pers[Random.Range(0, 3)];
                    car.Setup(i, AINames[ai % AINames.Length], model, AIColors[ai % AIColors.Length], false, p2);
                    float skill = Mathf.Min(0.98f, (Mathf.Lerp(0.96f, 0.84f, i / (float)CarCount) + Random.Range(-0.03f, 0.02f)) * cfg.aiSkill);
                    car.ai = new AIDriver(car, p2, skill);
                    ai++;
                }
                car.PlaceAt(p, yaw);
                car.idx = idx;
                car.lap = 0;
                prevIdx[i] = idx;
                cars.Add(car);
                standings.Add(car);
            }
            UpdateStandings();
            score.lastPlace = player.place;
            combat.SetHardcore(cfg.hardcore);
            ev.Setup(this, cfg);
            if (autopilot) player.ai = new AIDriver(player, Personality.Dengeli, 0.97f);
            ApplyTimeScale();
            state = State.Countdown;
            countdown = 4.2f;
            lastBeep = 5;
            cam.target = player;
            cam.mode = ChaseCamera.Mode.Chase;
            cam.Snap();
            hud.OnRaceStart();
            SetPaused(false);
        }

        public void ToMenu()
        {
            SetPaused(false);
            foreach (var c in cars) Destroy(c.gameObject);
            cars.Clear(); standings.Clear(); player = null;
            combat.ResetAll(); fanRun.Clear(); demands.Clear(); ev.Clear();
            FX.ClearAll();
            state = State.Menu;
            if (music != null) music.Play(false);
            cam.target = null;
            cam.mode = ChaseCamera.Mode.Flyby;
        }

        public void SetPaused(bool p)
        {
            paused = p;
            ApplyTimeScale();
            AudioListener.pause = p;
        }

        // ------------------------------------------------------------ ana dongu
        void Update()
        {
            if (probe != null && quality >= 2 && player != null && state != State.Menu)
            {
                probe.transform.position = player.pos + Vector3.up * 8f;
                // YUKSEK'te probu 2,5 sn'de bir (yuzlere yayilarak) yenile; ULTRA'da surekli
                if (quality == 2 && Time.unscaledTime - probeT > 2.5f) { probeT = Time.unscaledTime; probe.RenderProbe(); }
            }
            AutoQuality(Time.unscaledDeltaTime);
            input.Read(Time.unscaledDeltaTime);
            adFilm.Tick(Time.unscaledDeltaTime);
            if (adFilm.active) { input.pause = false; AudioListener.volume = 0f; }
            if (input.pause)
            {
                if (state == State.Race || state == State.Countdown || state == State.Finished) SetPaused(!paused);
            }
            if (paused) { Sfx.UpdateEngines(null, cars, cam.transform, false); return; }

            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            bool raceActive = state == State.Race || state == State.Finished || state == State.Results;

            if (state == State.Countdown) Countdown(dt);
            if (raceActive) raceTime += dt;

            // oyuncu girdisi
            if (player != null && !player.finished)
            {
                if (!autopilot && !hud.adminOpen)
                {
                    player.throttle = input.throttle;
                    player.steer = input.steer;
                    player.handbrake = input.handbrake;
                }
                cam.lookBack = input.lookBack;
                if (raceActive && !autopilot && !hud.adminOpen)
                {
                    if (input.cycle) { player.CycleSlot(); Sfx.Play2D(Sfx.Click, 0.6f, 1.2f); }
                    if (input.selectSlot >= 0 && player.SelectSlot(input.selectSlot)) Sfx.Play2D(Sfx.Click, 0.6f, 1.35f);
                    if (input.fireFwd) player.UseItem(false);
                    if (input.fireBack) player.UseItem(true);
                    if (input.drop && player.DropItem()) Sfx.Play2D(Sfx.Click, 0.6f, 0.8f);
                }
            }

            foreach (var c in cars)
            {
                if (c.ai == null) continue;
                if (aiFrozen && c != player) { c.throttle = -1f; c.steer = 0; c.handbrake = false; continue; }
                c.ai.Drive(dt, raceActive);
            }

            foreach (var c in cars) c.Tick(dt, raceActive);

            if (cars.Count > 0)
            {
                foreach (var c in cars) UpdateProgress(c);
                UpdateStandings();
                if (state == State.Race && player != null && !player.finished)
                {
                    if (player.place < score.lastPlace && score.lastPlace != 99)
                    {
                        for (int k = 0; k < Mathf.Min(3, score.lastPlace - player.place); k++) score.Overtake(player);
                    }
                    score.lastPlace = player.place;
                }
            }

            combat.Update(dt, raceActive);
            fanRun.Tick(dt, state == State.Race, this);
            demands.Tick(dt, state == State.Race, this);
            ev.Tick(dt, state == State.Race, this);
            foreach (var c in cars) c.UpdateVisuals(dt);
            score.Update(dt);
            UpdateAlerts(dt);
            FX.UpdateLights(dt);

            // cevre isiklari
            float blink = Mathf.Sin(Time.time * 3f) > 0.3f ? 1f : 0.05f;
            foreach (var m in city.blinkers) m.SetColor("_EmissionColor", new Color(5f, 0.3f, 0.1f) * blink);

            // post efekt
            if (post != null)
            {
                float r = 0, chroma = 0;
                if (player != null && state != State.Menu && blurOn)
                {
                    r = Mathf.Clamp01((player.Speed - 12f) / 46f) * 0.085f;
                    if (player.nitroTimer > 0) r += 0.05f;
                    if (player.driftBoostTimer > 0) r += 0.018f;
                    chroma = r * 0.26f;
                }
                post.radial = Mathf.Lerp(post.radial, r, 1f - Mathf.Exp(-4f * dt));
                post.chroma = chroma;
                post.flash = hud.damageFlash * 0.35f;
                post.flashColor = new Color(0.8f, 0.05f, 0.02f);
            }

            Sfx.UpdateEngines(player, cars, cam.transform, state != State.Menu && player != null);

            if (state == State.Finished)
            {
                resultsTimer -= dt;
                if (resultsTimer <= 0) { state = State.Results; hud.OnResults(); }
            }
        }

        void OnApplicationPause(bool p) { if (p) SaveBackup.WriteFile(); }
        void OnApplicationQuit() { SaveBackup.WriteFile(); }

        void LateUpdate()
        {
            cam.Tick(Time.deltaTime);
        }

        void Countdown(float dt)
        {
            float prev = countdown;
            countdown -= dt;
            int n = Mathf.CeilToInt(countdown);
            if (n < lastBeep && n >= 1 && n <= 3)
            {
                Sfx.Play2D(Sfx.Beep, 0.8f, 1f);
                lastBeep = n;
            }
            // start isiklari: 5 lamba sirayla kirmizi
            float lit = Mathf.Clamp01((4.2f - countdown) / 3.2f) * 5f;
            for (int i = 0; i < 5; i++)
            {
                var m = city.startLights[i];
                if (m == null) continue;
                bool on = i < Mathf.FloorToInt(lit + 0.001f);
                m.SetColor("_EmissionColor", on ? new Color(6f, 0.2f, 0.1f) : new Color(0.1f, 0.02f, 0.02f));
            }
            // mukemmel start: son 0.5 sn'de gaza bas
            if (input.throttle > 0.5f)
            {
                throttleHeld += dt;
                if (countdown > 0.7f) throttleEarly = true;
            }
            else { throttleHeld = 0; throttleEarly = false; }

            if (countdown <= 0)
            {
                state = State.Race;
                raceTime = 0;
                foreach (var c in cars) c.lapStartTime = 0;
                for (int i = 0; i < 5; i++)
                    if (city.startLights[i] != null) city.startLights[i].SetColor("_EmissionColor", new Color(0.2f, 6f, 0.4f));
                Sfx.Play2D(Sfx.BeepGo, 0.9f, 1f);
                hud.BigText("BAŞLA!", new Color(0.4f, 1f, 0.5f));
                if (player != null && throttleHeld > 0.05f && !throttleEarly)
                {
                    player.nitroTimer = 1.3f;
                    score.PerfectStart();
                }
                // rakiplere de rastgele iyi start
                foreach (var c in cars) if (c.ai != null && Random.value < 0.25f) c.driftBoostTimer = 0.8f;
            }
        }

        void UpdateProgress(Car c)
        {
            int n = track.N;
            int pi = prevIdx[c.id];
            int i = c.idx;
            if (pi > n * 0.8f && i < n * 0.2f)
            {
                if (c.lap == 0 || c.passedHalf)
                {
                    c.lap++;
                    c.passedHalf = false;
                    if (c.lap >= 2 && state != State.Countdown) OnLapCompleted(c);
                }
            }
            else if (pi < n * 0.2f && i > n * 0.8f)
            {
                if (c.lap > 0) { c.lap--; c.passedHalf = true; }
            }
            if (i > n * 0.45f && i < n * 0.6f) c.passedHalf = true;
            prevIdx[c.id] = i;
            if (!c.finished)
                c.progress = (c.lap - 1) * track.Length + track.Dist[i] + track.Along(c.pos, i);
        }

        void OnLapCompleted(Car c)
        {
            float lt = raceTime - c.lapStartTime;
            c.lastLapTime = lt;
            if (lt < c.bestLap) c.bestLap = lt;
            c.lapStartTime = raceTime;
            if (c.lap > TotalLaps && !c.finished)
            {
                c.finished = true;
                finishCount++;
                c.finishTime = raceTime;
                c.progress = 1e6f - finishCount;
                if (c == player) OnPlayerFinished();
                return;
            }
            if (c == player)
            {
                score.LapDone(c.lap - 1, lt);
                if (c.lap == TotalLaps)
                {
                    hud.BigText("SON TUR!", new Color(1f, 0.85f, 0.2f));
                    hud.Warn("SON TUR", new Color(1f, 0.85f, 0.2f), 2.5f);
                    Sfx.Play2D(Sfx.Fanfare, 0.6f, 1f);
                }
                else
                {
                    hud.BigText("TUR " + c.lap + "/" + TotalLaps, Color.white);
                }
            }
        }

        void OnPlayerFinished()
        {
            UpdateStandings();
            score.Finish(player.place);
            if (cfg.Career)
            {
                bool beatBoss = bossCar != null && (!bossCar.finished || bossCar.finishTime > player.finishTime || player.place < bossCar.place);
                careerResult = Career.Finish(cfg, player.place, score.fans, beatBoss, score.stats.hits, score.stats.takedowns, score.stats.driftTime, selectedModel,
                    eventSuccess, ev.timeLeft, ev.score, ev.target);
            }
            state = State.Finished;
            if (music != null) music.PlayTrack(3);
            resultsTimer = 3.5f;
            player.ai = new AIDriver(player, Personality.Dengeli, 0.8f);
            cam.mode = ChaseCamera.Mode.Orbit;
            if (cfg.mode != EventMode.Race) hud.BigText(eventSuccess ? "BAŞARILI!" : "SÜRE DOLDU", eventSuccess ? new Color(0.4f, 1f, 0.5f) : new Color(1f, 0.4f, 0.3f));
            else hud.BigText(player.place == 1 ? "ZAFER!" : "BİTİŞ!", player.place <= 3 ? new Color(1f, 0.85f, 0.2f) : Color.white);
            Sfx.Play2D(Sfx.Fanfare, 0.9f, 1f);
        }

        // Sureli etkinlik bitti (kontrol noktasinda sure doldu / yikimda sure bitti).
        public void EndEvent(bool success)
        {
            if (player == null || player.finished || state != State.Race) return;
            eventSuccess = success;
            player.finished = true;
            finishCount++;
            player.finishTime = raceTime;
            player.progress = 1e6f - finishCount;
            OnPlayerFinished();
        }

        void UpdateStandings()
        {
            standings.Sort((a, b) =>
            {
                if (a.finished && b.finished) return a.finishTime.CompareTo(b.finishTime);
                if (a.finished) return -1;
                if (b.finished) return 1;
                return b.progress.CompareTo(a.progress);
            });
            for (int i = 0; i < standings.Count; i++) standings[i].place = i + 1;
        }

        // ------------------------------------------------------------ uyarilar
        void UpdateAlerts(float dt)
        {
            hud.alertMissile = hud.alertMine = hud.alertShock = hud.alertDamage = hud.alertWrongWay = false;
            if (player == null || state == State.Menu || state == State.Results) return;
            if (state != State.Race) return;
            bool missile = combat.MissileIncoming(player, 140f);
            hud.alertMissile = missile && !player.ShieldActive;
            hud.alertMine = combat.MineAhead(player, 55f) != null;
            hud.alertShock = combat.ZoneAhead(player, 60f) != null;
            hud.alertDamage = player.Health01 < 0.3f && !player.wrecked;
            if (hud.alertMissile) Sfx.WarnBeep();
            if (!player.wrecked && Vector3.Dot(player.vel, track.F[player.idx]) < -6f) wrongWayTimer += dt; else wrongWayTimer = 0;
            hud.alertWrongWay = wrongWayTimer > 1.2f;
        }
    }
}
