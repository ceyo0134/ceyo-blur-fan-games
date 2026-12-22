using UnityEngine;

namespace CeyoRush
{
    public enum PowerType { Missile, Wave, Mine, Shock, Bolt, Nitro, Shield, Repair }

    public static class PowerInfo
    {
        public static readonly PowerType[] All = { PowerType.Missile, PowerType.Wave, PowerType.Mine, PowerType.Shock, PowerType.Bolt, PowerType.Nitro, PowerType.Shield, PowerType.Repair };

        public static string Name(PowerType t)
        {
            switch (t)
            {
                case PowerType.Missile: return "AVCI FÜZE";
                case PowerType.Wave: return "İTME DALGASI";
                case PowerType.Mine: return "MAYIN";
                case PowerType.Shock: return "ŞİMŞEK";
                case PowerType.Bolt: return "LAZER";
                case PowerType.Nitro: return "NİTRO";
                case PowerType.Shield: return "KALKAN";
                default: return "TAMİR";
            }
        }

        public static string Short(PowerType t)
        {
            switch (t)
            {
                case PowerType.Missile: return "AVCI";
                case PowerType.Wave: return "DALGA";
                case PowerType.Mine: return "MAYIN";
                case PowerType.Shock: return "ŞİMŞEK";
                case PowerType.Bolt: return "LAZER";
                case PowerType.Nitro: return "NİTRO";
                case PowerType.Shield: return "KALKAN";
                default: return "TAMİR";
            }
        }

        public static string Desc(PowerType t)
        {
            switch (t)
            {
                case PowerType.Missile: return "Öndeki rakibi takip eden güdümlü füze";
                case PowerType.Wave: return "Çevredeki araçları ve mermileri iter";
                case PowerType.Mine: return "Arkaya bırak ya da ileri fırlat";
                case PowerType.Shock: return "Pistte 3 elektrik alanı oluşturur";
                case PowerType.Bolt: return "3 hızlı enerji mermisi";
                case PowerType.Nitro: return "Kısa süreli hız patlaması";
                case PowerType.Shield: return "Saldırıları engelleyen kalkan";
                default: return "Hasarı onarır";
            }
        }

        public static Color Col(PowerType t)
        {
            switch (t)
            {
                // renkler guc kartlarinin (PowerIcons) renkleriyle ayni
                case PowerType.Missile: return new Color(1f, 0.22f, 0.15f);   // kirmizi
                case PowerType.Wave: return new Color(0.66f, 0.3f, 1f);       // mor
                case PowerType.Mine: return new Color(1f, 0.62f, 0.1f);       // turuncu
                case PowerType.Shock: return new Color(0.1f, 0.7f, 1f);       // mavi
                case PowerType.Bolt: return new Color(1f, 0.2f, 0.95f);       // pembe
                case PowerType.Nitro: return new Color(0.2f, 1f, 0.15f);      // yesil
                case PowerType.Shield: return new Color(0.92f, 0.72f, 0.74f); // gumus
                default: return new Color(1f, 0.92f, 0.12f);                  // sari
            }
        }

        public static bool Offensive(PowerType t)
        {
            return t == PowerType.Missile || t == PowerType.Bolt || t == PowerType.Mine || t == PowerType.Shock || t == PowerType.Wave;
        }

        // Toplama noktasinda cikma olasiligi (agirlikli)
        public static PowerType Random()
        {
            float[] w = { 1.0f, 0.9f, 1.0f, 0.6f, 1.1f, 1.0f, 0.8f, 0.6f };
            float sum = 0; foreach (var x in w) sum += x;
            float r = UnityEngine.Random.value * sum;
            for (int i = 0; i < w.Length; i++) { r -= w[i]; if (r <= 0) return All[i]; }
            return PowerType.Nitro;
        }

        // ---------- 3D ikon modelleri (toplama noktalari ve mermiler icin) ----------
        static Mesh[] icons;
        // oyuncunun tasarladigi guc kartlari (Resources/PowerIcons)
        static readonly Texture2D[] texCache = new Texture2D[8];
        static readonly string[] texNames = { "missile", "wave", "mine", "shock", "bolt", "nitro", "shield", "repair" };
        static readonly Texture2D[] boltCache = new Texture2D[4];
        // Simsek: kalan atis sayisina gore ikon (1, 2 veya 3 sarj)
        public static Texture2D BoltTex(int n)
        {
            n = Mathf.Clamp(n, 1, 3);
            if (boltCache[n] == null)
            {
                boltCache[n] = Resources.Load<Texture2D>("PowerIcons/bolt" + n);
                if (boltCache[n] != null) boltCache[n].wrapMode = TextureWrapMode.Clamp;
            }
            return boltCache[n] != null ? boltCache[n] : Tex(PowerType.Bolt);
        }

        public static Texture2D Tex(PowerType t)
        {
            int i = (int)t;
            if (texCache[i] == null)
            {
                texCache[i] = Resources.Load<Texture2D>("PowerIcons/" + texNames[i]);
                if (texCache[i] != null) texCache[i].wrapMode = TextureWrapMode.Clamp;
            }
            return texCache[i];
        }

