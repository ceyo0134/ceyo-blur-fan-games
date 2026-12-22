using UnityEngine;

namespace CeyoRush
{
    // Pist temasi: gokyuzu, sis, isik, islak yol, neon ve cevre turu.
    public class Theme
    {
        public Color skyTop, skyHorizon, skyBottom, cloud, cloudLit;
        public Vector3 sunDir;               // gokyuzu shader'i icin
        public Color ambSky, ambEq, ambGround;
        public Color fog; public float fogDensity;
        public Color sunColor; public float sunIntensity; public Vector3 sunEuler;
        public bool night;                   // lambalar, pencereler, neon parlak
        public float wet;                    // 0..1 yol parlakligi (islak asfalt yansimasi)
        public bool rain;
        public float windowGlow = 1f;        // bina pencereleri isigi
        public Color[] neon;                 // neon tabela renkleri
        public float neonDensity;            // 0..1
        public float buildingDensity = 1f;   // 0..1
        public float buildingHeight = 1f;
        public bool docks, industry, coast, highway, cranes = true;
        public float[] ramps;                // pist boyunca rampa konumlari (0..1)
        public string scan;                  // fotogrametri taramasi (Resources/Scan/<ad>); doluysa sehir kodla uretilmez
        public Color scanTint = Color.white;
        public Color lampColor = new Color(1f, 0.78f, 0.5f);
        public Color groundTint = Color.white;
        public float bloom = 1f;
        public Color grade = Color.white;    // renk tonu (post)

        public Theme Clone() { return (Theme)MemberwiseClone(); }

        // Zaman secimi: 0 = pistin kendi zamani, 1 = gunduz, 2 = gece
        public static readonly string[] TimeNames = { "PİSTE GÖRE", "GÜNDÜZ", "GECE" };
        public Theme ForTime(int mode)
        {
            if (mode == 1 && night) return AsDay();
            if (mode == 2 && !night) return AsNight();
            return this;
        }

        // ogleden sonra gunesi: mavi gok, beyaz bulutlar, net golgeler
        public Theme AsDay()
        {
            var t = Clone();
            t.skyTop = new Color(0.16f, 0.38f, 0.78f); t.skyHorizon = new Color(0.72f, 0.82f, 0.92f); t.skyBottom = new Color(0.32f, 0.36f, 0.4f);
            t.cloud = new Color(0.78f, 0.8f, 0.85f); t.cloudLit = new Color(1f, 0.98f, 0.94f); t.sunDir = new Vector3(0.45f, 0.55f, 0.7f);
            t.ambSky = new Color(0.58f, 0.66f, 0.8f); t.ambEq = new Color(0.52f, 0.52f, 0.5f); t.ambGround = new Color(0.2f, 0.19f, 0.17f);
            t.fog = new Color(0.68f, 0.76f, 0.86f); t.fogDensity = Mathf.Min(fogDensity, 0.0018f);
            t.sunColor = new Color(1f, 0.95f, 0.86f); t.sunIntensity = 1.35f; t.sunEuler = new Vector3(48, sunEuler.y, 0);
            t.night = false; t.rain = false; t.wet = wet * 0.35f; t.windowGlow = 0.35f; t.neonDensity = neonDensity * 0.45f;
            t.bloom = 0.9f; t.grade = new Color(1.02f, 1f, 0.97f);
            return t;
        }

        // gece: koyu lacivert gok, neon ve sokak lambalari, islak parlak yol
        public Theme AsNight()
        {
            var t = Clone();
            t.skyTop = new Color(0.01f, 0.015f, 0.04f); t.skyHorizon = new Color(0.1f, 0.08f, 0.2f); t.skyBottom = new Color(0.02f, 0.02f, 0.03f);
            t.cloud = new Color(0.03f, 0.03f, 0.06f); t.cloudLit = new Color(0.22f, 0.12f, 0.3f); t.sunDir = new Vector3(-0.3f, 0.12f, 0.9f);
            t.ambSky = new Color(0.12f, 0.12f, 0.22f); t.ambEq = new Color(0.1f, 0.08f, 0.14f); t.ambGround = new Color(0.04f, 0.04f, 0.05f);
            t.fog = new Color(0.05f, 0.05f, 0.1f); t.fogDensity = 0.003f;
            t.sunColor = new Color(0.45f, 0.5f, 0.85f); t.sunIntensity = 0.35f; t.sunEuler = new Vector3(40, sunEuler.y, 0);
            t.night = true; t.wet = Mathf.Max(wet, 0.7f); t.windowGlow = 2.2f; t.neonDensity = Mathf.Max(neonDensity, 0.7f);
            t.bloom = 1.25f; t.grade = new Color(0.98f, 0.97f, 1.08f);
            return t;
        }
    }

