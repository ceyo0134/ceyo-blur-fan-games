using UnityEngine;

namespace CeyoRush
{
    // Bir yarisin ayarlari (kariyer etabi veya hizli yaris).
    public class RaceConfig
    {
        public int track;
        public bool reverse;
        public int laps = 3;
        public float aiSkill = 1f;       // rakip guc carpani
        public int fanTarget;            // kariyer: taraftar hedefi (0 = yok)
        public int tier = -1, ev = -1;   // kariyer etabi (-1 = hizli yaris)
        public Boss boss;                // lider yarisi
        public int mode;                 // 0 yaris, 1 kontrol noktasi, 2 yikim
        public bool hardcore;            // gucsuz yaris
        public bool Career { get { return tier >= 0; } }
    }

    // Lig lideri: adi, araci, rengi, tarzi.
    public class Boss
    {
        public string name, title;
        public int car;
        public Color color;
        public Personality pers;
        public float skill;
        public Boss(string n, string t, int car, Color c, Personality p, float sk) { name = n; title = t; this.car = car; color = c; pers = p; skill = sk; }
    }

    public class CareerEvent
    {
        public string name;
        public int track; public bool reverse; public int laps; public int fanTarget; public int mode;
        public CareerEvent(string n, int t, bool r, int l, int f, int m = 0) { name = n; track = t; reverse = r; laps = l; fanTarget = f; mode = m; }
    }

    public class Tier
    {
        public string name;
        public float aiSkill;
        public CareerEvent[] events;   // son etap = lider yarisi
        public Boss boss;
        public int lightsToBoss;       // lider yarisini acmak icin gereken isik
    }

    // Kariyer: 6 lig, her ligde 4 etap + lider yarisi. Isiklar: ilk 3, taraftar hedefi, birincilik.
    public static class Career
    {
        public const int LightPodium = 1, LightFans = 2, LightWin = 4;

