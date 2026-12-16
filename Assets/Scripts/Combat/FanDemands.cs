using UnityEngine;

namespace CeyoRush
{
    // Taraftar istekleri: yaris sirasinda beliren kisa sureli gorevler ("15 sn icinde fuzeyle vur" gibi).
    // Basarilirsa buyuk taraftar odulu; sure biterse kaybolur. Ayrica ezeli rakip takibi.
    public class FanDemands
    {
        public enum Kind { HitWith, Drift, Overtake, Takedown, Pickup, KnockOff, Clean }

        public bool active;
        public Kind kind;
        public PowerType power;
        public int target, progress;
        public float timeLeft, duration;
        public string text;
        public Color col;
        public int reward;
        public float doneFlash, failFlash;
        public int completed;
        float cooldown = 18f;
        float cleanT;

        // ezeli rakip: oyuncuya en cok saldiran rakip
        public Car nemesis;
        readonly int[] hitsOnPlayer = new int[16];

        public void Clear()
        {
            active = false; cooldown = 18f; completed = 0; doneFlash = failFlash = 0; nemesis = null;
            for (int i = 0; i < hitsOnPlayer.Length; i++) hitsOnPlayer[i] = 0;
        }

        public void Tick(float dt, bool racing, Game g)
        {
            doneFlash = Mathf.Max(0, doneFlash - dt);
            failFlash = Mathf.Max(0, failFlash - dt);
            if (!racing || g.player == null || g.player.finished) { active = false; return; }
            if (!active)
            {
                cooldown -= dt;
                if (cooldown <= 0) Start(g);
                return;
            }
            timeLeft -= dt;
            if (kind == Kind.Clean)
            {
                cleanT += dt;
                progress = Mathf.FloorToInt(cleanT);
                if (progress >= target) Done(g);
            }
            if (active && timeLeft <= 0)
            {
                active = false; failFlash = 1.2f; cooldown = Random.Range(14f, 22f);
                g.hud.Warn("İSTEK KAÇTI", new Color(1f, 0.5f, 0.4f), 1.2f);
            }
        }

        void Start(Game g)
        {
            int r = Random.Range(0, 7);
            if (r == (int)Kind.Takedown) r = (int)Kind.HitWith;   // gucler patlatmaz: imha istegi yok
            kind = (Kind)r; progress = 0; cleanT = 0;
            switch (kind)
            {
                case Kind.HitWith:
                    PowerType[] ps = { PowerType.Missile, PowerType.Bolt, PowerType.Shock, PowerType.Mine, PowerType.Wave };
                    power = ps[Random.Range(0, ps.Length)];
                    target = power == PowerType.Bolt ? 2 : 1;
                    text = PowerInfo.Name(power) + " İLE " + target + " İSABET";
                    col = PowerInfo.Col(power); duration = 25f; reward = 260 + target * 60; break;
                case Kind.Drift:
                    target = Random.Range(3, 6); text = target + " SN DRİFT AT";
                    col = new Color(1f, 0.82f, 0.3f); duration = 22f; reward = 220 + target * 30; break;
                case Kind.Overtake:
                    target = Random.Range(2, 4); text = target + " RAKİBİ SOLLA";
                    col = new Color(0.8f, 0.9f, 1f); duration = 25f; reward = 240; break;
                case Kind.Takedown:
                    target = 1; text = "BİR RAKİBİ İMHA ET";
                    col = new Color(1f, 0.3f, 0.25f); duration = 35f; reward = 450; break;
                case Kind.Pickup:
                    target = 3; text = "3 GÜÇ TOPLA";
                    col = new Color(0.4f, 1f, 0.6f); duration = 22f; reward = 200; break;
                case Kind.KnockOff:
                    target = 1; text = "BİR RAKİBİ PİSTTEN SAVUR";
                    col = new Color(1f, 0.6f, 0.2f); duration = 30f; reward = 320; break;
                default:
                    target = 12; text = "12 SN HASAR ALMADAN SÜR";
                    col = new Color(0.4f, 0.8f, 1f); duration = 20f; reward = 230; break;
            }
            timeLeft = duration; active = true;
            g.hud.Warn("TARAFTAR İSTEĞİ!", col, 1.6f);
            Sfx.Play2D(Sfx.Beep, 0.7f, 1.4f);
        }

        void Add(int n)
        {
            if (!active) return;
            progress += n;
            if (progress >= target) Done(Game.I);
        }

        void Done(Game g)
        {
            active = false; completed++; doneFlash = 1.4f;
            cooldown = Random.Range(12f, 20f);
            g.score.FanDemandDone(text, reward + completed * 40);
            Sfx.Play2D(Sfx.Fanfare, 0.6f, 1.2f);
        }

        // ---- olaylar (Score ve Car cagirir)
        public void OnHit(PowerType p) { if (active && kind == Kind.HitWith && p == power) Add(1); }
        public void OnDrift(float t) { if (active && kind == Kind.Drift) { progress = Mathf.Max(progress, Mathf.FloorToInt(t)); if (progress >= target) Done(Game.I); } }
        public void OnOvertake() { if (active && kind == Kind.Overtake) Add(1); }
        public void OnTakedown() { if (active && kind == Kind.Takedown) Add(1); }
        public void OnPickup() { if (active && kind == Kind.Pickup) Add(1); }
        public void OnKnockOff() { if (active && kind == Kind.KnockOff) Add(1); }
        public void OnPlayerDamaged(Car source, bool weapon)
        {
            if (active && kind == Kind.Clean) cleanT = 0;
            if (!weapon || source == null || source.isPlayer) return;
            int id = Mathf.Clamp(source.id, 0, hitsOnPlayer.Length - 1);
            hitsOnPlayer[id]++;
            if (hitsOnPlayer[id] >= 3 && (nemesis == null || hitsOnPlayer[id] > hitsOnPlayer[Mathf.Clamp(nemesis.id, 0, 15)]) && nemesis != source)
            {
                nemesis = source;
                Game.I.hud.Warn("EZELİ RAKİP: " + source.driverName, new Color(1f, 0.15f, 0.2f), 2.2f);
            }
        }
    }
}
