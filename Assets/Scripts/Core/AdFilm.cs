using UnityEngine;

namespace CeyoRush
{
    // 2 dakikalik REKLAM FILMI: sessiz, yazisiz, HUD'suz. Ekran kaydi alinip ustune muzik/ses eklenir.
    // 4 bolum x 30 sn: her bolum farkli pist, zaman ve arac; kamera cekimleri ve guc gosterimleri zamanlanmis.
    public class AdFilm
    {
        public bool active;
        public float t;            // gercek zaman (sn)
        public float fade;         // 0..1 siyah perde
        public const float Length = 120f;

        struct Act { public int track; public bool reverse; public int time; public int car; public int color; }
        static readonly Act[] Acts =
        {
            new Act { track = 0, reverse = false, time = 2, car = 0, color = 0 },   // MERKEZ GECE, neon
            new Act { track = 3, reverse = false, time = 1, car = 1, color = 3 },   // SAHIL YOLU, gunduz
            new Act { track = 2, reverse = true,  time = 2, car = 2, color = 1 },   // SANAYI, yagmurlu gece
            new Act { track = 4, reverse = false, time = 2, car = 3, color = 4 },   // OTOBAN GECE, hiz
        };

        // cekim: bolum icindeki baslangic sn, kamera, hedef (0 oyuncu, 1 ondeki rakip, 2 arkadaki rakip), yavas cekim, olay
        enum Ev { None, Missile, Mine, Shock, Wave, Bolt, Nitro, Shield }
        struct Shot { public float at; public ChaseCamera.Cine cam; public int target; public int slow; public Ev ev; public Shot(float a, ChaseCamera.Cine c, int tg, int sl, Ev e) { at = a; cam = c; target = tg; slow = sl; ev = e; } }
        static readonly Shot[][] Shots =
        {
            new[] { new Shot(0, ChaseCamera.Cine.Drone, 0, 0, Ev.None), new Shot(5, ChaseCamera.Cine.Trackside, 0, 0, Ev.None), new Shot(11, ChaseCamera.Cine.Side, 0, 0, Ev.Nitro),
                    new Shot(16, ChaseCamera.Cine.Bumper, 0, 0, Ev.None), new Shot(20, ChaseCamera.Cine.Spin, 0, 1, Ev.None), new Shot(25, ChaseCamera.Cine.Normal, 0, 0, Ev.Bolt) },
            new[] { new Shot(0, ChaseCamera.Cine.Trackside, 0, 0, Ev.None), new Shot(6, ChaseCamera.Cine.Normal, 0, 0, Ev.Missile), new Shot(8, ChaseCamera.Cine.Side, 1, 2, Ev.None),
                    new Shot(13, ChaseCamera.Cine.Drone, 0, 0, Ev.None), new Shot(18, ChaseCamera.Cine.Normal, 0, 0, Ev.Mine), new Shot(20, ChaseCamera.Cine.Trackside, 2, 1, Ev.None), new Shot(26, ChaseCamera.Cine.Hood, 0, 0, Ev.None) },
            new[] { new Shot(0, ChaseCamera.Cine.Side, 0, 0, Ev.None), new Shot(5, ChaseCamera.Cine.Normal, 0, 0, Ev.Shock), new Shot(7, ChaseCamera.Cine.Drone, 0, 1, Ev.None),
                    new Shot(12, ChaseCamera.Cine.Spin, 0, 0, Ev.Shield), new Shot(17, ChaseCamera.Cine.Normal, 0, 0, Ev.Wave), new Shot(18, ChaseCamera.Cine.Side, 0, 2, Ev.None), new Shot(23, ChaseCamera.Cine.Trackside, 0, 0, Ev.None) },
            new[] { new Shot(0, ChaseCamera.Cine.Bumper, 0, 0, Ev.Nitro), new Shot(5, ChaseCamera.Cine.Trackside, 0, 0, Ev.None), new Shot(10, ChaseCamera.Cine.Normal, 0, 0, Ev.Missile),
                    new Shot(12, ChaseCamera.Cine.Trackside, 1, 2, Ev.None), new Shot(17, ChaseCamera.Cine.Drone, 0, 0, Ev.None), new Shot(22, ChaseCamera.Cine.Side, 0, 1, Ev.Nitro), new Shot(26, ChaseCamera.Cine.Spin, 0, 0, Ev.None) },
        };

