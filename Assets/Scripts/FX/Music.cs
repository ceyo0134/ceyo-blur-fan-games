using UnityEngine;

namespace CeyoRush
{
    // Kodla uretilen elektronik muzik: menu (yavas, atmosferik) ve yaris (128 BPM, enerjik).
    // Davul, bas, arpej ve pad sentezlenir; dongu halinde calar. Dosya yok, telif yok.
    public class Music : MonoBehaviour
    {
        const int SR = 22050;
        public static float volume = 0.7f;
        AudioSource a, b;          // iki kaynak: parcalar arasi yumusak gecis
        AudioClip menuClip, raceClip, garageClip, finishClip;   // 0 menu, 1 yaris, 2 garaj, 3 bitis
        int want = -1, playing = -1;
        float fade = 1f;

        public static Music Create(Transform parent)
        {
            var go = new GameObject("Muzik");
            go.transform.SetParent(parent, false);
            var m = go.AddComponent<Music>();
            m.a = go.AddComponent<AudioSource>(); m.b = go.AddComponent<AudioSource>();
            foreach (var s in new[] { m.a, m.b }) { s.loop = true; s.playOnAwake = false; s.spatialBlend = 0; s.volume = 0; s.priority = 0; }
            volume = PlayerPrefs.GetFloat("mus", 0.7f);
            // Oyuncunun sarkilari (Resources/Music); yoksa kodla uretilen muzik
            m.menuClip = Resources.Load<AudioClip>("Music/menu");
            m.garageClip = Resources.Load<AudioClip>("Music/garaj");
            m.finishClip = Resources.Load<AudioClip>("Music/bitis");
            var gen = Build("MenuMuzik", 100f, 16, false, 3);
            if (m.menuClip == null) m.menuClip = gen;
            if (m.garageClip == null) m.garageClip = m.menuClip;
            m.raceClip = Build("YarisMuzik", 128f, 32, true, 11);
            if (m.finishClip == null) m.finishClip = m.menuClip;
            return m;
        }

        public void Play(bool race) { want = race ? 1 : 0; }
        public void PlayTrack(int i) { want = i; }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (want != playing && want >= 0)
            {
                // eski kaynak soner, yenisi baslar
                var t = a; a = b; b = t;
                a.clip = want == 1 ? raceClip : want == 2 ? garageClip : want == 3 ? finishClip : menuClip;
                if (b.clip == a.clip && b.isPlaying) { var t2 = a; a = b; b = t2; playing = want; fade = 1f; return; }
                a.time = 0; a.Play();
                playing = want; fade = 0f;
            }
            fade = Mathf.MoveTowards(fade, 1f, dt / 1.5f);
            float v = volume * Sfx.master * 0.55f;
            a.volume = v * fade;
            b.volume = v * (1f - fade);
            if (fade >= 1f && b.isPlaying) b.Stop();
        }

        // ------------------------------------------------ sentez
        static float Saw(double ph) { return (float)(2.0 * (ph - System.Math.Floor(ph)) - 1.0); }
        static float Sq(double ph, float pw) { return (ph - System.Math.Floor(ph)) < pw ? 1f : -1f; }
        static float Mid(int n) { return 440f * Mathf.Pow(2f, (n - 69) / 12f); }

        static AudioClip Build(string name, float bpm, int bars, bool race, int seed)
        {
            var rng = new System.Random(seed);
            float beat = 60f / bpm;
            int n = Mathf.RoundToInt(bars * 4 * beat * SR);
            var buf = new float[n];
            float sixteenth = beat / 4f;

            // akorlar (minor, synthwave): Am F C G  /  Dm Am F E
            int[][] prog = race
                ? new[] { new[] { 57, 60, 64 }, new[] { 53, 57, 60 }, new[] { 48, 52, 55 }, new[] { 55, 59, 62 } }
                : new[] { new[] { 50, 53, 57 }, new[] { 45, 48, 52 }, new[] { 53, 57, 60 }, new[] { 52, 56, 59 } };

            for (int bar = 0; bar < bars; bar++)
            {
                int[] ch = prog[bar % 4];
                // bolumler: giris (yalniz davul+bas), ana, ara (davulsuz) ve tekrar
                int sec = race ? (bar < 4 ? 0 : (bar < 20 ? 1 : (bar < 24 ? 2 : 1))) : (bar < 4 ? 2 : 1);
                for (int st = 0; st < 16; st++)
                {
                    float t0 = (bar * 16 + st) * sixteenth;
                    int i0 = Mathf.RoundToInt(t0 * SR);
                    bool drums = sec != 2;
                    // kick: her vurus (menude yarim)
                    if (drums && st % 4 == 0 && (race || st % 8 == 0)) Kick(buf, i0, race ? 0.9f : 0.6f);
                    // snare: 2 ve 4
                    if (drums && race && (st == 4 || st == 12)) Snare(buf, i0, 0.45f, rng);
                    // hi-hat: 8'likler, ara vurus daha guclu
                    if (drums && st % 2 == 0) Hat(buf, i0, st % 4 == 2 ? 0.16f : 0.07f, rng);
                    if (race && sec == 1 && st % 2 == 1 && bar % 2 == 1) Hat(buf, i0, 0.05f, rng);
                    // bas: 8'lik pompalayan kok notasi (oktav atlamali)
                    if (st % 2 == 0 && (race || st % 4 == 0))
                        Note(buf, i0, sixteenth * (race ? 1.7f : 3.5f), Mid(ch[0] - 24 + ((st / 2) % 2 == 1 && race ? 12 : 0)), race ? 0.32f : 0.26f, 1, 0.02f);
                    // arpej: 16'liklar akor notalari, iki oktav
                    if (sec >= 1 || !race)
                    {
                        int[] pat = { 0, 1, 2, 1, 0, 2, 1, 2 };
                        int note = ch[pat[st % 8]] + 12 + (st >= 8 ? 12 : 0);
                        if (race || st % 2 == 0)
                        {
                            Note(buf, i0, sixteenth * 0.9f, Mid(note), race ? 0.09f : 0.07f, 2, 0.005f);
                            // eko (3/16 gecikme)
                            int ie = i0 + Mathf.RoundToInt(sixteenth * 3 * SR);
                            Note(buf, ie, sixteenth * 0.9f, Mid(note), race ? 0.035f : 0.03f, 2, 0.005f);
                        }
                    }
                }
                // pad: bar boyunca akor (yavas giris)
                int ib = Mathf.RoundToInt(bar * 4 * beat * SR);
                foreach (int nn in ch) Pad(buf, ib, 4 * beat, Mid(nn), race ? 0.05f : 0.08f);
                // ana bolumde basit melodi (yaris)
                if (race && sec == 1 && bar % 2 == 0)
                {
                    int[] mel = { ch[2] + 12, ch[1] + 12, ch[2] + 12, ch[0] + 24 };
                    for (int k = 0; k < 4; k++)
                        Note(buf, ib + Mathf.RoundToInt(k * beat * SR), beat * 0.85f, Mid(mel[k]), 0.07f, 3, 0.02f);
                }
            }
            // yumusak sinirlama
            float peak = 0;
            for (int i = 0; i < n; i++) { buf[i] = (float)System.Math.Tanh(buf[i] * 1.3f); peak = Mathf.Max(peak, Mathf.Abs(buf[i])); }
            if (peak > 0) for (int i = 0; i < n; i++) buf[i] *= 0.9f / peak;
            var clip = AudioClip.Create(name, n, 1, SR, false);
            clip.SetData(buf, 0);
            return clip;
        }

