using System.Collections.Generic;
using UnityEngine;

namespace CeyoRush
{
    // Tamamen kodla uretilen sesler + ses kaynagi havuzu + motor sesleri.
    public static class Sfx
    {
        const int SR = 22050;
        public static AudioClip Engine, EngineHigh, Skid, Wind, Explosion, Crash, Zap, MissileLaunch, Bolt, BoltHit, Pickup, Shield, ShieldHit, Repair, Nitro, Wave, MineDrop, Beep, BeepGo, Warning, Click, Whoosh, Fanfare;
        static readonly List<AudioSource> pool = new List<AudioSource>();
        static int poolIdx;
        static AudioSource ui;
        static AudioSource playerEngine, playerEngineHigh, skidSrc, windSrc, warnSrc;
        static readonly AudioSource[] aiEngines = new AudioSource[4];
        static Transform root;
        public static float master = 1f;
        static System.Random rng = new System.Random(7);
        static readonly List<Car> near = new List<Car>();

        static float Rnd() { return (float)rng.NextDouble() * 2f - 1f; }

        public static void Init(Transform parent)
        {
            root = new GameObject("Sesler").transform;
            root.SetParent(parent, false);
            BuildClips();
            for (int i = 0; i < 20; i++)
            {
                var go = new GameObject("Kaynak" + i);
                go.transform.SetParent(root, false);
                var s = go.AddComponent<AudioSource>();
                s.playOnAwake = false;
                s.spatialBlend = 0.85f;
                s.rolloffMode = AudioRolloffMode.Linear;
                s.minDistance = 8f; s.maxDistance = 140f;
                s.dopplerLevel = 0.3f;
                pool.Add(s);
            }
            ui = NewLoop("Arayuz", null, false, 0f);
            playerEngine = NewLoop("OyuncuMotor", Engine, true, 0f);
            playerEngineHigh = NewLoop("OyuncuMotorTiz", EngineHigh, true, 0f);
            skidSrc = NewLoop("Kayma", Skid, true, 0f);
            windSrc = NewLoop("Ruzgar", Wind, true, 0f);
            warnSrc = NewLoop("Uyari", null, false, 0f);
            for (int i = 0; i < aiEngines.Length; i++)
            {
                var s = NewLoop("RakipMotor" + i, Engine, true, 0.9f);
                s.minDistance = 6f; s.maxDistance = 70f; s.rolloffMode = AudioRolloffMode.Linear; s.dopplerLevel = 0.6f;
                aiEngines[i] = s;
            }
        }

