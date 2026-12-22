using UnityEngine;

namespace CeyoRush
{
    // Arac modlari: garajda araca takilan tek bir ozellik. Taraftar seviyesiyle acilir.
    public static class Mods
    {
        public enum Mod { Yok, Zirh, Miknatis, NitroPlus, UzunKalkan, TaraftarPlus }
        public static readonly string[] Names = { "YOK", "ZIRH", "MIKNATIS", "NİTRO+", "UZUN KALKAN", "ŞÖHRET" };
        public static readonly string[] Desc =
        {
            "Mod takılı değil",
            "Alınan hasar %20 daha az",
            "Güçleri daha uzaktan toplarsın",
            "Nitro daha uzun ve daha güçlü",
            "Kalkan 8 yerine 11 saniye sürer",
            "Kazandığın taraftar %15 fazla"
        };
        public static readonly int[] Level = { 1, 1, 2, 3, 4, 6 };
        public const int Count = 6;

        static int cur = -1;
        public static Mod Current
        {
            get { if (cur < 0) cur = Mathf.Clamp(PlayerPrefs.GetInt("mod", 0), 0, Count - 1); if (!Unlocked((Mod)cur)) cur = 0; return (Mod)cur; }
            set { cur = (int)value; PlayerPrefs.SetInt("mod", cur); PlayerPrefs.Save(); }
        }

        public static bool Unlocked(Mod m) { float p; return Career.Level(out p) >= Level[(int)m]; }

        // oyuncunun aracinda bu mod takili mi
        public static bool On(Car c, Mod m) { return c != null && c.isPlayer && Current == m; }

        public static void Step(int d)
        {
            int i = (int)Current;
            for (int k = 0; k < Count; k++)
            {
                i = (i + d + Count) % Count;
                if (Unlocked((Mod)i)) { Current = (Mod)i; return; }
            }
        }

        // acilmamis bir sonraki mod
        public static string NextLockedText()
        {
            float p; int lv = Career.Level(out p);
            for (int i = 0; i < Count; i++) if (Level[i] > lv) return Names[i] + ": SEVİYE " + Level[i] + "'TE AÇILIR";
            return "";
        }
    }
}