        static void Kick(float[] b, int i0, float amp)
        {
            int len = (int)(0.32f * SR); double ph = 0;
            for (int i = 0; i < len && i0 + i < b.Length; i++)
            {
                float t = i / (float)SR;
                float f = 45f + 110f * Mathf.Exp(-t * 28f);
                ph += f / SR;
                b[i0 + i] += Mathf.Sin((float)(ph * 2 * System.Math.PI)) * Mathf.Exp(-t * 9f) * amp;
            }
            // sidechain: kick sonrasi her seyi biraz bastir (pompalama)
        }

        static void Snare(float[] b, int i0, float amp, System.Random r)
        {
            int len = (int)(0.22f * SR); float lp = 0;
            for (int i = 0; i < len && i0 + i < b.Length; i++)
            {
                float t = i / (float)SR;
                float nz = (float)(r.NextDouble() * 2 - 1);
                lp += (nz - lp) * 0.6f;
                float tone = Mathf.Sin(2 * Mathf.PI * 185f * t) * Mathf.Exp(-t * 30f);
                b[i0 + i] += (lp * Mathf.Exp(-t * 16f) + tone * 0.5f) * amp;
            }
        }

        static void Hat(float[] b, int i0, float amp, System.Random r)
        {
            int len = (int)(0.05f * SR); float prev = 0;
            for (int i = 0; i < len && i0 + i < b.Length; i++)
            {
                float t = i / (float)SR;
                float nz = (float)(r.NextDouble() * 2 - 1);
                float hp = nz - prev; prev = nz;
                b[i0 + i] += hp * Mathf.Exp(-t * 70f) * amp;
            }
        }

        // wave: 1 testere (bas), 2 kare (arpej), 3 cift testere (melodi)
        static void Note(float[] b, int i0, float dur, float f, float amp, int wave, float att)
        {
            int len = (int)((dur + 0.08f) * SR); double ph = 0, ph2 = 0; float lp = 0;
            float cut = wave == 1 ? 0.12f : 0.35f;
            for (int i = 0; i < len && i0 + i < b.Length; i++)
            {
                float t = i / (float)SR;
                ph += f / SR; ph2 += f * 1.006f / SR;
                float s = wave == 1 ? Saw(ph) : (wave == 2 ? Sq(ph, 0.3f) : (Saw(ph) + Saw(ph2)) * 0.5f);
                float env = Mathf.Min(1f, t / att) * (t < dur ? Mathf.Exp(-t * (wave == 2 ? 6f : 2.5f)) : Mathf.Exp(-dur * 2.5f) * Mathf.Max(0, 1f - (t - dur) / 0.08f));
                float c = cut * (0.4f + env);
                lp += (s - lp) * Mathf.Clamp01(c);
                b[i0 + i] += lp * env * amp;
            }
        }

        static void Pad(float[] b, int i0, float dur, float f, float amp)
        {
            int len = (int)(dur * SR); double p1 = 0, p2 = 0, p3 = 0; float lp = 0;
            for (int i = 0; i < len && i0 + i < b.Length; i++)
            {
                float t = i / (float)SR;
                p1 += f / SR; p2 += f * 1.004f / SR; p3 += f * 0.996f / SR;
                float s = (Saw(p1) + Saw(p2) + Saw(p3)) / 3f;
                lp += (s - lp) * 0.06f;
                float env = Mathf.Min(1f, t / 0.6f) * Mathf.Min(1f, (dur - t) / 0.3f);
                b[i0 + i] += lp * env * amp;
            }
        }
    }
}
