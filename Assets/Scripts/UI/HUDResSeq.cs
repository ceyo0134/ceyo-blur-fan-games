using UnityEngine;

namespace CeyoRush
{
    // Yaris sonu animasyonlu sahne (Blur tarzi): 1) siralama ve isiklar  2) kazanilan taraftar + taraftar seviyesi cubugu.
    // Her seviye atlamada yeni arac acilir. Kariyer yarislarinda gosterilir, DEVAM ile ayrintili sonuc ekranina gecilir.
    public partial class HUD
    {
        object seqKey; int seqStage; float seqT; int seqLastLvl; float seqFlash;

        static float Ease(float t) { t = Mathf.Clamp01(t); return t * t * (3f - 2f * t); }

        void FanGlyph(float cx, float cy, float r, Color c)
        {
            Circle(cx, cy - r * 0.55f, r * 0.34f, c, 16);
            Circle(cx - r * 0.62f, cy - r * 0.1f, r * 0.24f, c, 14);
            Circle(cx + r * 0.62f, cy - r * 0.1f, r * 0.24f, c, 14);
            Circle(cx, cy + r * 0.42f, r * 0.62f, c, 18);
            Circle(cx, cy + r * 0.42f, r * 0.38f, new Color(c.r * 0.35f, c.g * 0.3f, c.b * 0.2f, c.a), 18);
        }

