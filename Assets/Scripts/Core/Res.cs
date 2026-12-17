using System.Collections.Generic;
using UnityEngine;

namespace CeyoRush
{
    // Shader, materyal ve prosedurel doku fabrikasi.
    public static class Res
    {
        public static Shader SurfaceVCSh, SurfaceSh, AdditiveSh, AlphaSh, UISh, ShieldSh, SkySh, PostSh, PanoSh;
        public static Texture2D SoftDot, Glow, Road, Grass, Concrete, Curb, Chevron, Checker, Ground, Sidewalk, Barrier, Crowd, Streak, Ad;
        public static Texture2D[] Facades;
        public static Texture2D RoadN, ConcreteN, SidewalkN, BarrierN;   // yuksek cozunurluklu normal haritalari (Resources/Tex)
        public static Texture2D[] FacadeEmis;
        public static Material UIMat, ParticleAdd, ParticleAlpha;
        static readonly Dictionary<string, Material> cache = new Dictionary<string, Material>();

        public static void Init()
        {
            SurfaceSh = Load("CeyoSurface", "Standard");
            SurfaceVCSh = Load("CeyoSurfaceVC", "Standard");
            AdditiveSh = Load("CeyoAdditive", "Legacy Shaders/Particles/Additive");
            AlphaSh = Load("CeyoAlpha", "Legacy Shaders/Particles/Alpha Blended");
            UISh = Load("CeyoUI", "Hidden/Internal-Colored");
            ShieldSh = Load("CeyoShield", "Legacy Shaders/Particles/Additive");
            SkySh = Load("CeyoSky", "Skybox/Procedural");
            PanoSh = Load("CeyoSkyPano", null);
            PostSh = Load("CeyoPost", null);

            SoftDot = MakeSoftDot(64, 2.2f);
            Glow = MakeSoftDot(64, 1.0f);
            Streak = MakeStreak();
            Road = Resources.Load<Texture2D>("Tex/asphalt");
            if (Road == null) Road = MakeRoad();
            RoadN = Resources.Load<Texture2D>("Tex/asphalt_n");
            Grass = MakeNoiseTex(128, new Color(0.16f, 0.24f, 0.13f), new Color(0.24f, 0.32f, 0.18f), 7);
            Concrete = MakeNoiseTex(128, new Color(0.55f, 0.55f, 0.53f), new Color(0.68f, 0.67f, 0.64f), 11);
            Sidewalk = Resources.Load<Texture2D>("Tex/sidewalk");
            if (Sidewalk == null) Sidewalk = MakeSidewalk();
            SidewalkN = Resources.Load<Texture2D>("Tex/sidewalk_n");
            var hc = Resources.Load<Texture2D>("Tex/concrete");
            if (hc != null) Concrete = hc;
            ConcreteN = Resources.Load<Texture2D>("Tex/concrete_n");
            Ground = MakeNoiseTex(256, new Color(0.13f, 0.135f, 0.14f), new Color(0.2f, 0.2f, 0.21f), 3);
            Curb = MakeCurb();
            Chevron = MakeChevron();
            Checker = MakeChecker();
            Barrier = MakeBarrier();
            var hb = Resources.Load<Texture2D>("Tex/barrier");
            if (hb != null) { Barrier = hb; BarrierN = Resources.Load<Texture2D>("Tex/barrier_n"); }
            Crowd = MakeCrowd();
            Ad = MakeAd();
            Facades = new Texture2D[4];
            FacadeEmis = new Texture2D[4];
            for (int i = 0; i < 4; i++) MakeFacade(i, out Facades[i], out FacadeEmis[i]);

            UIMat = new Material(UISh);
            UIMat.hideFlags = HideFlags.HideAndDontSave;
            ParticleAdd = new Material(AdditiveSh) { mainTexture = SoftDot };
            ParticleAlpha = new Material(AlphaSh) { mainTexture = SoftDot };
        }

        static Shader Load(string res, string fallback)
        {
            var s = Resources.Load<Shader>("Shaders/" + res);
            if (s == null || !s.isSupported)
            {
                Debug.LogWarning("Shader yuklenemedi: " + res);
                if (fallback != null)
                {
                    var f = Shader.Find(fallback);
                    if (f != null) return f;
                }
            }
            return s;
        }

        public static Material LitN(Color c, float gloss, Texture tex, Texture normal, float bump = 1f, Vector2? tiling = null)
        {
            var m = Lit(c, gloss, 0f, tex, tiling);
            if (normal != null) { m.SetTexture("_BumpMap", normal); m.SetFloat("_BumpScale", bump); }
            return m;
        }