        public static readonly Tier[] Tiers =
        {
            new Tier { name = "ÇAYLAK LİGİ", aiSkill = 0.86f, lightsToBoss = 5,
                boss = new Boss("DORUK", "Çaylakların Kralı", 6, new Color(0.95f, 0.55f, 0.05f), Personality.Dengeli, 0.9f),
                events = new[] {
                    new CareerEvent("İLK START", 0, false, 2, 700), new CareerEvent("KONTROL: LİMAN TURU", 1, false, 2, 800, 1),
                    new CareerEvent("YIKIM: SAHİL ISINMA", 3, false, 2, 800, 2), new CareerEvent("GECE SINAVI", 0, true, 2, 1000),
                    new CareerEvent("LİDER: DORUK", 0, false, 3, 0) } },
            new Tier { name = "SOKAK LİGİ", aiSkill = 0.9f, lightsToBoss = 6,
                boss = new Boss("ZEYNA", "Neon Kraliçesi", 4, new Color(1f, 0.2f, 0.6f), Personality.Agresif, 0.92f),
                events = new[] {
                    new CareerEvent("ISLAK ZEMİN", 2, false, 3, 1300), new CareerEvent("KONTROL: KONTEYNER LABİRENTİ", 1, true, 3, 1400, 1),
                    new CareerEvent("YIKIM: OTOBAN GİRİŞ", 4, false, 2, 1300, 2), new CareerEvent("MERKEZ GERİ", 0, true, 3, 1600),
                    new CareerEvent("LİDER: ZEYNA", 2, false, 3, 0) } },
            new Tier { name = "PROFESYONEL LİG", aiSkill = 0.94f, lightsToBoss = 7,
                boss = new Boss("TİTAN", "Duvar", 10, new Color(0.15f, 0.15f, 0.18f), Personality.Savunmaci, 0.94f),
                events = new[] {
                    new CareerEvent("ALTIN SAAT", 3, true, 3, 2000), new CareerEvent("KONTROL: FABRİKA YANGINI", 2, true, 3, 2200, 1),
                    new CareerEvent("YIKIM: GECE OTOBANI", 4, true, 3, 2200, 2), new CareerEvent("LİMAN AKŞAMI", 1, false, 3, 2400),
                    new CareerEvent("LİDER: TİTAN", 1, true, 3, 0) } },
            new Tier { name = "ELİT LİG", aiSkill = 0.97f, lightsToBoss = 8,
                boss = new Boss("VOLKAN", "Yakıcı", 3, new Color(0.85f, 0.1f, 0.12f), Personality.Agresif, 0.95f),
                events = new[] {
                    new CareerEvent("NEON MARATON", 0, false, 4, 3200), new CareerEvent("KONTROL: KIYI SAVAŞI", 3, false, 4, 3200, 1),
                    new CareerEvent("YIKIM: YAĞMUR DÜELLOSU", 2, false, 4, 3400, 2), new CareerEvent("HIZ DUVARI", 4, false, 4, 3400),
                    new CareerEvent("LİDER: VOLKAN", 4, false, 4, 0) } },
            new Tier { name = "ŞAMPİYONLAR LİGİ", aiSkill = 0.99f, lightsToBoss = 9,
                boss = new Boss("RAVEN", "Gölge", 2, new Color(0.35f, 0.1f, 0.55f), Personality.Dengeli, 0.96f),
                events = new[] {
                    new CareerEvent("KARANLIK LİMAN", 1, true, 4, 4200), new CareerEvent("KONTROL: SANAYİ CEHENNEMİ", 2, true, 4, 4400, 1),
                    new CareerEvent("YIKIM: SAHİL FIRTINASI", 3, true, 4, 4400, 2), new CareerEvent("MERKEZ FİNAL", 0, true, 4, 4800),
                    new CareerEvent("LİDER: RAVEN", 3, true, 4, 0) } },
            new Tier { name = "EFSANE", aiSkill = 1f, lightsToBoss = 10,
                boss = new Boss("KARA ŞİMŞEK", "Şehrin Efsanesi", 0, new Color(0.05f, 0.05f, 0.06f), Personality.Agresif, 0.97f),
                events = new[] {
                    new CareerEvent("SON SINAV", 4, true, 5, 6000), new CareerEvent("KONTROL: LİMAN EFSANESİ", 1, false, 5, 6000, 1),
                    new CareerEvent("YIKIM: SAHİL EFSANESİ", 3, false, 5, 6000, 2), new CareerEvent("ŞEHRİN KALBİ", 0, false, 5, 6500),
                    new CareerEvent("LİDER: KARA ŞİMŞEK", 0, true, 5, 0) } },
        };

        // Taraftar seviyesi ile acilan araclar (CarModel.All indeksi -> gereken toplam taraftar). 0 = bastan acik.
        public static readonly int[] CarFans =
        {
            -1, 8248, -1, -1, -1, 6268,  // liderlerin araclari lider yenilince acilir; digerleri taraftar seviyesiyle (Seviye 2..8)
            0, 0, 0, 1332, 2225, 3315, 4645, 600,
            0,   // ESTATE G (Astra G Caravan, GitHub)
            FansForLevel(2), FansForLevel(2), FansForLevel(3), FansForLevel(3), FansForLevel(4), FansForLevel(4), FansForLevel(5), FansForLevel(5), FansForLevel(6), FansForLevel(4), FansForLevel(5), FansForLevel(6), FansForLevel(7), FansForLevel(8), FansForLevel(9), FansForLevel(10), FansForLevel(11), FansForLevel(12), FansForLevel(5), FansForLevel(5), FansForLevel(6), FansForLevel(6), FansForLevel(7), FansForLevel(7), FansForLevel(8), FansForLevel(8), FansForLevel(9), FansForLevel(9), FansForLevel(10), FansForLevel(10), FansForLevel(11), FansForLevel(9), FansForLevel(9), FansForLevel(9), FansForLevel(10), FansForLevel(10), FansForLevel(11), FansForLevel(11), FansForLevel(12), FansForLevel(12), FansForLevel(13), FansForLevel(13), FansForLevel(14), FansForLevel(14), FansForLevel(15),   // ek araclar: her seviyede yeni arac
            FansForLevel(10), FansForLevel(3), FansForLevel(11), FansForLevel(12), FansForLevel(13), FansForLevel(14), FansForLevel(8), FansForLevel(9), FansForLevel(15),   // Ceyo City ek araclari ve RS surumleri
        };