        int act = -1, shot = -1;
        int savedModel, savedColor, savedTime; bool savedHud; float savedVol;

        public void Start()
        {
            var g = Game.I;
            savedModel = g.selectedModel; savedColor = g.selectedColor; savedTime = g.timeMode;
            savedHud = g.hud.hudHidden; savedVol = AudioListener.volume;
            active = true; t = 0; act = -1; shot = -1; fade = 1f;
            AudioListener.volume = 0f;           // sessiz: ses ve muzik sonradan eklenecek
            g.hud.hudHidden = true; g.hud.adminOpen = false;
        }

        public void Stop()
        {
            if (!active) return;
            var g = Game.I;
            active = false;
            AudioListener.volume = savedVol <= 0 ? 1f : savedVol;
            g.selectedModel = savedModel; g.selectedColor = savedColor; g.timeMode = savedTime;
            g.hud.hudHidden = savedHud;
            g.SetAutopilot(false); g.adminSpeed = 0; g.aiFrozen = false; g.ApplyTimeScale();
            g.cam.cine = ChaseCamera.Cine.Normal;
            g.hud.BackToMainMenu();
        }

        public void Tick(float dt)
        {
            if (!active) return;
            var g = Game.I;
            t += dt;
            if (t >= Length) { Stop(); return; }
            int a = Mathf.Min(3, Mathf.FloorToInt(t / 30f));
            float at = t - a * 30f;
            // bolum gecisi: siyaha karar, pisti kur, acilir
            if (a != act)
            {
                act = a; shot = -1;
                var A = Acts[a];
                g.timeMode = A.time;
                g.selectedModel = Mathf.Clamp(A.car, 0, CarModel.All.Length - 1);
                g.selectedColor = A.color;
                g.adminSpeed = 0;
                g.StartRace(new RaceConfig { track = A.track, reverse = A.reverse, laps = 9, aiSkill = 1f });
                g.SetAutopilot(true);
                g.countdown = 0.05f;                 // geri sayimi atla
                // aksiyon icin oyuncuyu rakiplerin arasina al: biraz geriden baslasin
                fade = 1f;
            }
            float fadeIn = Mathf.Clamp01(1f - at / 0.8f);
            float fadeOut = a < 3 ? Mathf.Clamp01((at - 29.2f) / 0.8f) : Mathf.Clamp01((at - 28f) / 2f);
            fade = Mathf.Max(fadeIn, fadeOut);
            if (g.player == null) return;

            var list = Shots[a];
            int want = 0;
            for (int i = 0; i < list.Length; i++) if (at >= list[i].at) want = i;
            if (want != shot)
            {
                shot = want;
                var S = list[shot];
                g.cam.cine = S.cam == ChaseCamera.Cine.Normal ? ChaseCamera.Cine.Normal : S.cam;
                g.cam.ResetCine();
                g.cam.target = Pick(g, S.target);
                g.adminSpeed = S.slow; g.ApplyTimeScale();
                Fire(g, S.ev);
            }
        }

        static Car Pick(Game g, int which)
        {
            var p = g.player;
            if (which == 0) return p;
            Car best = null; float bd = 1e9f;
            foreach (var c in g.cars)
            {
                if (c == p || c.wrecked) continue;
                float d = c.progress - p.progress;
                if (which == 1 && d < 0) continue;
                if (which == 2 && d > 0) continue;
                if (Mathf.Abs(d) < bd) { bd = Mathf.Abs(d); best = c; }
            }
            return best != null ? best : p;
        }

        static void Fire(Game g, Ev e)
        {
            if (e == Ev.None) return;
            var p = g.player;
            PowerType t;
            switch (e)
            {
                case Ev.Missile: t = PowerType.Missile; break;
                case Ev.Mine: t = PowerType.Mine; break;
                case Ev.Shock: t = PowerType.Shock; break;
                case Ev.Wave: t = PowerType.Wave; break;
                case Ev.Bolt: t = PowerType.Bolt; break;
                case Ev.Shield: t = PowerType.Shield; break;
                default: t = PowerType.Nitro; break;
            }
            p.items.Clear(); p.slot = 0;
            p.GiveItem(t);
            p.UseItem(e == Ev.Mine);   // mayin arkaya birakilir
        }
    }
}
