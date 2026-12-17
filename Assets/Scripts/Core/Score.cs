using UnityEngine;

namespace CeyoRush
{
    // Puan, taraftar ve kombo sistemi + yaris istatistikleri.
    public class Score
    {
        public class Stats
        {
            public int overtakes, hits, takedowns, knockoffs, blocks, pickups, powerupsUsed, wrecks;
            public float driftTime, bestDrift, damageTaken, bestLap = float.MaxValue;
            public int perfectStart;
        }

        public int points;
        public int fans;
        public int combo = 1;
        public float comboTimer;
        public const float ComboWindow = 5f;
        public Stats stats = new Stats();
        public int lastPlace = 99;

        public void Reset()
        {
            points = 0; fans = 0; combo = 1; comboTimer = 0; stats = new Stats(); lastPlace = 99;
        }

        public void Update(float dt)
        {
            if (comboTimer > 0)
            {
                comboTimer -= dt;
                if (comboTimer <= 0 && combo > 1)
                {
                    combo = 1;
                    Game.I.hud.ComboLost();
                }
            }
        }

        void Award(string text, int pts, Color col, bool comboAction = true)
        {
            if (comboAction)
            {
                if (comboTimer > 0) combo = Mathf.Min(10, combo + 1);
                comboTimer = ComboWindow;
            }
            int gained = pts * combo;
            points += gained;
            int f = Mathf.RoundToInt(pts * 0.25f * combo * (1f + (combo - 1) * 0.15f));
            if (Mods.On(Game.I.player, Mods.Mod.TaraftarPlus)) f = Mathf.RoundToInt(f * 1.15f);
            fans += f;
            Game.I.hud.Feed(text + "  +" + gained, col, f);
        }

        public void FanDemandDone(string what, int pts)
        {
            Award("İSTEK TAMAM: " + what, pts, new Color(1f, 0.85f, 0.3f));
            Game.I.hud.BigText("TARAFTARLAR ÇILDIRDI!", new Color(1f, 0.85f, 0.3f));
        }

        public void FanGate(int k, int total) { Award("TARAFTAR KAPISI " + k + "/" + total, 30 + k * 15, new Color(1f, 0.45f, 0.8f)); }
        public void FanIcon() { Award("TARAFTAR SİMGESİ", 60, new Color(1f, 0.4f, 0.8f)); }
        public void CheckpointPassed(int k) { Award("KONTROL NOKTASI " + k, 40, new Color(0.3f, 0.9f, 1f)); }
        public void TargetDestroyed(int k) { Award("HEDEF " + k, 80, new Color(1f, 0.55f, 0.15f)); }
        public void FanRunDone(int total) { Award("TARAFTAR KOŞUSU TAMAM!", 260, new Color(1f, 0.6f, 0.9f)); }

        public void Overtake(Car who)
        {
            stats.overtakes++;
            Award("SOLLAMA", 50, new Color(0.9f, 0.9f, 1f));
            Game.I.demands.OnOvertake();
        }

        public void Drift(float t)
        {
            stats.bestDrift = Mathf.Max(stats.bestDrift, t);
            int pts = Mathf.RoundToInt(t * 45f);
            string label = t > 3f ? "SÜPER DRİFT" : (t > 1.8f ? "UZUN DRİFT" : "DRİFT");
            Award(label + " " + t.ToString("0.0") + "s", pts, new Color(1f, 0.85f, 0.3f));
            Game.I.demands.OnDrift(t);
        }

        public void Hit(DamageKind kind, Car victim)
        {
            stats.hits++;
            if (kind == DamageKind.Missile || kind == DamageKind.Mine || kind == DamageKind.Bolt || kind == DamageKind.Shock || kind == DamageKind.Wave)
            {
                Game.I.demands.OnHit(KindToPower(kind));
                Game.I.ev.OnWeaponHit(Game.I);
            }
            int pts; string label;
            switch (kind)
            {
                case DamageKind.Missile: pts = 150; label = "FÜZE İSABETİ"; break;
                case DamageKind.Mine: pts = 120; label = "MAYIN TUZAĞI"; break;
                case DamageKind.Bolt: pts = 60; label = "LAZER İSABETİ"; break;
                case DamageKind.Shock: pts = 70; label = "ŞİMŞEK ÇARPTI"; break;
                case DamageKind.Wave: pts = 80; label = "DALGA İTİŞİ"; break;
                default: pts = 40; label = "VURUŞ"; break;
            }
            Award(label, pts, PowerInfo.Col(KindToPower(kind)));
        }

        static PowerType KindToPower(DamageKind k)
        {
            switch (k)
            {
                case DamageKind.Missile: return PowerType.Missile;
                case DamageKind.Mine: return PowerType.Mine;
                case DamageKind.Bolt: return PowerType.Bolt;
                case DamageKind.Shock: return PowerType.Shock;
                default: return PowerType.Wave;
            }
        }

        public void Takedown(Car victim)
        {
            stats.takedowns++;
            Award("İMHA! " + victim.driverName, 300, new Color(1f, 0.35f, 0.25f));
            Game.I.demands.OnTakedown();
            if (victim == Game.I.demands.nemesis)
            {
                Award("EZELİ RAKİBİ İNTİKAM!", 400, new Color(1f, 0.15f, 0.2f));
                Game.I.demands.nemesis = null;
            }
            Game.I.hud.BigText("İMHA!", new Color(1f, 0.35f, 0.25f));
            Sfx.Play2D(Sfx.Fanfare, 0.5f, 1.3f);
        }

        public void KnockOff(Car victim)
        {
            stats.knockoffs++;
            Award("PİSTTEN SAVURDUN", 150, new Color(1f, 0.6f, 0.2f));
            Game.I.demands.OnKnockOff();
        }

        public void Blocked()
        {
            stats.blocks++;
            Award("SAVUNMA", 100, new Color(0.4f, 0.75f, 1f));
        }

        public void PerfectStart()
        {
            stats.perfectStart = 1;
            Award("MÜKEMMEL START", 100, new Color(0.5f, 1f, 0.5f));
        }

        public void LapDone(int lap, float time)
        {
            if (time < stats.bestLap) stats.bestLap = time;
            Award("TUR " + lap + " TAMAM", 100, new Color(0.8f, 0.9f, 1f), false);
        }

        public void PlayerWrecked()
        {
            stats.wrecks++;
            combo = 1; comboTimer = 0;
            int lost = Mathf.Min(fans, 150);
            fans -= lost;
            if (lost > 0) Game.I.hud.Feed("TARAFTAR KAYBI  -" + lost, new Color(1f, 0.3f, 0.3f));
        }

        public void Finish(int place)
        {
            int bonus = Mathf.Max(0, (21 - place) * 40);
            points += bonus;
            fans += Mathf.RoundToInt(bonus * 0.5f);
        }
    }
}