        // Her ligin neon rengi (kart ve baslik)
        public static readonly Color[] Neon =
        {
            new Color(0.35f, 0.95f, 1f), new Color(1f, 0.35f, 0.75f), new Color(1f, 0.62f, 0.2f),
            new Color(1f, 0.28f, 0.25f), new Color(0.7f, 0.45f, 1f), new Color(1f, 0.85f, 0.3f)
        };

        // Liderin sartlari: lider yarisini acmak icin isiklara ek olarak tamamlanmasi gereken gorevler.
        // tur: 0 saldiri isabeti, 1 taraftar, 2 farkli arac, 3 drift (sn), 4 imha
        public const int DemandCount = 4;
        static readonly int[] DHits = { 6, 10, 14, 20, 26, 32 };
        static readonly int[] DFans = { 1800, 3200, 5000, 7000, 9800, 12600 };
        static readonly int[] DCars = { 2, 3, 3, 4, 4, 5 };
        static readonly int[] DDrift = { 20, 30, 45, 60, 80, 100 };
        static readonly int[] DTake = { 0, 2, 0, 4, 0, 7 };

        public static int DemandKind(int t, int k) { return k < 3 ? k : 3; }   // gucler araci patlatmadigi icin imha sarti yok
        public static int DemandTarget(int t, int k)
        {
            switch (DemandKind(t, k)) { case 0: return DHits[t]; case 1: return DFans[t]; case 2: return DCars[t]; case 3: return DDrift[t]; default: return DTake[t]; }
        }
        public static int DemandValue(int t, int k)
        {
            Load();
            int kind = DemandKind(t, k);
            if (kind == 2) { int m = carsUsed[t], n = 0; while (m != 0) { n += m & 1; m >>= 1; } return n; }
            int v = dprog[t * 5 + kind];
            return kind == 3 ? v / 10 : v;
        }
        public static string DemandText(int t, int k)
        {
            int n = DemandTarget(t, k);
            switch (DemandKind(t, k))
            {
                case 0: return n + " saldırı gücüyle isabet et";
                case 1: return n.ToString("N0") + " taraftar kazan";
                case 2: return n + " farklı araçla etap bitir";
                case 3: return "Toplam " + n + " sn drift at";
                default: return n + " rakibi imha et";
            }
        }
        public static bool DemandsMet(int t) { for (int k = 0; k < DemandCount; k++) if (DemandValue(t, k) < DemandTarget(t, k)) return false; return true; }
        public static int MaxTierLights { get { return 15; } }
        public static int TierLightsAll(int t) { int n = 0; for (int e = 0; e < 5; e++) n += Count(Lights(t, e)); return n; }

        static int[] dprog;    // [lig*5 + tur]
        static int[] carsUsed; // lig basina arac bit maskesi

        public static int fans;          // kariyer boyunca toplam taraftar
        public static int unlockedTier;  // acik en yuksek lig
        public static int bossesBeaten;  // yenilen lider sayisi (bit maskesi)
        static int[] lights;
        static bool loaded;

        public static void Load()
        {
            if (loaded) return;
            loaded = true;
            fans = PlayerPrefs.GetInt("c_fans", 0);
            unlockedTier = PlayerPrefs.GetInt("c_tier", 0);
            bossesBeaten = PlayerPrefs.GetInt("c_boss", 0);
            lights = new int[Tiers.Length * 5];
            for (int i = 0; i < lights.Length; i++) lights[i] = PlayerPrefs.GetInt("c_l" + i, 0);
            dprog = new int[Tiers.Length * 5];
            for (int i = 0; i < dprog.Length; i++) dprog[i] = PlayerPrefs.GetInt("c_d" + i, 0);
            carsUsed = new int[Tiers.Length];
            for (int i = 0; i < carsUsed.Length; i++) carsUsed[i] = PlayerPrefs.GetInt("c_cu" + i, 0);
        }

