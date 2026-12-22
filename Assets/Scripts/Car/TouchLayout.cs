using UnityEngine;

namespace CeyoRush
{
    // Dokunmatik tus duzeni: her tusun yeri (ekran orani), boyutu ve genel saydamlik kaydedilir.
    // Oyuncu ayarlardan tuslari surukleyip buyutup kucultebilir.
    public static class TouchLayout
    {
        public enum B { Left, Right, Gas, Brake, Drift, Fire, Back, Cycle, Pause }
        public const int Count = 9;
        public static readonly string[] Names = { "SOL", "SAĞ", "GAZ", "FREN", "DRİFT", "ATEŞ", "GERİ ATEŞ", "SEÇ", "DURAKLAT" };

        // varsayilan: merkez (ekran genisligi/yuksekligi orani), yaricap (1080p'ye gore piksel)
        static readonly Vector3[] Def =
        {
            new Vector3(0.075f, 0.83f, 70f),   // sol
            new Vector3(0.19f, 0.83f, 70f),    // sag
            new Vector3(0.925f, 0.80f, 82f),   // gaz
            new Vector3(0.81f, 0.86f, 62f),    // fren
            new Vector3(0.80f, 0.66f, 56f),    // drift
            new Vector3(0.915f, 0.58f, 66f),   // ates
            new Vector3(0.82f, 0.47f, 46f),    // geri ates
            new Vector3(0.33f, 0.88f, 40f),    // sec
            new Vector3(0.5f, 0.24f, 30f),     // duraklat
        };

        public static readonly Vector2[] pos = new Vector2[Count];
        public static readonly float[] scale = new float[Count];
        public static float opacity = 0.75f;
        public static bool slideSteer;      // true: sol yarida parmagi kaydirarak analog direksiyon
        static bool loaded;

        public static void Load()
        {
            if (loaded) return;
            loaded = true;
            for (int i = 0; i < Count; i++)
            {
                pos[i] = new Vector2(PlayerPrefs.GetFloat("tl_x" + i, Def[i].x), PlayerPrefs.GetFloat("tl_y" + i, Def[i].y));
                scale[i] = PlayerPrefs.GetFloat("tl_s" + i, 1f);
            }
            opacity = PlayerPrefs.GetFloat("tl_op", 0.75f);
            slideSteer = PlayerPrefs.GetInt("tl_slide", 0) == 1;
        }

        public static void Save()
        {
            for (int i = 0; i < Count; i++)
            {
                PlayerPrefs.SetFloat("tl_x" + i, pos[i].x);
                PlayerPrefs.SetFloat("tl_y" + i, pos[i].y);
                PlayerPrefs.SetFloat("tl_s" + i, scale[i]);
            }
            PlayerPrefs.SetFloat("tl_op", opacity);
            PlayerPrefs.SetInt("tl_slide", slideSteer ? 1 : 0);
            PlayerPrefs.Save();
        }

        // kaydedilmemis degisiklikleri geri al
        public static void Revert() { loaded = false; Load(); }

        public static void ResetDefaults()
        {
            for (int i = 0; i < Count; i++) { pos[i] = new Vector2(Def[i].x, Def[i].y); scale[i] = 1f; }
            opacity = 0.75f;
            slideSteer = false;
        }

        static float S { get { return Mathf.Min(Screen.width / 1920f * 1.15f, Screen.height / 1080f); } }

        public static Vector2 Center(int i) { Load(); return new Vector2(pos[i].x * Screen.width, pos[i].y * Screen.height); }
        public static float Radius(int i) { Load(); return Def[i].z * scale[i] * S; }

        // kaydirmali direksiyonda sol/sag tuslari gizlidir
        public static bool Visible(int i) { Load(); return !(slideSteer && (i == (int)B.Left || i == (int)B.Right)); }

        public static int Hit(Vector2 p)
        {
            Load();
            int best = -1; float bd = float.MaxValue;
            for (int i = 0; i < Count; i++)
            {
                if (!Visible(i)) continue;
                float r = Radius(i) * 1.18f;
                float d = (Center(i) - p).sqrMagnitude;
                if (d < r * r && d < bd) { bd = d; best = i; }
            }
            return best;
        }
    }
}
