using UnityEngine;

namespace CeyoRush
{
    // Canli ayarlanabilir fizik degerleri (Yonetici paneli > FIZIK AYARI). Telefona kaydedilir.
    public static class Tune
    {
        public class Item { public string key, label; public float def, min, max, step; public float v; }

        public static readonly Item AirGravity = new Item { key = "tn_air", label = "HAVADA YERE BASMA", def = 1.4f, min = 0f, max = 4f, step = 0.2f };
        public static readonly Item NitroKick = new Item { key = "tn_nit", label = "NİTRO FIRLATMA (m/s)", def = 28f, min = 8f, max = 60f, step = 4f };
        public static readonly Item AeroGrip = new Item { key = "tn_aero", label = "HIZDA TUTUŞ ARTIŞI", def = 0.5f, min = 0f, max = 1.5f, step = 0.1f };
        public static readonly Item GrassSlow = new Item { key = "tn_grass", label = "ÇİMDE HIZ ÇARPANI", def = 0.97f, min = 0.5f, max = 1f, step = 0.05f };
        public static readonly Item RespawnT = new Item { key = "tn_resp", label = "İMHADA YENİDEN DOĞMA (sn)", def = 1.0f, min = 0.3f, max = 4f, step = 0.2f };
        public static readonly Item StuckT = new Item { key = "tn_stuck", label = "SIKIŞINCA PİSTE ATMA (sn)", def = 1.5f, min = 0.5f, max = 5f, step = 0.25f };
        public static readonly Item[] All = { AirGravity, NitroKick, AeroGrip, GrassSlow, RespawnT, StuckT };

        static bool loaded;
        public static void Load()
        {
            if (loaded) return; loaded = true;
            foreach (var it in All) it.v = PlayerPrefs.GetFloat(it.key, it.def);
        }
        public static float V(Item it) { Load(); return it.v; }
        public static void Set(Item it, float v)
        {
            Load();
            it.v = Mathf.Clamp(Mathf.Round(v / it.step) * it.step, it.min, it.max);
            PlayerPrefs.SetFloat(it.key, it.v);
        }
        public static void Reset() { foreach (var it in All) { it.v = it.def; PlayerPrefs.SetFloat(it.key, it.def); } loaded = true; }
    }
}