    public class TrackDef
    {
        public string name, sub;
        public Vector3[] corners;   // (x, z, yaricap)
        public Vector2 start;
        public Theme theme;

        public TrackDef(string n, string s, Vector2 st, Theme t, params Vector3[] c) { name = n; sub = s; start = st; theme = t; corners = c; }
        public TrackDef WithTheme(Theme t) { return t == theme ? this : new TrackDef(name, sub, start, t, corners); }

        static readonly Color[] NeonCity = { new Color(1f, 0.15f, 0.6f), new Color(0.1f, 0.8f, 1f), new Color(0.6f, 0.2f, 1f), new Color(1f, 0.55f, 0.1f) };
        static readonly Color[] NeonCool = { new Color(0.1f, 0.6f, 1f), new Color(0.2f, 1f, 0.8f), new Color(0.9f, 0.2f, 0.5f) };
        static readonly Color[] NeonWarm = { new Color(1f, 0.45f, 0.15f), new Color(1f, 0.2f, 0.3f), new Color(1f, 0.85f, 0.3f) };

        public static readonly TrackDef[] All =
        {
            new TrackDef("MERKEZ GECE", "Gökdelenler arasında neon ışıklı ıslak caddeler", new Vector2(110, -420), new Theme
            {
                skyTop = new Color(0.01f, 0.015f, 0.04f), skyHorizon = new Color(0.12f, 0.08f, 0.2f), skyBottom = new Color(0.02f, 0.02f, 0.03f),
                cloud = new Color(0.03f, 0.03f, 0.06f), cloudLit = new Color(0.25f, 0.12f, 0.3f), sunDir = new Vector3(-0.3f, 0.12f, 0.9f),
                ambSky = new Color(0.12f, 0.12f, 0.22f), ambEq = new Color(0.1f, 0.08f, 0.14f), ambGround = new Color(0.04f, 0.04f, 0.05f),
                fog = new Color(0.06f, 0.05f, 0.1f), fogDensity = 0.0032f,
                sunColor = new Color(0.45f, 0.5f, 0.85f), sunIntensity = 0.35f, sunEuler = new Vector3(40, 150, 0),
                night = true, wet = 0.9f, windowGlow = 2.4f, neon = NeonCity, neonDensity = 1f, buildingHeight = 1.4f, bloom = 1.3f,
                grade = new Color(1f, 0.95f, 1.08f),
            },
                new Vector3(-40, -420, 60), new Vector3(330, -420, 50), new Vector3(360, -150, 45), new Vector3(150, -90, 48),
                new Vector3(195, 150, 55), new Vector3(390, 195, 48), new Vector3(360, 470, 70), new Vector3(-90, 420, 50),
                new Vector3(-120, 195, 45), new Vector3(-315, 150, 60), new Vector3(-345, -225, 55)),

            new TrackDef("LİMAN", "Gün batımında konteyner limanı ve vinçler", new Vector2(0, -300), new Theme
            {
                skyTop = new Color(0.12f, 0.12f, 0.3f), skyHorizon = new Color(1f, 0.5f, 0.25f), skyBottom = new Color(0.15f, 0.1f, 0.1f),
                cloud = new Color(0.3f, 0.18f, 0.25f), cloudLit = new Color(1f, 0.6f, 0.4f), sunDir = new Vector3(0.8f, 0.08f, 0.5f),
                ambSky = new Color(0.45f, 0.38f, 0.5f), ambEq = new Color(0.5f, 0.35f, 0.28f), ambGround = new Color(0.12f, 0.1f, 0.1f),
                fog = new Color(0.55f, 0.36f, 0.3f), fogDensity = 0.0022f,
                sunColor = new Color(1f, 0.62f, 0.35f), sunIntensity = 1.15f, sunEuler = new Vector3(9, 238, 0),
                night = false, wet = 0.25f, windowGlow = 0.6f, neon = NeonWarm, neonDensity = 0.25f, buildingDensity = 0.55f, buildingHeight = 0.7f,
                docks = true, bloom = 1.15f, grade = new Color(1.06f, 0.98f, 0.92f),
            },
                new Vector3(-500, -300, 60), new Vector3(450, -300, 40), new Vector3(500, -150, 35), new Vector3(100, -120, 40),
                new Vector3(80, 60, 45), new Vector3(480, 90, 50), new Vector3(470, 380, 80), new Vector3(-200, 420, 70), new Vector3(-520, 200, 90)),

            new TrackDef("SANAYİ", "Yağmurlu akşamda fabrikalar ve dar virajlar", new Vector2(-30, -365), new Theme
            {
                skyTop = new Color(0.08f, 0.1f, 0.12f), skyHorizon = new Color(0.25f, 0.28f, 0.3f), skyBottom = new Color(0.06f, 0.07f, 0.08f),
                cloud = new Color(0.12f, 0.13f, 0.15f), cloudLit = new Color(0.3f, 0.32f, 0.35f), sunDir = new Vector3(-0.5f, 0.2f, 0.6f),
                ambSky = new Color(0.22f, 0.25f, 0.28f), ambEq = new Color(0.18f, 0.19f, 0.2f), ambGround = new Color(0.06f, 0.06f, 0.07f),
                fog = new Color(0.2f, 0.22f, 0.24f), fogDensity = 0.0045f,
                sunColor = new Color(0.6f, 0.68f, 0.78f), sunIntensity = 0.45f, sunEuler = new Vector3(35, 120, 0),
                night = true, wet = 1f, rain = true, windowGlow = 1.2f, neon = NeonCool, neonDensity = 0.35f, buildingDensity = 0.75f, buildingHeight = 0.8f,
                industry = true, lampColor = new Color(1f, 0.6f, 0.25f), bloom = 1.1f, grade = new Color(0.95f, 1f, 1.04f),
            },
                new Vector3(-300, -350, 40), new Vector3(250, -380, 45), new Vector3(300, -100, 30), new Vector3(120, -60, 30),
                new Vector3(100, 150, 40), new Vector3(320, 180, 35), new Vector3(300, 420, 50), new Vector3(-50, 380, 40),
                new Vector3(-90, 150, 35), new Vector3(-260, 120, 40), new Vector3(-380, -80, 50)),

            new TrackDef("SAHİL YOLU", "Altın saatte deniz kenarında hızlı virajlar", new Vector2(-200, -310), new Theme
            {
                skyTop = new Color(0.2f, 0.35f, 0.65f), skyHorizon = new Color(1f, 0.78f, 0.5f), skyBottom = new Color(0.2f, 0.25f, 0.3f),
                cloud = new Color(0.55f, 0.5f, 0.55f), cloudLit = new Color(1f, 0.85f, 0.65f), sunDir = new Vector3(-0.7f, 0.15f, -0.6f),
                ambSky = new Color(0.55f, 0.6f, 0.72f), ambEq = new Color(0.6f, 0.52f, 0.42f), ambGround = new Color(0.18f, 0.16f, 0.13f),
                fog = new Color(0.75f, 0.68f, 0.58f), fogDensity = 0.0016f,
                sunColor = new Color(1f, 0.82f, 0.55f), sunIntensity = 1.3f, sunEuler = new Vector3(16, 45, 0),
                night = false, wet = 0.1f, windowGlow = 0.3f, neon = NeonWarm, neonDensity = 0.1f, buildingDensity = 0.35f, buildingHeight = 0.6f,
                coast = true, cranes = false, bloom = 1.0f, grade = new Color(1.05f, 1f, 0.94f),
            },
                new Vector3(-600, -200, 150), new Vector3(200, -420, 160), new Vector3(650, -150, 140), new Vector3(500, 250, 120),
                new Vector3(100, 200, 90), new Vector3(-150, 480, 140), new Vector3(-560, 300, 130)),

            new TrackDef("OTOBAN GECE", "Işıklı otoyolda 300 km/s üstü düzlükler", new Vector2(0, -250), new Theme
            {
                skyTop = new Color(0.01f, 0.02f, 0.05f), skyHorizon = new Color(0.05f, 0.12f, 0.22f), skyBottom = new Color(0.02f, 0.02f, 0.03f),
                cloud = new Color(0.02f, 0.04f, 0.07f), cloudLit = new Color(0.1f, 0.2f, 0.35f), sunDir = new Vector3(0.2f, 0.25f, 0.9f),
                ambSky = new Color(0.1f, 0.14f, 0.24f), ambEq = new Color(0.08f, 0.1f, 0.14f), ambGround = new Color(0.03f, 0.03f, 0.04f),
                fog = new Color(0.03f, 0.06f, 0.1f), fogDensity = 0.0026f,
                sunColor = new Color(0.4f, 0.55f, 0.9f), sunIntensity = 0.3f, sunEuler = new Vector3(50, 200, 0),
                night = true, wet = 0.55f, windowGlow = 2f, neon = NeonCool, neonDensity = 0.5f, buildingDensity = 0.5f, buildingHeight = 1.2f,
                highway = true, lampColor = new Color(1f, 0.7f, 0.35f), bloom = 1.25f, grade = new Color(0.96f, 1f, 1.08f),
            },
                new Vector3(-700, -250, 200), new Vector3(700, -250, 200), new Vector3(760, 150, 150), new Vector3(300, 330, 80),
                new Vector3(150, 180, 60), new Vector3(-100, 330, 80), new Vector3(-720, 200, 180)),

            // Gercek sehir taramalarindan uretilen pistler (CC BY 4.0, bkz. README)
            new TrackDef("OSAKA", "Osaka şehir merkezi: gece neon, gerçek sokak taraması", new Vector2(-63, -287), new Theme
            {
                skyTop = new Color(0.01f, 0.015f, 0.04f), skyHorizon = new Color(0.12f, 0.08f, 0.2f), skyBottom = new Color(0.02f, 0.02f, 0.03f),
                cloud = new Color(0.03f, 0.03f, 0.06f), cloudLit = new Color(0.25f, 0.12f, 0.3f), sunDir = new Vector3(-0.3f, 0.12f, 0.9f),
                ambSky = new Color(0.12f, 0.12f, 0.22f), ambEq = new Color(0.1f, 0.08f, 0.14f), ambGround = new Color(0.04f, 0.04f, 0.05f),
                fog = new Color(0.06f, 0.05f, 0.1f), fogDensity = 0.0016f,
                sunColor = new Color(0.45f, 0.5f, 0.85f), sunIntensity = 0.35f, sunEuler = new Vector3(40, 150, 0),
                night = true, wet = 0.9f, windowGlow = 2.4f, neon = NeonCity, neonDensity = 1f, bloom = 1.3f,
                grade = new Color(1f, 0.95f, 1.08f), scan = "osaka", scanTint = new Color(1.15f, 1.1f, 1.2f), groundTint = new Color(0.55f, 0.55f, 0.6f),
            },
                new Vector3(137, -310, 60), new Vector3(-263, -263, 60), new Vector3(-380, 43, 60), new Vector3(-145, 279, 60),
                new Vector3(255, 255, 60), new Vector3(396, -4, 60)),

            new TrackDef("LOS ANGELES", "Skid Row: gündüz, geniş bulvarlar, gerçek sokak taraması", new Vector2(110, 299), new Theme
            {
                skyTop = new Color(0.16f, 0.38f, 0.78f), skyHorizon = new Color(0.72f, 0.82f, 0.92f), skyBottom = new Color(0.32f, 0.36f, 0.4f),
                cloud = new Color(0.78f, 0.8f, 0.85f), cloudLit = new Color(1f, 0.98f, 0.94f), sunDir = new Vector3(0.45f, 0.55f, 0.7f),
                ambSky = new Color(0.58f, 0.66f, 0.8f), ambEq = new Color(0.52f, 0.52f, 0.5f), ambGround = new Color(0.2f, 0.19f, 0.17f),
                fog = new Color(0.68f, 0.76f, 0.86f), fogDensity = 0.0012f,
                sunColor = new Color(1f, 0.95f, 0.86f), sunIntensity = 1.35f, sunEuler = new Vector3(48, 120, 0),
                night = false, wet = 0.1f, windowGlow = 0.3f, neon = NeonWarm, neonDensity = 0.1f, bloom = 0.9f,
                grade = new Color(1.02f, 1f, 0.97f), scan = "la", scanTint = new Color(1.05f, 1.05f, 1.05f), groundTint = new Color(0.75f, 0.75f, 0.78f),
            },
                new Vector3(371, 299, 55), new Vector3(-149, 299, 55), new Vector3(-421, 76, 55), new Vector3(-421, -308, 55),
                new Vector3(124, -345, 55), new Vector3(124, -11, 55), new Vector3(371, -11, 55)),

            // Blur'un gectigi gercek sehirlerden esinlenen, kendi cizdigimiz pistler (rampali)
            new TrackDef("SAN FRANCISCO", "Gün batımında körfez yolları ve atlayış rampaları", new Vector2(-30, -300), new Theme
            {
                skyTop = new Color(0.2f, 0.35f, 0.65f), skyHorizon = new Color(1f, 0.7f, 0.42f), skyBottom = new Color(0.2f, 0.22f, 0.28f),
                cloud = new Color(0.55f, 0.46f, 0.5f), cloudLit = new Color(1f, 0.8f, 0.55f), sunDir = new Vector3(0.7f, 0.14f, 0.5f),
                ambSky = new Color(0.55f, 0.58f, 0.72f), ambEq = new Color(0.62f, 0.5f, 0.4f), ambGround = new Color(0.17f, 0.15f, 0.13f),
                fog = new Color(0.8f, 0.64f, 0.5f), fogDensity = 0.0017f,
                sunColor = new Color(1f, 0.78f, 0.5f), sunIntensity = 1.3f, sunEuler = new Vector3(14, 235, 0),
                night = false, wet = 0.15f, windowGlow = 0.5f, neon = NeonWarm, neonDensity = 0.2f, buildingDensity = 0.8f, buildingHeight = 0.85f,
                cranes = false, bloom = 1.1f, grade = new Color(1.06f, 1f, 0.93f), ramps = new[] { 0.12f, 0.5f, 0.8f },
            },
                new Vector3(-420, -300, 70), new Vector3(360, -330, 60), new Vector3(520, -60, 70), new Vector3(260, 120, 50),
                new Vector3(280, 360, 60), new Vector3(-80, 420, 55), new Vector3(-160, 180, 45), new Vector3(-440, 230, 70)),

            new TrackDef("TOKYO", "Gece neon sokakları, ıslak yol ve yüksek bina duvarları", new Vector2(-45, -350), new Theme
            {
                skyTop = new Color(0.01f, 0.012f, 0.04f), skyHorizon = new Color(0.16f, 0.07f, 0.22f), skyBottom = new Color(0.02f, 0.02f, 0.03f),
                cloud = new Color(0.04f, 0.03f, 0.07f), cloudLit = new Color(0.3f, 0.12f, 0.35f), sunDir = new Vector3(-0.3f, 0.12f, 0.9f),
                ambSky = new Color(0.12f, 0.1f, 0.24f), ambEq = new Color(0.12f, 0.08f, 0.16f), ambGround = new Color(0.04f, 0.04f, 0.05f),
                fog = new Color(0.07f, 0.04f, 0.12f), fogDensity = 0.0035f,
                sunColor = new Color(0.5f, 0.45f, 0.9f), sunIntensity = 0.35f, sunEuler = new Vector3(40, 150, 0),
                night = true, wet = 0.95f, windowGlow = 2.6f, neon = NeonCity, neonDensity = 1f, buildingHeight = 1.6f, bloom = 1.35f,
                grade = new Color(1.02f, 0.94f, 1.1f), ramps = new[] { 0.2f, 0.65f },
            },
                new Vector3(-330, -360, 45), new Vector3(240, -330, 40), new Vector3(330, -120, 35), new Vector3(80, -60, 35),
                new Vector3(60, 140, 40), new Vector3(330, 210, 40), new Vector3(260, 430, 50), new Vector3(-180, 400, 45),
                new Vector3(-240, 160, 40), new Vector3(-420, 60, 50)),

            new TrackDef("BARSELONA", "Öğle güneşinde palmiyeli geniş bulvarlar ve sahil", new Vector2(-170, -290), new Theme
            {
                skyTop = new Color(0.14f, 0.4f, 0.82f), skyHorizon = new Color(0.78f, 0.86f, 0.95f), skyBottom = new Color(0.34f, 0.37f, 0.4f),
                cloud = new Color(0.82f, 0.84f, 0.88f), cloudLit = new Color(1f, 0.98f, 0.94f), sunDir = new Vector3(0.4f, 0.6f, 0.7f),
                ambSky = new Color(0.6f, 0.68f, 0.82f), ambEq = new Color(0.56f, 0.52f, 0.46f), ambGround = new Color(0.22f, 0.2f, 0.17f),
                fog = new Color(0.72f, 0.8f, 0.9f), fogDensity = 0.0012f,
                sunColor = new Color(1f, 0.95f, 0.84f), sunIntensity = 1.45f, sunEuler = new Vector3(55, 130, 0),
                night = false, wet = 0.05f, windowGlow = 0.3f, neon = NeonWarm, neonDensity = 0.1f, buildingDensity = 0.65f, buildingHeight = 0.65f,
                cranes = false, bloom = 0.9f, grade = new Color(1.04f, 1f, 0.95f), ramps = new[] { 0.3f, 0.72f },
            },
                new Vector3(-450, -250, 55), new Vector3(100, -300, 50), new Vector3(430, -250, 60), new Vector3(480, 100, 55),
                new Vector3(200, 150, 40), new Vector3(150, 380, 50), new Vector3(-250, 350, 55), new Vector3(-330, 60, 45)),

            new TrackDef("BRIGHTON", "Yağmurlu sahil, iskele ve ıslak bulvarlar", new Vector2(-180, -285), new Theme
            {
                skyTop = new Color(0.1f, 0.12f, 0.16f), skyHorizon = new Color(0.45f, 0.5f, 0.55f), skyBottom = new Color(0.1f, 0.11f, 0.13f),
                cloud = new Color(0.22f, 0.24f, 0.28f), cloudLit = new Color(0.55f, 0.58f, 0.62f), sunDir = new Vector3(0.3f, 0.3f, 0.8f),
                ambSky = new Color(0.34f, 0.38f, 0.44f), ambEq = new Color(0.28f, 0.3f, 0.32f), ambGround = new Color(0.1f, 0.1f, 0.11f),
                fog = new Color(0.42f, 0.46f, 0.5f), fogDensity = 0.0034f,
                sunColor = new Color(0.78f, 0.82f, 0.88f), sunIntensity = 0.65f, sunEuler = new Vector3(38, 80, 0),
                night = false, wet = 1f, rain = true, windowGlow = 0.8f, neon = NeonCool, neonDensity = 0.25f, buildingDensity = 0.45f, buildingHeight = 0.6f,
                coast = true, cranes = false, bloom = 1.0f, grade = new Color(0.96f, 1f, 1.04f), ramps = new[] { 0.15f, 0.5f, 0.78f },
            },
                new Vector3(-520, -180, 120), new Vector3(150, -300, 130), new Vector3(560, -60, 110), new Vector3(420, 260, 90),
                new Vector3(-40, 170, 70), new Vector3(-300, 360, 110), new Vector3(-560, 150, 100)),

            new TrackDef("LONDRA", "Akşam çiseleyen yağmurda dar sokaklar ve tuğla binalar", new Vector2(-60, -380), new Theme
            {
                skyTop = new Color(0.08f, 0.09f, 0.13f), skyHorizon = new Color(0.4f, 0.32f, 0.3f), skyBottom = new Color(0.07f, 0.07f, 0.09f),
                cloud = new Color(0.16f, 0.16f, 0.2f), cloudLit = new Color(0.5f, 0.4f, 0.38f), sunDir = new Vector3(-0.5f, 0.1f, 0.7f),
                ambSky = new Color(0.26f, 0.28f, 0.36f), ambEq = new Color(0.26f, 0.22f, 0.22f), ambGround = new Color(0.07f, 0.06f, 0.06f),
                fog = new Color(0.28f, 0.26f, 0.3f), fogDensity = 0.0038f,
                sunColor = new Color(0.8f, 0.62f, 0.5f), sunIntensity = 0.55f, sunEuler = new Vector3(18, 250, 0),
                night = true, wet = 1f, rain = true, windowGlow = 1.6f, neon = NeonCool, neonDensity = 0.3f, buildingDensity = 0.9f, buildingHeight = 0.95f,
                lampColor = new Color(1f, 0.65f, 0.35f), bloom = 1.15f, grade = new Color(1f, 0.97f, 1.02f), ramps = new[] { 0.25f, 0.7f },
            },
                new Vector3(-300, -330, 45), new Vector3(180, -380, 45), new Vector3(360, -120, 40), new Vector3(160, -20, 35),
                new Vector3(330, 160, 40), new Vector3(240, 400, 50), new Vector3(-160, 360, 45), new Vector3(-130, 140, 35),
                new Vector3(-350, 60, 45)),
        };
    }
}
