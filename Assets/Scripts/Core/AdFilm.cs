using System.Collections;
using System.IO;
using UnityEngine;

namespace CeyoRush
{
    // 2 dakikalik REKLAM FILMI (oyunda gorunmez). Sadece "-adfilm" komut satiri argumaniyla calisir:
    // GitHub Actions oyunun Linux surumunu sanal ekranda calistirir, her kareyi JPG olarak kaydeder, ffmpeg MP4 yapar.
    // Sessiz, yazisiz, HUD'suz. 4 bolum x 30 sn; NPC'ler arasi guc duellolari, yavas cekim patlamalar.
    public class AdFilm
    {
        public bool active, recording;
        public float t;
        public float fade;
        public const float Length = 120f;
        public const int Fps = 30;

        struct Act { public int track; public bool reverse; public int time; public int car; public int color; }
        static readonly Act[] Acts =
        {
            new Act { track = 0, reverse = false, time = 2, car = 0, color = 0 },   // MERKEZ GECE, neon
            new Act { track = 3, reverse = false, time = 1, car = 1, color = 3 },   // SAHIL YOLU, gunduz
            new Act { track = 2, reverse = true,  time = 2, car = 2, color = 1 },   // SANAYI, yagmurlu gece
            new Act { track = 4, reverse = false, time = 2, car = 3, color = 4 },   // OTOBAN GECE
        };

        // Hedef: 0 = oyuncu araci, 1 = ondeki NPC, 2 = arkadaki NPC, 3 = sürünun ortasindaki NPC
        // Olay: hedef araca, hemen arkasindaki arac(lar) saldirir (mayin: hedefin onundeki birakir); Nitro/Kalkan hedefin kendisi
        enum Ev { None, Missile, Mine, Shock, Wave, Bolt, Nitro, Shield, Barrage }
        struct Shot
        {
            public float at; public ChaseCamera.Cine cam; public int target; public int slow; public Ev ev; public float evDelay;
            public Shot(float a, ChaseCamera.Cine c, int tg, int sl, Ev e, float d = 0f) { at = a; cam = c; target = tg; slow = sl; ev = e; evDelay = d; }
        }
        static readonly Shot[][] Shots =
        {
            // 1) Gece sehir: acilis, surunun hizi, ilk fuze
            new[] { new Shot(0, ChaseCamera.Cine.Drone, 3, 0, Ev.None), new Shot(4, ChaseCamera.Cine.Trackside, 1, 0, Ev.None),
                    new Shot(8, ChaseCamera.Cine.Side, 3, 0, Ev.Nitro), new Shot(12, ChaseCamera.Cine.Normal, 1, 0, Ev.Missile),
                    new Shot(13.2f, ChaseCamera.Cine.Side, 1, 2, Ev.None), new Shot(17, ChaseCamera.Cine.Bumper, 0, 0, Ev.None),
                    new Shot(21, ChaseCamera.Cine.Spin, 2, 0, Ev.Shield), new Shot(25, ChaseCamera.Cine.Trackside, 3, 1, Ev.Bolt) },
            // 2) Sahil gunduz: mayinlar, dalga
            new[] { new Shot(0, ChaseCamera.Cine.Trackside, 3, 0, Ev.None), new Shot(5, ChaseCamera.Cine.Normal, 2, 0, Ev.Mine),
                    new Shot(6.5f, ChaseCamera.Cine.Trackside, 2, 2, Ev.None), new Shot(11, ChaseCamera.Cine.Drone, 1, 0, Ev.None),
                    new Shot(15, ChaseCamera.Cine.Side, 3, 1, Ev.Wave), new Shot(20, ChaseCamera.Cine.Hood, 0, 0, Ev.Nitro),
                    new Shot(24, ChaseCamera.Cine.Normal, 1, 0, Ev.Missile), new Shot(25.2f, ChaseCamera.Cine.Spin, 1, 2, Ev.None) },
            // 3) Yagmurlu sanayi: elektrik, simsek, kalkan
            new[] { new Shot(0, ChaseCamera.Cine.Side, 3, 0, Ev.None), new Shot(4, ChaseCamera.Cine.Normal, 1, 0, Ev.Shock),
                    new Shot(5, ChaseCamera.Cine.Drone, 1, 1, Ev.None), new Shot(10, ChaseCamera.Cine.Trackside, 2, 1, Ev.Bolt),
                    new Shot(15, ChaseCamera.Cine.Spin, 0, 0, Ev.Shield), new Shot(19, ChaseCamera.Cine.Normal, 3, 0, Ev.Mine),
                    new Shot(20.5f, ChaseCamera.Cine.Side, 3, 2, Ev.None), new Shot(25, ChaseCamera.Cine.Bumper, 0, 0, Ev.None) },
            // 4) Otoban gece: final, fuze yagmuru
            new[] { new Shot(0, ChaseCamera.Cine.Bumper, 0, 0, Ev.Nitro), new Shot(4, ChaseCamera.Cine.Trackside, 3, 0, Ev.None),
                    new Shot(8, ChaseCamera.Cine.Normal, 1, 0, Ev.Barrage), new Shot(9.3f, ChaseCamera.Cine.Side, 1, 2, Ev.None),
                    new Shot(14, ChaseCamera.Cine.Drone, 3, 0, Ev.Wave), new Shot(18, ChaseCamera.Cine.Normal, 2, 0, Ev.Missile),
                    new Shot(19.2f, ChaseCamera.Cine.Trackside, 2, 2, Ev.None), new Shot(23, ChaseCamera.Cine.Side, 0, 1, Ev.Nitro),
                    new Shot(26, ChaseCamera.Cine.Drone, 0, 0, Ev.None) },
        };