        static AudioSource NewLoop(string name, AudioClip clip, bool loop, float spatial)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root, false);
            var s = go.AddComponent<AudioSource>();
            s.clip = clip; s.loop = loop; s.playOnAwake = false; s.spatialBlend = spatial; s.volume = 0;
            if (clip != null && loop) s.Play();
            return s;
        }

        public static void Play(AudioClip clip, Vector3 pos, float vol, float pitch)
        {
            if (clip == null || vol <= 0.01f) return;
            var s = pool[poolIdx];
            poolIdx = (poolIdx + 1) % pool.Count;
            s.transform.position = pos;
            s.pitch = pitch;
            s.volume = vol * master;
            s.clip = clip;
            s.Play();
        }

        public static void Play2D(AudioClip clip, float vol, float pitch)
        {
            if (clip == null) return;
            ui.pitch = pitch;
            ui.PlayOneShot(clip, vol * master);
        }

        public static void WarnBeep()
        {
            if (!warnSrc.isPlaying) { warnSrc.clip = Warning; warnSrc.volume = 0.5f * master; warnSrc.Play(); }
        }

        // her kare: oyuncu motoru ve en yakin rakip motorlari
        public static void UpdateEngines(Car player, List<Car> cars, Transform listener, bool active)
        {
            if (player == null || !active)
            {
                playerEngine.volume = Mathf.MoveTowards(playerEngine.volume, 0, Time.unscaledDeltaTime * 2f);
                playerEngineHigh.volume = 0; skidSrc.volume = 0; windSrc.volume = 0;
                foreach (var s in aiEngines) s.volume = 0;
                return;
            }
            float rpm, gear;
            GearRpm(player, out rpm, out gear);
            float thr = Mathf.Abs(player.throttle);
            playerEngine.pitch = 0.55f + rpm * 1.05f + gear * 0.06f + (player.nitroTimer > 0 ? 0.15f : 0);
            playerEngine.volume = (0.32f + thr * 0.2f) * master * (player.wrecked ? 0.2f : 1f);
            playerEngineHigh.pitch = 0.8f + rpm * 1.4f;
            playerEngineHigh.volume = (0.05f + rpm * thr * 0.16f + (player.nitroTimer > 0 ? 0.12f : 0)) * master;
            float skid = (player.drifting || (player.handbrake && player.Speed > 6f)) && player.airY <= 0 ? Mathf.Clamp01(player.slip / 10f + 0.3f) : 0f;
            skidSrc.volume = Mathf.MoveTowards(skidSrc.volume, skid * 0.4f * master, Time.deltaTime * 4f);
            skidSrc.pitch = 0.9f + Mathf.Clamp01(player.Speed / 50f) * 0.3f;
            windSrc.volume = Mathf.Clamp01((player.Speed - 15f) / 60f) * 0.35f * master;
            windSrc.pitch = 0.7f + Mathf.Clamp01(player.Speed / 70f) * 0.6f;

            // en yakin 4 rakip
            near.Clear();
            foreach (var c in cars) if (c != player) near.Add(c);
            Vector3 lp = listener.position;
            near.Sort((a, b) => (a.pos - lp).sqrMagnitude.CompareTo((b.pos - lp).sqrMagnitude));
            for (int i = 0; i < aiEngines.Length; i++)
            {
                var s = aiEngines[i];
                if (i >= near.Count) { s.volume = 0; continue; }
                var c = near[i];
                GearRpm(c, out rpm, out gear);
                s.transform.position = c.pos;
                s.pitch = 0.6f + rpm * 1.0f + gear * 0.05f + (i * 0.03f);
                s.volume = (c.wrecked ? 0f : 0.35f) * master;
            }
        }

        public static void GearRpm(Car c, out float rpm, out float gear)
        {
            float v = Mathf.Abs(c.ForwardSpeed);
            float max = c.model.maxSpeed * 1.05f;
            float[] gears = { 0.16f, 0.32f, 0.5f, 0.68f, 0.85f, 1.2f };
            float lo = 0; gear = 0;
            for (int i = 0; i < gears.Length; i++)
            {
                float hi = gears[i] * max;
                if (v <= hi || i == gears.Length - 1)
                {
                    rpm = Mathf.Clamp01((v - lo) / Mathf.Max(1f, hi - lo)) * 0.75f + 0.2f;
                    gear = i;
                    if (Mathf.Abs(c.throttle) > 0.1f && v < 3f) rpm = 0.45f + Mathf.PerlinNoise(Time.time * 3f, c.id) * 0.25f; // gazlama
                    return;
                }
                lo = hi * 0.6f;
            }
            rpm = 0.5f;
        }

        // ---------------------------------------------------------------- sentez
        static AudioClip Clip(string name, float seconds, System.Func<float, float, float> f)
        {
            int n = Mathf.CeilToInt(seconds * SR);
            var data = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SR;
                data[i] = Mathf.Clamp(f(t, t / seconds), -1f, 1f);
            }
            var c = AudioClip.Create(name, n, 1, SR, false);
            c.SetData(data, 0);
            return c;
        }

        static float lp1;
        static float LowNoise(float k) { lp1 += (Rnd() - lp1) * k; return lp1; }

        static void BuildClips()
        {
            // motor: 1 saniyelik dongu, harmonikler tam sayi frekanslarda (kusursuz dongu)
            Engine = Clip("motor", 1f, (t, u) =>
            {
                float f = 55f;
                float s = 0;
                s += Mathf.Sin(2 * Mathf.PI * f * t) * 0.5f;
                s += Mathf.Sin(2 * Mathf.PI * f * 2 * t + 0.3f) * 0.35f;
                s += Mathf.Sin(2 * Mathf.PI * f * 3 * t + 1.1f) * 0.22f;
                s += Mathf.Sin(2 * Mathf.PI * f * 4 * t) * 0.12f;
                s += Mathf.Sin(2 * Mathf.PI * f * 0.5f * t) * 0.3f;
                float pulse = Mathf.Pow(Mathf.Abs(Mathf.Sin(Mathf.PI * f * 0.5f * t)), 6f);
                s = s * (0.55f + pulse * 0.6f);
                return (float)System.Math.Tanh(s * 1.5f) * 0.7f;
            });
            EngineHigh = Clip("motorTiz", 1f, (t, u) =>
            {
                float f = 220f;
                float s = Mathf.Sin(2 * Mathf.PI * f * t) * 0.4f + Mathf.Sin(2 * Mathf.PI * f * 1.5f * t) * 0.2f + Mathf.Sin(2 * Mathf.PI * 660f * t) * 0.1f;
                return s * 0.6f;
            });
            lp1 = 0;
            Skid = Clip("kayma", 1f, (t, u) =>
            {
                float n = LowNoise(0.35f);
                float fade = Mathf.Min(1f, Mathf.Min(u, 1f - u) * 20f);
                return (n * 1.6f + Mathf.Sin(2 * Mathf.PI * 900f * t) * 0.15f * (Rnd() * 0.5f + 0.5f)) * fade;
            });
            lp1 = 0;
            Wind = Clip("ruzgar", 2f, (t, u) =>
            {
                float n = LowNoise(0.05f);
                float fade = Mathf.Min(1f, Mathf.Min(u, 1f - u) * 30f);
                return n * 4f * fade * (0.8f + 0.2f * Mathf.Sin(2 * Mathf.PI * 0.5f * t));
            });
            lp1 = 0;
            Explosion = Clip("patlama", 1.6f, (t, u) =>
            {
                float env = Mathf.Exp(-t * 3.2f);
                float boom = Mathf.Sin(2 * Mathf.PI * (60f - 30f * u) * t) * Mathf.Exp(-t * 4f);
                float n = LowNoise(0.25f + 0.5f * Mathf.Exp(-t * 8f)) * 2.5f;
                return (n * env + boom * 0.8f) * 0.9f;
            });
            Crash = Clip("carpma", 0.5f, (t, u) =>
            {
                float env = Mathf.Exp(-t * 10f);
                float metal = Mathf.Sin(2 * Mathf.PI * 410f * t) * 0.3f + Mathf.Sin(2 * Mathf.PI * 1270f * t) * 0.2f + Mathf.Sin(2 * Mathf.PI * 2730f * t) * 0.12f;
                return (Rnd() * 0.7f + metal) * env;
            });
            Zap = Clip("elektrik", 0.7f, (t, u) =>
            {
                float env = Mathf.Exp(-t * 3f);
                float buzz = Mathf.Sign(Mathf.Sin(2 * Mathf.PI * 120f * t)) * 0.25f;
                float crack = (rng.NextDouble() < 0.08 ? Rnd() : 0f) * 1.2f;
                return (buzz + crack + Rnd() * 0.2f) * env;
            });
            lp1 = 0;
            MissileLaunch = Clip("fuze", 1.0f, (t, u) =>
            {
                float env = Mathf.Min(1f, t * 30f) * Mathf.Exp(-t * 2f);
                float n = LowNoise(0.15f + u * 0.4f) * 2.5f;
                return (n + Mathf.Sin(2 * Mathf.PI * (300f + 500f * u) * t) * 0.1f) * env;
            });
            Bolt = Clip("lazer", 0.25f, (t, u) =>
            {
                float f = Mathf.Lerp(1800f, 300f, u);
                return Mathf.Sin(2 * Mathf.PI * f * t) * (1f - u) * 0.6f + Mathf.Sin(2 * Mathf.PI * f * 0.5f * t) * (1f - u) * 0.2f;
            });
            BoltHit = Clip("lazerVurus", 0.3f, (t, u) => (Rnd() * 0.6f + Mathf.Sin(2 * Mathf.PI * 520f * t) * 0.4f) * Mathf.Exp(-t * 14f));
            Pickup = Clip("toplama", 0.35f, (t, u) =>
            {
                float f = t < 0.1f ? 880f : (t < 0.2f ? 1320f : 1760f);
                return Mathf.Sin(2 * Mathf.PI * f * t) * 0.4f * Mathf.Exp(-(t % 0.1f) * 12f);
            });
            Shield = Clip("kalkan", 0.8f, (t, u) =>
            {
                float f = Mathf.Lerp(300f, 1200f, u);
                return (Mathf.Sin(2 * Mathf.PI * f * t) * 0.3f + Mathf.Sin(2 * Mathf.PI * f * 1.01f * t) * 0.3f) * Mathf.Sin(Mathf.PI * u);
            });
            ShieldHit = Clip("kalkanVurus", 0.5f, (t, u) => (Mathf.Sin(2 * Mathf.PI * 1500f * t) * 0.4f + Mathf.Sin(2 * Mathf.PI * 2250f * t) * 0.2f) * Mathf.Exp(-t * 9f));
            Repair = Clip("onarim", 1.0f, (t, u) =>
            {
                float click = (t % 0.08f) < 0.01f ? Rnd() * 0.6f : 0f;
                float chime = t > 0.6f ? Mathf.Sin(2 * Mathf.PI * 1046f * t) * 0.35f * Mathf.Exp(-(t - 0.6f) * 6f) : 0f;
                return click * (1f - u) + chime;
            });
            lp1 = 0;
            Nitro = Clip("nitro", 1.2f, (t, u) =>
            {
                float env = Mathf.Min(1f, t * 15f) * Mathf.Exp(-t * 1.5f);
                return (LowNoise(0.3f) * 2.4f + Mathf.Sin(2 * Mathf.PI * (90f + 200f * u) * t) * 0.3f) * env;
            });
            Wave = Clip("dalga", 0.9f, (t, u) =>
            {
                float f = Mathf.Lerp(160f, 40f, u);
                return (Mathf.Sin(2 * Mathf.PI * f * t) * 0.8f + Rnd() * 0.15f) * Mathf.Exp(-t * 3.5f);
            });
            MineDrop = Clip("mayin", 0.3f, (t, u) => Mathf.Sin(2 * Mathf.PI * 200f * t) * Mathf.Exp(-t * 15f) * 0.6f + (t > 0.15f ? Mathf.Sin(2 * Mathf.PI * 1400f * t) * 0.2f * Mathf.Exp(-(t - 0.15f) * 20f) : 0));
            Beep = Clip("bip", 0.25f, (t, u) => Mathf.Sin(2 * Mathf.PI * 660f * t) * 0.45f * Mathf.Min(1f, (1f - u) * 8f));
            BeepGo = Clip("bipBasla", 0.6f, (t, u) => (Mathf.Sin(2 * Mathf.PI * 1320f * t) * 0.35f + Mathf.Sin(2 * Mathf.PI * 990f * t) * 0.2f) * Mathf.Min(1f, (1f - u) * 6f));
            Warning = Clip("uyari", 0.5f, (t, u) => (t % 0.25f < 0.12f ? Mathf.Sign(Mathf.Sin(2 * Mathf.PI * 880f * t)) * 0.18f : 0f));
            Click = Clip("tik", 0.06f, (t, u) => Mathf.Sin(2 * Mathf.PI * 1200f * t) * (1f - u) * 0.4f);
            lp1 = 0;
            Whoosh = Clip("vin", 0.6f, (t, u) => LowNoise(0.2f) * 2f * Mathf.Sin(Mathf.PI * u));
            Fanfare = Clip("fanfar", 1.6f, (t, u) =>
            {
                float[] notes = { 523f, 659f, 784f, 1046f };
                int k = Mathf.Min(3, (int)(t / 0.2f));
                float f = notes[k];
                float env = k < 3 ? Mathf.Exp(-(t % 0.2f) * 6f) : Mathf.Exp(-(t - 0.6f) * 2f);
                return (Mathf.Sin(2 * Mathf.PI * f * t) * 0.3f + Mathf.Sin(2 * Mathf.PI * f * 2 * t) * 0.1f) * env;
            });
        }
    }
}