        public static Material Lit(Color c, float gloss = 0.4f, float metal = 0f, Texture tex = null, Vector2? tiling = null)
        {
            var m = new Material(SurfaceSh);
            m.SetColor("_Color", c);
            m.SetFloat("_Glossiness", gloss);
            m.SetFloat("_Metallic", metal);
            m.SetColor("_EmissionColor", Color.black);
            if (tex != null)
            {
                m.SetTexture("_MainTex", tex);
                if (tiling.HasValue) m.SetTextureScale("_MainTex", tiling.Value);
            }
            return m;
        }

        public static Material Emissive(Color c, Color emis, float gloss = 0.5f)
        {
            var m = Lit(c, gloss, 0f);
            m.SetColor("_EmissionColor", emis);
            return m;
        }

        public static Material Add(Color c, Texture tex = null)
        {
            var m = new Material(AdditiveSh);
            m.SetColor("_Color", c);
            m.mainTexture = tex != null ? tex : Texture2D.whiteTexture;
            return m;
        }

        public static Material Alpha(Color c, Texture tex = null)
        {
            var m = new Material(AlphaSh);
            m.SetColor("_Color", c);
            m.mainTexture = tex != null ? tex : Texture2D.whiteTexture;
            return m;
        }

        public static Material Cached(string key, System.Func<Material> make)
        {
            Material m;
            if (!cache.TryGetValue(key, out m) || m == null) { m = make(); cache[key] = m; }
            return m;
        }