        int act = -1, shot = -1;
        Car focus;

        public static bool Requested()
        {
            foreach (var a in System.Environment.GetCommandLineArgs()) if (a == "-adfilm") return true;
            return false;
        }

        static string Arg(string name, string def)
        {
            var a = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < a.Length - 1; i++) if (a[i] == name) return a[i + 1];
            return def;
        }

        // Kayit: her kare sabit 1/30 sn ilerler (gercek zamandan bagimsiz), kare JPG olarak yazilir.
        public IEnumerator Record()
        {
            var g = Game.I;
            string dir = Arg("-adout", Path.Combine(Application.persistentDataPath, "adfilm"));
            Directory.CreateDirectory(dir);
            int w = int.Parse(Arg("-adw", "1920")), h = int.Parse(Arg("-adh", "1080"));
            Screen.SetResolution(w, h, false);
            yield return null; yield return null;
            g.quality = 3; g.ApplyQuality();
            recording = true;
            Time.captureDeltaTime = 1f / Fps;
            Start();
            int frame = 0;
            Texture2D tex = null;
            while (active)
            {
                yield return new WaitForEndOfFrame();
                if (tex == null || tex.width != Screen.width || tex.height != Screen.height)
                    tex = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, Screen.width, Screen.height), 0, 0, false);
                tex.Apply(false);
                File.WriteAllBytes(Path.Combine(dir, frame.ToString("00000") + ".jpg"), tex.EncodeToJPG(94));
                frame++;
                if (frame % 150 == 0) Debug.Log("[ADFILM] kare " + frame + " / " + (int)(Length * Fps));
            }
            Debug.Log("[ADFILM] bitti, kare: " + frame);
            Application.Quit();
        }

        public void Start()
        {
            var g = Game.I;
            active = true; t = 0; act = -1; shot = -1; fade = 1f;
            AudioListener.volume = 0f;
            g.hud.hudHidden = true; g.hud.adminOpen = false;
        }

        public void Stop()
        {
            active = false;
        }

        public void Tick(float realDt)
        {
            if (!active) return;
            var g = Game.I;
            t += recording ? 1f / Fps : realDt;
            if (t >= Length) { Stop(); return; }
            int a = Mathf.Min(3, Mathf.FloorToInt(t / 30f));
            float at = t - a * 30f;
            if (a != act)
            {
                act = a; shot = -1;
                var A = Acts[a];
                g.timeMode = A.time;
                g.selectedModel = Mathf.Clamp(A.car, 0, CarModel.All.Length - 1);
                g.selectedColor = A.color;
                g.adminSpeed = 0; g.ApplyTimeScale();
                g.StartRace(new RaceConfig { track = A.track, reverse = A.reverse, laps = 9, aiSkill = 1f });
                g.SetAutopilot(true);
                g.countdown = 0.05f;
            }
            float fadeIn = Mathf.Clamp01(1f - at / 0.8f);
            float fadeOut = a < 3 ? Mathf.Clamp01((at - 29.3f) / 0.7f) : Mathf.Clamp01((at - 27.5f) / 2.5f);
            fade = Mathf.Max(fadeIn, fadeOut);
            if (g.player == null) return;

            var list = Shots[a];
            int want = 0;
            for (int i = 0; i < list.Length; i++) if (at >= list[i].at) want = i;
            if (want != shot)
            {
                shot = want;
                var S = list[shot];
                var tgt = Pick(g, S.target);
                // ayni aracin devami olan cekimde (yavas cekim) hedef degismesin
                if (S.ev == Ev.None && S.slow > 0 && focus != null && !focus.wrecked) tgt = focus;
                focus = tgt;
                g.cam.cine = S.cam;
                g.cam.ResetCine();
                g.cam.target = tgt;
                g.adminSpeed = S.slow; g.ApplyTimeScale();
                Fire(g, tgt, S.ev);
            }
        }

        static Car Pick(Game g, int which)
        {
            var p = g.player;
            if (which == 0) return p;
            Car best = null; float bd = 1e9f;
            float mid = 0; int n = 0;
            foreach (var c in g.cars) if (!c.wrecked) { mid += c.progress; n++; }
            mid = n > 0 ? mid / n : p.progress;
            foreach (var c in g.cars)
            {
                if (c == p || c.wrecked) continue;
                float d = which == 3 ? c.progress - mid : c.progress - p.progress;
                if (which == 1 && d < 0) continue;
                if (which == 2 && d > 0) continue;
                if (Mathf.Abs(d) < bd) { bd = Mathf.Abs(d); best = c; }
            }
            return best != null ? best : p;
        }

        static Car Behind(Game g, Car v)
        {
            Car best = null; float bd = 1e9f;
            foreach (var c in g.cars)
            {
                if (c == v || c.wrecked) continue;
                float d = v.progress - c.progress;
                if (d > 0 && d < bd) { bd = d; best = c; }
            }
            return best;
        }

        static Car Ahead(Game g, Car v)
        {
            Car best = null; float bd = 1e9f;
            foreach (var c in g.cars)
            {
                if (c == v || c.wrecked) continue;
                float d = c.progress - v.progress;
                if (d > 0 && d < bd) { bd = d; best = c; }
            }
            return best;
        }

        static void Use(Car c, PowerType t, bool rear)
        {
            if (c == null) return;
            c.items.Clear(); c.charges.Clear(); c.slot = 0;
            c.GiveItem(t);
            c.UseItem(rear);
        }

        static void Fire(Game g, Car v, Ev e)
        {
            if (e == Ev.None || v == null) return;
            var back = Behind(g, v);
            switch (e)
            {
                case Ev.Nitro: Use(v, PowerType.Nitro, false); break;
                case Ev.Shield: Use(v, PowerType.Shield, false); break;
                case Ev.Wave: Use(v, PowerType.Wave, false); break;                       // hedef etrafindakileri savurur
                case Ev.Mine: { var front = Ahead(g, v); Use(front != null ? front : v, PowerType.Mine, false); break; }
                case Ev.Missile: Use(back != null ? back : v, PowerType.Missile, false); break;
                case Ev.Shock: Use(back != null ? back : v, PowerType.Shock, false); break;
                case Ev.Bolt: Use(back != null ? back : v, PowerType.Bolt, false); break;
                case Ev.Barrage:
                    {
                        Use(back != null ? back : v, PowerType.Missile, false);
                        var b2 = back != null ? Behind(g, back) : null;
                        if (b2 != null) Use(b2, PowerType.Missile, false);
                        break;
                    }
            }
        }
    }
}