        bool DrawResultSequence()
        {
            var cr = g.careerResult;
            var p = g.player;
            if (cr == null || p == null) return false;
            if (seqKey != (object)cr) { seqKey = cr; seqStage = 0; seqT = 0; seqFlash = 0; seqLastLvl = 0; }
            if (seqStage >= 2) return false;
            if (rep) { seqT += Time.unscaledDeltaTime; seqFlash = Mathf.Max(0, seqFlash - Time.unscaledDeltaTime); }

            if (rep)
            {
                GBegin();
                Box(0, 0, W, H, new Color(0.005f, 0.01f, 0.03f, 0.78f));
                float bar = 120 * s;
                Box(0, 0, W, bar, new Color(0, 0, 0, 0.55f)); Box(0, H - bar, W, bar, new Color(0, 0, 0, 0.55f));
                Box(0, H * 0.46f - 2 * s, W, 3 * s, new Color(0.55f, 0.8f, 1f, 0.22f));
                Box(0, H * 0.74f - 2 * s, W, 3 * s, new Color(0.55f, 0.8f, 1f, 0.22f));
                GEnd();
            }

            float cx = W * 0.5f;
            string trackName = TrackDef.All[Mathf.Clamp(g.cfg.track, 0, TrackDef.All.Length - 1)].name;
            string evName = g.cfg.Career ? Career.Tiers[g.cfg.tier].events[g.cfg.ev].name : "";
            bool done = false;

            if (seqStage == 0)
            {
                // ---------- 1) siralama ve isiklar
                Italic(true);
                Text(0, 24 * s, W, 50 * s, evName.Length > 0 ? evName : trackName, 38, Color.white, TextAnchor.MiddleCenter);
                Italic(false);
                Text(0, 70 * s, W, 34 * s, trackName, 22, new Color(0.55f, 0.8f, 1f), TextAnchor.MiddleCenter);

                bool pod = p.place <= 3;
                Color tc = p.place == 1 ? new Color(1f, 0.8f, 0.25f) : (pod ? new Color(0.35f, 0.9f, 1f) : Accent2);
                float a0 = Ease(seqT / 0.5f);
                Italic(true);
                Text(0, 126 * s, W, 40 * s, "SIRALAMA", 24, A(new Color(0.8f, 0.86f, 1f), a0), TextAnchor.MiddleCenter);
                Text(0, 150 * s, W, 170 * s, p.place + "/" + g.cars.Count, 150, A(tc, a0), TextAnchor.MiddleCenter);
                Italic(false);

                string[] ln = { "İLK 3", g.cfg.boss != null ? "LİDERİ GEÇ" : "TARAFTAR HEDEFİ", "BİRİNCİ" };
                string[] sub =
                {
                    p.place + ". sıra",
                    g.cfg.boss != null ? (cr.bossWon || (cr.newMask & 2) != 0 ? "Lider geçildi" : "Lider geçilemedi") : (g.cfg.fanTarget > 0 ? g.cfg.fanTarget.ToString("N0") + " taraftar hedefi" : "Taraftar kazan"),
                    p.place == 1 ? "Birinci oldun" : "Birinci ol",
                };
                Color[] on = { new Color(0.35f, 0.8f, 1f), g.cfg.boss != null ? new Color(1f, 0.35f, 0.55f) : new Color(1f, 0.8f, 0.25f), new Color(1f, 0.88f, 0.35f) };
                float cw = 340 * s, gap = 40 * s, x0 = cx - (3 * cw + 2 * gap) * 0.5f, cy0 = H * 0.5f;
                for (int k = 0; k < 3; k++)
                {
                    float t0 = 0.7f + k * 0.35f;
                    float a = Ease((seqT - t0) / 0.4f);
                    if (a <= 0) continue;
                    float x = x0 + k * (cw + gap);
                    bool lit = (cr.newMask & (1 << k)) != 0;
                    if (rep)
                    {
                        GBegin();
                        Box(x, cy0, cw, 40 * s, new Color(0.05f, 0.14f, 0.32f, 0.85f * a));
                        Box(x, cy0, cw, 3 * s, A(on[k], 0.9f * a));
                        float lx = x + cw * 0.5f, ly = cy0 + 130 * s;
                        float pulse = lit ? 1f + 0.12f * Mathf.Sin(Time.unscaledTime * 5f) : 1f;
                        if (lit) Circle(lx, ly, 62 * s * pulse * a, A(on[k], 0.28f * a), 28);
                        Circle(lx, ly, 42 * s * a, lit ? A(on[k], a) : new Color(0.5f, 0.55f, 0.65f, 0.3f * a), 28);
                        Ring(lx, ly, 35 * s * a, 42 * s * a, new Color(1, 1, 1, (lit ? 0.85f : 0.2f) * a), 28);
                        GEnd();
                    }
                    Text(x, cy0, cw, 40 * s, ln[k], 20, A(on[k], a), TextAnchor.MiddleCenter);
                    Text(x, cy0 + 188 * s, cw, 34 * s, sub[k], 20, A(lit ? Color.white : new Color(0.7f, 0.75f, 0.85f), a), TextAnchor.MiddleCenter);
                    if (k == 1 && g.cfg.boss == null && g.cfg.fanTarget > 0)
                        Text(x, cy0 + 216 * s, cw, 34 * s, g.score.fans.ToString("N0") + " taraftar kazanıldı", 20, A(new Color(1f, 0.8f, 0.3f), a), TextAnchor.MiddleCenter);
                }
                Text(0, H * 0.86f - 20 * s, W, 40 * s, g.score.points.ToString("N0") + " PUAN", 28, A(Color.white, Ease((seqT - 1.9f) / 0.4f)), TextAnchor.MiddleCenter);
                done = seqT > 2.4f;
            }
            else
            {
                // ---------- 2) kazanilan taraftar ve seviye cubugu
                int earned = Mathf.Max(0, cr.fansEarned);
                int before = Mathf.Max(0, Career.fans - earned);
                float tFill = Ease((seqT - 1.0f) / 3.4f);
                int shown = before + Mathf.RoundToInt(earned * tFill);
                float prog; int into, need;
                int lvl = Career.LevelAt(shown, out prog, out into, out need);
                float p0; int i0, n0;
                int lvl0 = Career.LevelAt(before, out p0, out i0, out n0);
                if (seqLastLvl == 0) seqLastLvl = lvl0;
                if (lvl != seqLastLvl) { seqLastLvl = lvl; seqFlash = 1.4f; }

                Color gold = new Color(1f, 0.78f, 0.2f);
                float a0 = Ease(seqT / 0.5f);
                if (rep) { GBegin(); FanGlyph(cx, H * 0.17f, 44 * s, A(gold, a0)); GEnd(); }
                Italic(true);
                Text(0, H * 0.17f + 44 * s, W, 40 * s, "KAZANILAN TARAFTAR", 28, A(gold, a0), TextAnchor.MiddleCenter);
                Text(0, H * 0.17f + 82 * s, W, 70 * s, Mathf.RoundToInt(earned * Mathf.Clamp01(seqT / 1.2f)).ToString("N0"), 58, A(Color.white, a0), TextAnchor.MiddleCenter);
                Italic(false);

                float bw = Mathf.Min(W * 0.62f, 1100 * s), bx = cx - bw * 0.5f, by = H * 0.56f, bh = 44 * s;
                float a1 = Ease((seqT - 0.5f) / 0.5f);
                Italic(true);
                if (rep) { GBegin(); FanGlyph(bx + 22 * s, by - 34 * s, 22 * s, A(gold, a1)); GEnd(); }
                Text(bx + 52 * s, by - 62 * s, bw, 56 * s, "TARAFTAR SEVİYESİ " + lvl, 40, A(Color.white, a1));
                Italic(false);
                if (rep)
                {
                    GBegin();
                    Box(bx - 3 * s, by - 3 * s, bw + 6 * s, bh + 6 * s, new Color(0.7f, 0.65f, 1f, 0.35f * a1));
                    Box(bx, by, bw, bh, new Color(0.08f, 0.06f, 0.2f, 0.92f * a1));
                    Color pc = Color.Lerp(new Color(0.5f, 0.35f, 0.95f), new Color(0.75f, 0.55f, 1f), 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 4f));
                    GradBox(bx, by, Mathf.Max(8 * s, bw * prog), bh, A(pc, a1), A(new Color(0.32f, 0.2f, 0.7f), a1));
                    if (seqFlash > 0) Box(bx, by, bw, bh, new Color(1, 1, 1, 0.5f * Mathf.Clamp01(seqFlash)));
                    GEnd();
                }
                Text(bx, by + bh + 6 * s, bw * 0.5f, 34 * s, shown.ToString("N0") + " Taraftar", 22, A(Color.white, a1));
                Text(bx + bw * 0.4f, by + bh + 6 * s, bw * 0.6f, 34 * s, (need - into).ToString("N0") + " → SEVİYE " + (lvl + 1), 22, A(Color.white, a1), TextAnchor.MiddleRight);

                // sonraki arac odulu
                int nextCar = -1; int nextNeed = int.MaxValue;
                for (int i = 0; i < CarModel.All.Length && i < Career.CarFans.Length; i++)
                    if (Career.CarFans[i] > shown && Career.CarFans[i] < nextNeed) { nextNeed = Career.CarFans[i]; nextCar = i; }
                if (nextCar >= 0)
                    Text(bx, by + bh + 52 * s, bw, 34 * s, "SONRAKİ ARAÇ: " + CarModel.All[nextCar].name + "  (Seviye " + Career.CarLevel(nextCar) + ")", 20, A(new Color(0.65f, 0.85f, 1f), a1));

                // seviye atlama / odul
                float yy = by + bh + 110 * s;
                if (lvl > lvl0 && seqFlash > 0 || (lvl > lvl0 && tFill >= 1f))
                    Text(0, yy, W, 44 * s, "SEVİYE ATLADIN!  " + lvl0 + " → " + lvl, 30, new Color(0.45f, 1f, 0.55f, Mathf.Clamp01(0.4f + seqFlash)), TextAnchor.MiddleCenter);
                if (tFill >= 1f)
                {
                    if (cr.unlockedCars.Length > 0) Text(0, yy + 46 * s, W, 40 * s, "YENİ ARAÇ: " + cr.unlockedCars, 26, new Color(0.45f, 1f, 0.55f), TextAnchor.MiddleCenter);
                    if (cr.bossWon) Text(0, yy + 88 * s, W, 40 * s, "LİDER YENİLDİ!", 26, new Color(1f, 0.45f, 0.6f), TextAnchor.MiddleCenter);
                    if (cr.tierUnlocked) Text(0, yy + 126 * s, W, 40 * s, "YENİ LİG AÇILDI!", 26, new Color(1f, 0.85f, 0.35f), TextAnchor.MiddleCenter);
                }
                done = tFill >= 1f;
            }

            float bww = 380 * s, bhh = 76 * s;
            if (Button(new Rect(W - bww - 60 * s, H - bhh - 24 * s, bww, bhh), done ? "DEVAM" : "ATLA", true))
            {
                if (!done) seqT = seqStage == 0 ? 2.6f : 5f;
                else { seqStage++; seqT = 0; seqFlash = 0; seqLastLvl = 0; }
            }
            return true;
        }
    }
}