        // ---------------- Dokular ----------------
        static Texture2D NewTex(int w, int h, bool mip = true)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, mip);
            t.wrapMode = TextureWrapMode.Repeat;
            t.filterMode = FilterMode.Trilinear;
            t.anisoLevel = 4;
            return t;
        }

        static float Hash(int x, int y, int seed)
        {
            unchecked
            {
                int h = x * 374761393 + y * 668265263 + seed * 982451653;
                h = (h ^ (h >> 13)) * 1274126177;
                h ^= h >> 16;
                return (h & 0xffffff) / (float)0xffffff;
            }
        }

        static float VNoise(float x, float y, int period, int seed)
        {
            int xi = Mathf.FloorToInt(x), yi = Mathf.FloorToInt(y);
            float fx = x - xi, fy = y - yi;
            fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy);
            int x0 = ((xi % period) + period) % period, y0 = ((yi % period) + period) % period;
            int x1 = (x0 + 1) % period, y1 = (y0 + 1) % period;
            float a = Hash(x0, y0, seed), b = Hash(x1, y0, seed), c = Hash(x0, y1, seed), d = Hash(x1, y1, seed);
            return Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fy);
        }

        static float Fbm(float u, float v, int baseFreq, int seed)
        {
            float s = 0, amp = 0.5f; int f = baseFreq;
            for (int o = 0; o < 4; o++)
            {
                s += VNoise(u * f, v * f, f, seed + o) * amp;
                amp *= 0.5f; f *= 2;
            }
            return s;
        }

        static Texture2D MakeSoftDot(int size, float pow)
        {
            var t = NewTex(size, size, false);
            t.wrapMode = TextureWrapMode.Clamp;
            t.filterMode = FilterMode.Bilinear;
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f) / size * 2 - 1, dy = (y + 0.5f) / size * 2 - 1;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Pow(Mathf.Clamp01(1 - d), pow);
                    px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255));
                }
            t.SetPixels32(px); t.Apply();
            return t;
        }

        static Texture2D MakeStreak()
        {
            int w = 16, h = 64;
            var t = NewTex(w, h, false);
            t.wrapMode = TextureWrapMode.Clamp;
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float dx = Mathf.Abs((x + 0.5f) / w * 2 - 1);
                    float dy = (y + 0.5f) / h;
                    float a = Mathf.Pow(1 - dx, 2) * Mathf.Sin(dy * Mathf.PI);
                    px[y * w + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(a) * 255));
                }
            t.SetPixels32(px); t.Apply();
            return t;
        }

        static Texture2D MakeNoiseTex(int size, Color a, Color b, int seed)
        {
            var t = NewTex(size, size);
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float n = Fbm(x / (float)size, y / (float)size, 4, seed);
                    float g = Hash(x, y, seed + 99) * 0.15f;
                    Color c = Color.Lerp(a, b, Mathf.Clamp01(n * 1.3f - 0.15f + g));
                    px[y * size + x] = c;
                }
            t.SetPixels32(px); t.Apply();
            return t;
        }

        // Yol: u = genislik (0..1), v = uzunluk; kenar cizgileri ve kesik serit cizgileri
        static Texture2D MakeRoad()
        {
            int w = 256, h = 256;
            var t = NewTex(w, h);
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float u = x / (float)w, v = y / (float)h;
                    float n = Fbm(u * 2f, v, 8, 5);
                    float grain = Hash(x, y, 17);
                    float c = 0.16f + n * 0.09f + grain * 0.05f;
                    // lastik izleri (koyu)
                    float tyre = Mathf.Exp(-Mathf.Pow((Mathf.Repeat(u * 4f, 1f) - 0.5f) * 5f, 2)) * 0.035f;
                    c -= tyre;
                    Color col = new Color(c, c * 1.01f, c * 1.06f, 0.55f + grain * 0.2f);
                    // kenar beyaz cizgiler
                    if (u < 0.022f || u > 0.978f) col = new Color(0.86f, 0.86f, 0.84f, 0.5f);
                    // serit cizgileri (kesik)
                    for (int k = 1; k < 4; k++)
                    {
                        float lu = k / 4f;
                        if (Mathf.Abs(u - lu) < 0.006f && v < 0.5f) col = new Color(0.82f, 0.82f, 0.8f, 0.5f);
                    }
                    px[y * w + x] = col;
                }
            t.SetPixels32(px); t.Apply();
            t.wrapMode = TextureWrapMode.Repeat;
            return t;
        }

        static Texture2D MakeSidewalk()
        {
            int s = 128;
            var t = NewTex(s, s);
            var px = new Color32[s * s];
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                {
                    float n = Fbm(x / (float)s, y / (float)s, 4, 21) * 0.12f;
                    bool joint = (x % 32) < 1 || (y % 32) < 1;
                    float c = joint ? 0.28f : 0.42f + n;
                    px[y * s + x] = new Color(c, c, c * 0.98f, 0.3f);
                }
            t.SetPixels32(px); t.Apply();
            return t;
        }

        static Texture2D MakeCurb()
        {
            int w = 8, h = 64;
            var t = NewTex(w, h);
            t.filterMode = FilterMode.Bilinear;
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    px[y * w + x] = y < h / 2 ? new Color(0.75f, 0.08f, 0.06f, 0.4f) : new Color(0.92f, 0.92f, 0.9f, 0.4f);
            t.SetPixels32(px); t.Apply();
            return t;
        }

        static Texture2D MakeChevron()
        {
            int w = 128, h = 64;
            var t = NewTex(w, h);
            t.wrapMode = TextureWrapMode.Clamp;
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float u = x / (float)w, v = y / (float)h;
                    // "<" ok: sola bakan V
                    float d = Mathf.Abs(v - 0.5f) * 0.9f;
                    float edge = 0.3f + d;
                    bool arrow = u > edge && u < edge + 0.26f && v > 0.08f && v < 0.92f;
                    px[y * w + x] = arrow ? new Color(1, 1, 1, 1) : new Color(0.06f, 0.07f, 0.1f, 1);
                }
            t.SetPixels32(px); t.Apply();
            return t;
        }

        static Texture2D MakeChecker()
        {
            int s = 64;
            var t = NewTex(s, s);
            t.filterMode = FilterMode.Point;
            var px = new Color32[s * s];
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                    px[y * s + x] = (((x / 8) + (y / 8)) & 1) == 0 ? new Color32(235, 235, 235, 120) : new Color32(20, 20, 20, 120);
            t.SetPixels32(px); t.Apply();
            return t;
        }

        static Texture2D MakeBarrier()
        {
            int w = 64, h = 32;
            var t = NewTex(w, h);
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float n = Hash(x, y, 3) * 0.06f;
                    bool stripe = y > 18 && y < 26;
                    bool blk = ((x / 16) & 1) == 0;
                    Color c = stripe ? (blk ? new Color(0.08f, 0.08f, 0.09f) : new Color(0.92f, 0.92f, 0.92f)) : new Color(0.6f + n, 0.6f + n, 0.58f + n);
                    c.a = 0.25f;
                    px[y * w + x] = c;
                }
            t.SetPixels32(px); t.Apply();
            return t;
        }

        static Texture2D MakeCrowd()
        {
            int w = 128, h = 64;
            var t = NewTex(w, h);
            var px = new Color32[w * h];
            Color[] shirts = { new Color(0.8f, 0.1f, 0.6f), new Color(0.1f, 0.4f, 0.9f), new Color(0.9f, 0.9f, 0.9f), new Color(0.9f, 0.6f, 0.1f), new Color(0.15f, 0.15f, 0.18f), new Color(0.2f, 0.7f, 0.3f) };
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int cx = x / 4, cy = y / 8;
                    float r = Hash(cx, cy, 77);
                    int ly = y % 8;
                    Color c = new Color(0.12f, 0.12f, 0.13f);
                    if (r > 0.15f)
                    {
                        if (ly >= 5 && ly <= 6 && (x % 4) >= 1 && (x % 4) <= 2) c = new Color(0.85f, 0.65f, 0.5f) * (0.7f + r * 0.3f);
                        else if (ly < 5 && (x % 4) <= 2) c = shirts[(int)(r * 100) % shirts.Length] * (0.6f + Hash(cx, cy, 5) * 0.4f);
                    }
                    c.a = 0.1f;
                    px[y * w + x] = c;
                }
            t.SetPixels32(px); t.Apply();
            return t;
        }

        static Texture2D MakeAd()
        {
            int w = 128, h = 32;
            var t = NewTex(w, h);
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float u = x / (float)w, v = y / (float)h;
                    Color c = Color.Lerp(new Color(0.9f, 0.2f, 0.6f), new Color(0.2f, 0.5f, 1f), u);
                    if (v > 0.25f && v < 0.75f && ((int)(u * 12) % 2 == 0) && u > 0.1f && u < 0.9f) c = Color.white;
                    if (v < 0.08f || v > 0.92f) c = new Color(0.05f, 0.05f, 0.08f);
                    px[y * w + x] = c;
                }
            t.SetPixels32(px); t.Apply();
            return t;
        }

        // Cephe dokusu: 4x4 pencere. Emisyon haritasi rastgele yanan pencereler.
        static void MakeFacade(int variant, out Texture2D albedo, out Texture2D emis)
        {
            int s = 512; int K = s / 256;   // 512 piksel: daha net pencereler
            albedo = NewTex(s, s);
            emis = NewTex(s, s);
            var pa = new Color32[s * s];
            var pe = new Color32[s * s];
            Color wall, frame, glass;
            switch (variant)
            {
                case 0: wall = new Color(0.46f, 0.22f, 0.17f); frame = new Color(0.75f, 0.7f, 0.62f); glass = new Color(0.12f, 0.15f, 0.2f); break; // tugla
                case 1: wall = new Color(0.55f, 0.55f, 0.53f); frame = new Color(0.3f, 0.3f, 0.32f); glass = new Color(0.1f, 0.14f, 0.2f); break; // beton
                case 2: wall = new Color(0.2f, 0.28f, 0.36f); frame = new Color(0.4f, 0.45f, 0.5f); glass = new Color(0.16f, 0.26f, 0.36f); break; // cam kule
                default: wall = new Color(0.62f, 0.58f, 0.5f); frame = new Color(0.4f, 0.36f, 0.3f); glass = new Color(0.1f, 0.12f, 0.15f); break; // krem
            }
            int cell = s / 4;
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                {
                    int cx = x / cell, cy = y / cell;
                    int lx = x % cell, ly = y % cell;
                    float n = Hash(x, y, variant + 40) * 0.05f + Fbm(x / (float)s, y / (float)s, 4, variant) * 0.08f;
                    Color c = wall * (0.92f + n);
                    float smooth = 0.15f;
                    Color e = Color.black;
                    bool glassArea, frameArea;
                    if (variant == 2)
                    {
                        glassArea = lx > 2 * K && ly > 6 * K;
                        frameArea = !glassArea;
                    }
                    else
                    {
                        glassArea = lx > 12 * K && lx < cell - 12 * K && ly > 14 * K && ly < cell - 10 * K;
                        frameArea = !glassArea && lx > 9 * K && lx < cell - 9 * K && ly > 11 * K && ly < cell - 7 * K;
                        if (variant == 0 && !glassArea && !frameArea && ((y / (4 * K)) % 4 == 0 && (y % (4 * K)) < K * 2)) c *= 0.85f; // tugla derzleri
                    }
                    if (frameArea) { c = frame; smooth = 0.3f; }
                    if (glassArea)
                    {
                        c = glass * (0.9f + n * 2) * (0.8f + 0.35f * (ly / (float)cell));   // gokyuzu yansimasi: ustu acik
                        smooth = 0.9f;
                        float r = Hash(cx, cy, variant * 13 + 1);
                        if (r > 0.55f)
                        {
                            Color warm = Color.Lerp(new Color(1f, 0.75f, 0.45f), new Color(0.75f, 0.85f, 1f), Hash(cx, cy, 9));
                            float k = 0.5f + 0.5f * Hash(cx, cy, 31);
                            float g = 1f - Mathf.Abs((ly - cell * 0.5f) / cell) * 0.6f;
                            e = warm * k * g;
                            c = Color.Lerp(c, warm * 0.5f, 0.5f);
                        }
                    }
                    c.a = smooth;
                    pa[y * s + x] = c;
                    pe[y * s + x] = e;
                }
            albedo.SetPixels32(pa); albedo.Apply();
            emis.SetPixels32(pe); emis.Apply();
        }
    }
}