        static void Save()
        {
            PlayerPrefs.SetInt("c_fans", fans);
            PlayerPrefs.SetInt("c_tier", unlockedTier);
            PlayerPrefs.SetInt("c_boss", bossesBeaten);
            for (int i = 0; i < lights.Length; i++) PlayerPrefs.SetInt("c_l" + i, lights[i]);
            for (int i = 0; i < dprog.Length; i++) PlayerPrefs.SetInt("c_d" + i, dprog[i]);
            for (int i = 0; i < carsUsed.Length; i++) PlayerPrefs.SetInt("c_cu" + i, carsUsed[i]);
            PlayerPrefs.Save();
            SaveBackup.WriteFile();
        }

        // Yonetici: butun ligleri, etaplari, isiklari, liderleri ve arabalari acar.
        public static void UnlockAll()
        {
            Load();
            unlockedTier = Tiers.Length - 1;
            bossesBeaten = (1 << Tiers.Length) - 1;
            fans = Mathf.Max(fans, 25000);
            for (int i = 0; i < lights.Length; i++) lights[i] = LightPodium | LightFans | LightWin;
            for (int t = 0; t < Tiers.Length; t++)
            {
                for (int k = 0; k < 5; k++) dprog[t * 5 + k] = 99999;
                carsUsed[t] = (1 << 14) - 1;
            }
            Save();
        }

        public static void ResetAll()
        {
            Load();
            fans = 0; unlockedTier = 0; bossesBeaten = 0;
            for (int i = 0; i < lights.Length; i++) lights[i] = 0;
            for (int i = 0; i < dprog.Length; i++) dprog[i] = 0;
            for (int i = 0; i < carsUsed.Length; i++) carsUsed[i] = 0;
            Save();
        }

        public static int Lights(int t, int e) { Load(); return lights[t * 5 + e]; }
        public static int Count(int mask) { int n = 0; if ((mask & 1) != 0) n++; if ((mask & 2) != 0) n++; if ((mask & 4) != 0) n++; return n; }
        public static int TierLights(int t) { int n = 0; for (int e = 0; e < 4; e++) n += Count(Lights(t, e)); return n; }
        public static int TotalLights() { int n = 0; for (int t = 0; t < Tiers.Length; t++) for (int e = 0; e < 5; e++) n += Count(Lights(t, e)); return n; }
        public static bool BossOpen(int t) { return TierLights(t) >= Tiers[t].lightsToBoss && DemandsMet(t); }
        public static bool BossBeaten(int t) { Load(); return (bossesBeaten & (1 << t)) != 0; }

        // Fan seviyesi: her seviye bir oncekinden %25 daha fazla taraftar ister.
        public static int Level(out float progress)
        {
            Load();
            int into, need;
            return LevelAt(fans, out progress, out into, out need);
        }

        // Verilen taraftar sayisi icin seviye: basta kolay (600), her seviye %22 daha zor.
        public static int LevelAt(int f, out float progress, out int into, out int need)
        {
            int lvl = 1; need = 600; int acc = 0;
            while (f >= acc + need && lvl < 50) { acc += need; need = Mathf.RoundToInt(need * 1.22f); lvl++; }
            into = f - acc;
            progress = into / (float)need;
            return lvl;
        }

        public static int CarLevel(int i)
        {
            int need = CarFans[Mathf.Clamp(i, 0, CarFans.Length - 1)];
            if (need <= 0) return 1;
            float p; int a, b;
            return LevelAt(need, out p, out a, out b);
        }

        // Verilen seviyeye ulasmak icin gereken toplam taraftar
        public static int FansForLevel(int lvl)
        {
            int acc = 0, need = 600;
            for (int l = 1; l < lvl; l++) { acc += need; need = Mathf.RoundToInt(need * 1.22f); }
            return acc;
        }

        public static bool CarUnlocked(int i)
        {
            Load();
            int need = CarFans[Mathf.Clamp(i, 0, CarFans.Length - 1)];
            if (need >= 0) return fans >= need;
            for (int t = 0; t < Tiers.Length; t++) if (Tiers[t].boss.car == i) return BossBeaten(t);
            return false;
        }