        static Mesh cardMesh;
        // kart icin dortgen (XY duzlemi, arkadan -Z yonunden bakana donuk), en/boy 256x191
        public static Mesh CardMesh()
        {
            if (cardMesh != null) return cardMesh;
            float w = 0.5f, h = 0.5f * 191f / 256f;
            var mb = new MeshBuilder();
            mb.Quad(new Vector3(-w, -h, 0), new Vector3(-w, h, 0), new Vector3(w, h, 0), new Vector3(w, -h, 0),
                    new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0));
            cardMesh = mb.ToMesh("GucKarti");
            return cardMesh;
        }

        public static Mesh Icon(PowerType t)
        {
            if (icons == null) BuildIcons();
            return icons[(int)t];
        }

        static void BuildIcons()
        {
            icons = new Mesh[8];
            var mb = new MeshBuilder();
            // fuze
            mb.Cylinder(Matrix4x4.TRS(Vector3.zero, Quaternion.Euler(90, 0, 0), Vector3.one), 0.18f, 0.18f, 1.1f, 12, true);
            mb.Cylinder(Matrix4x4.TRS(new Vector3(0, 0, 0.75f), Quaternion.Euler(90, 0, 0), Vector3.one), 0.18f, 0.0f, 0.4f, 12, false);
            for (int k = 0; k < 4; k++)
                mb.Box(Matrix4x4.TRS(new Vector3(0, 0, -0.45f), Quaternion.Euler(0, 0, k * 90), Vector3.one) * Matrix4x4.Translate(new Vector3(0, 0.25f, 0)), new Vector3(0.04f, 0.22f, 0.3f), 0f, true, true);
            icons[0] = mb.ToMesh("IkonFuze"); mb.Clear();
            // dalga
            mb.Torus(Matrix4x4.TRS(Vector3.zero, Quaternion.Euler(90, 0, 0), Vector3.one), 0.5f, 0.1f, 28, 8);
            mb.Torus(Matrix4x4.TRS(Vector3.zero, Quaternion.Euler(90, 0, 0), Vector3.one), 0.28f, 0.07f, 24, 6);
            icons[1] = mb.ToMesh("IkonDalga"); mb.Clear();
            // mayin
            mb.Sphere(Matrix4x4.identity, 0.42f, 14, 10);
            for (int k = 0; k < 10; k++)
            {
                Vector3 d = Quaternion.Euler(k * 37f, k * 71f, 0) * Vector3.up;
                mb.Cylinder(Matrix4x4.TRS(d * 0.48f, Quaternion.FromToRotation(Vector3.up, d), Vector3.one), 0.07f, 0.0f, 0.22f, 6, false);
            }
            icons[2] = mb.ToMesh("IkonMayin"); mb.Clear();
            // simsek: 3 kure
            for (int k = 0; k < 3; k++)
            {
                float a = k * 120f * Mathf.Deg2Rad;
                mb.Sphere(Matrix4x4.TRS(new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0) * 0.32f, Quaternion.identity, Vector3.one), 0.2f, 10, 8);
            }
            icons[3] = mb.ToMesh("IkonSimsek"); mb.Clear();
            // lazer: 3 sivri mermi
            for (int k = -1; k <= 1; k++)
            {
                mb.Cylinder(Matrix4x4.TRS(new Vector3(k * 0.28f, 0, 0.05f), Quaternion.Euler(90, 0, 0), Vector3.one), 0.09f, 0.0f, 0.8f, 8, true);
            }
            icons[4] = mb.ToMesh("IkonLazer"); mb.Clear();
            // nitro: tup + alev
            mb.Cylinder(Matrix4x4.TRS(Vector3.zero, Quaternion.identity, Vector3.one), 0.22f, 0.22f, 0.7f, 14, true);
            mb.Cylinder(Matrix4x4.TRS(new Vector3(0, 0.45f, 0), Quaternion.identity, Vector3.one), 0.1f, 0.1f, 0.2f, 10, true);
            mb.Cylinder(Matrix4x4.TRS(new Vector3(0, -0.6f, 0), Quaternion.Euler(180, 0, 0), Vector3.one), 0.18f, 0.0f, 0.5f, 10, false);
            icons[5] = mb.ToMesh("IkonNitro"); mb.Clear();
            // kalkan
            mb.Sphere(Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(1f, 1.15f, 0.35f)), 0.45f, 16, 10);
            mb.Torus(Matrix4x4.TRS(Vector3.zero, Quaternion.Euler(90, 0, 0), new Vector3(1f, 1f, 1.15f)), 0.47f, 0.05f, 28, 6);
            icons[6] = mb.ToMesh("IkonKalkan"); mb.Clear();
            // tamir: arti isareti
            mb.Box(Vector3.zero, new Vector3(0.9f, 0.28f, 0.28f));
            mb.Box(Vector3.zero, new Vector3(0.28f, 0.9f, 0.28f));
            icons[7] = mb.ToMesh("IkonTamir"); mb.Clear();
        }
    }
}