        public static string UnlockText(int i)
        {
            int need = CarFans[Mathf.Clamp(i, 0, CarFans.Length - 1)];
            if (need >= 0) return need.ToString("N0") + " TARAFTAR";
            for (int t = 0; t < Tiers.Length; t++) if (Tiers[t].boss.car == i) return Tiers[t].boss.name + "'İ YEN";
            return "KİLİTLİ";
        }

        public static RaceConfig MakeConfig(int t, int e)
        {
            var tier = Tiers[t]; var ev = tier.events[e];
            return new RaceConfig { track = ev.track, reverse = ev.reverse, laps = ev.mode == 2 ? 9 : (ev.mode == 1 ? Mathf.Min(ev.laps, 3) : ev.laps), aiSkill = tier.aiSkill, fanTarget = Mathf.RoundToInt(ev.fanTarget * 0.7f / 50f) * 50,
                tier = t, ev = e, boss = e == 4 ? tier.boss : null, mode = ev.mode };
        }

        // Yaris sonucu: kazanilan isiklari ve acilanlari dondurur.
        public class Result { public int gained, newMask; public bool bossWon, tierUnlocked; public string unlockedCars = ""; public int fansEarned; }

        public static Result Finish(RaceConfig cfg, int place, int raceFans, bool beatBoss, int hits, int takedowns, float driftSec, int car, bool evSuccess = true, float evTimeLeft = 0f, int evScore = 0, int evTarget = 0)
        {
            Load();
            var r = new Result();
            int before = 0;
            for (int i = 0; i < CarModel.All.Length; i++) if (CarUnlocked(i)) before |= 1 << i;
            r.fansEarned = raceFans;
            fans += raceFans;
            // liderin sartlari ilerlemesi
            int b = cfg.tier * 5;
            dprog[b] += hits; dprog[b + 1] += raceFans; dprog[b + 3] += Mathf.RoundToInt(driftSec * 10f); dprog[b + 4] += takedowns;
            if (car >= 0 && car < 31) carsUsed[cfg.tier] |= 1 << car;
            int mask = 0;
            if (place <= 3) mask |= LightPodium;
            if (cfg.fanTarget > 0 && raceFans >= cfg.fanTarget) mask |= LightFans;
            if (place == 1) mask |= LightWin;
            if (cfg.mode == 1)
            {   // kontrol noktasi: bitir / taraftar hedefi / kalan sure >= 12 sn
                mask = 0;
                if (evSuccess) mask |= LightPodium;
                if (cfg.fanTarget > 0 && raceFans >= cfg.fanTarget) mask |= LightFans;
                if (evSuccess && evTimeLeft >= 12f) mask |= LightWin;
            }
            else if (cfg.mode == 2)
            {   // yikim: hedef sayisi / taraftar hedefi / hedefin 1.6 kati
                mask = 0;
                if (evSuccess) mask |= LightPodium;
                if (cfg.fanTarget > 0 && raceFans >= cfg.fanTarget) mask |= LightFans;
                if (evScore >= Mathf.RoundToInt(evTarget * 1.6f)) mask |= LightWin;
            }
            if (cfg.boss != null)
            {
                // lider yarisi: ilk 3, lideri gec, birincilik
                mask = 0;
                if (place <= 3) mask |= LightPodium;
                if (beatBoss) mask |= LightFans;
                if (place == 1) mask |= LightWin;
                if (beatBoss && place <= 3 && !BossBeaten(cfg.tier))
                {
                    bossesBeaten |= 1 << cfg.tier;
                    r.bossWon = true;
                    if (cfg.tier + 1 < Tiers.Length && unlockedTier < cfg.tier + 1) { unlockedTier = cfg.tier + 1; r.tierUnlocked = true; }
                }
            }
            int idx = cfg.tier * 5 + cfg.ev;
            int old = lights[idx];
            lights[idx] = old | mask;
            r.gained = Count(lights[idx]) - Count(old);
            r.newMask = lights[idx];
            for (int i = 0; i < CarModel.All.Length; i++)
                if (CarUnlocked(i) && (before & (1 << i)) == 0) r.unlockedCars += (r.unlockedCars.Length > 0 ? ", " : "") + CarModel.All[i].name;
            Save();
            return r;
        }
    }
}
