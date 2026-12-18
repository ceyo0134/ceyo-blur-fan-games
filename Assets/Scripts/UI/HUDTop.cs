using UnityEngine;

namespace CeyoRush
{
    // Ust HUD: sol blok (pozisyon, dayaniklilik jetonlari, siradaki hedef), sag blok (yuvarlak harita, tur, hiz, taraftar).
    public partial class HUD
    {
        static readonly Color Cyan = new Color(0.2f, 0.85f, 1f, 1f);
        static readonly Color PanelA = new Color(0.02f, 0.2f, 0.16f, 0.92f);
        static readonly Color PanelB = new Color(0.02f, 0.1f, 0.1f, 0.0f);

        // koyu yesil-camgobegi, sag/soldan solan panel + ince cyan ust cizgi
        void SoftPanel(float x, float y, float w, float h, bool fadeRight)
        {
            Color l = fadeRight ? PanelA : PanelB, r = fadeRight ? PanelB : PanelA;
            GL.Color(l); V(x, y); GL.Color(r); V(x + w, y); GL.Color(r); V(x + w, y + h); GL.Color(l); V(x, y + h);
            Line(x, y, x + w, y, 2 * s, new Color(Cyan.r, Cyan.g, Cyan.b, 0.35f));
        }

        void Token(float cx, float cy, float r, bool filled, Color c)
        {
            Circle(cx, cy, r + 2 * s, new Color(0, 0, 0, 0.55f), 20);
            Circle(cx, cy, r, filled ? new Color(0.45f, 0.5f, 0.62f, 1f) : new Color(0.12f, 0.16f, 0.22f, 0.85f), 20);
            if (filled) Circle(cx, cy - r * 0.2f, r * 0.62f, new Color(0.16f, 0.2f, 0.34f, 1f), 18);
            Ring(cx, cy, r - 1.5f * s, r + 1.5f * s, filled ? new Color(0.82f, 0.88f, 1f, 0.9f) : new Color(1, 1, 1, 0.2f), 24);
        }

        // ------------------------------------------------------------ SOL UST: POZISYON, DAYANIKLILIK, SIRADAKI
        void DrawPosition(Car p)
        {
            float x = 26 * s, y = 28 * s, w = 300 * s;
            float hA = 128 * s, hB = 50 * s, hC = 78 * s, gap = 8 * s;
            float yB = y + hA + gap, yC = yB + hB + gap;
            int nextPlace = Mathf.Max(1, p.place - 1);
            if (rep)
            {
                GBegin();
                SoftPanel(x, y, w, hA, true);
                SoftPanel(x, yB, w, hB, true);
                SoftPanel(x, yC, w, hC, true);
                // dayaniklilik: bes jeton
                float hp = p.Health01;
                bool low = hp <= 0.25f && Mathf.Sin(Time.unscaledTime * 12f) > 0;
                for (int i = 0; i < 5; i++)
                {
                    bool on = hp * 5f > i + 0.001f;
                    Token(x + 28 * s + i * 40 * s, yB + hB * 0.5f, 15 * s, on && !low, Color.white);
                }
                if (p.ShieldActive) Box(x + 8 * s, yB + hB - 4 * s, (w - 16 * s) * Mathf.Clamp01(p.shieldTimer / 8f), 3 * s, new Color(0.4f, 0.75f, 1f));
                // sirada hedef: turuncu jeton
                Circle(x + 30 * s, yC + 49 * s, 17 * s, new Color(0, 0, 0, 0.55f), 24);
                Circle(x + 30 * s, yC + 49 * s, 15 * s, new Color(1f, 0.55f, 0.15f), 24);
                Ring(x + 30 * s, yC + 49 * s, 13.5f * s, 16.5f * s, new Color(1f, 0.85f, 0.5f), 24);
                GEnd();
            }
            Italic(true);
            Text(x + 14 * s, y + 6 * s, 260 * s, 28 * s, "POZİSYON", 24, Cyan);
            string pl = p.place.ToString();
            float big = 92;
            GlowText(x + 36 * s, y + 20 * s, 150 * s, 110 * s, pl, big, Color.white, TextAnchor.MiddleLeft);
            float off = (pl.Length * 0.56f * big + 14) * s;
            Text(x + 36 * s + off, y + 56 * s, 140 * s, 70 * s, "/" + g.cars.Count, 44, new Color(0.8f, 0.9f, 1f));
            Text(x + 14 * s, yC + 6 * s, 260 * s, 26 * s, "SIRADAKİ", 22, Cyan);
            Text(x + 20 * s, yC + 24 * s, 24 * s, 50 * s, "B", 20, Color.white, TextAnchor.MiddleCenter);
            Text(x + 60 * s, yC + 24 * s, 200 * s, 50 * s, p.place > 1 ? nextPlace + "." : "—", 36, Color.white);
            Italic(false);
        }

        // ------------------------------------------------------------ SAG UST: HARITA + TUR + HIZ, TARAFTAR, SURE
        void DrawLapPanel(Car p)
        {
            float w = 316 * s, hD = 170 * s, hE = 56 * s, gap = 8 * s;
            float x = W - w - 26 * s, y = 28 * s, yE = y + hD + gap;
            float R = 66 * s, mcx = x + 20 * s + R, mcy = y + hD * 0.5f;
            if (rep)
            {
                GBegin();
                SoftPanel(x, y, w, hD, false);
                SoftPanel(x, yE, w, hE, false);
                GEnd();
                GBegin();
                // harita halkasi (cyan)
                Circle(mcx, mcy, R + 8 * s, new Color(Cyan.r, Cyan.g, Cyan.b, 0.25f), 40);
                GEnd();
            }
            DrawTrackMap(p, mcx, mcy, R);
            if (rep)
            {
                GBegin();
                Ring(mcx, mcy, R - 1 * s, R + 4 * s, Cyan, 56);
                // taraftar simgesi: uc kisi
                float fx = x + w - 44 * s, fy = yE + hE * 0.5f;
                Circle(fx, fy - 6 * s, 7 * s, Cyan, 14); Circle(fx - 12 * s, fy - 2 * s, 5 * s, new Color(Cyan.r, Cyan.g, Cyan.b, 0.8f), 12); Circle(fx + 12 * s, fy - 2 * s, 5 * s, new Color(Cyan.r, Cyan.g, Cyan.b, 0.8f), 12);
                Quad(fx - 14 * s, fy + 14 * s, fx - 8 * s, fy + 3 * s, fx + 8 * s, fy + 3 * s, fx + 14 * s, fy + 14 * s, Cyan);
                GEnd();
            }
            Italic(true);
            float tx = mcx + R + 14 * s, tw = x + w - tx - 8 * s;
            int lap = Mathf.Clamp(p.lap, 1, Game.TotalLaps);
            Text(tx, y + 8 * s, tw, 22 * s, "TUR", 20, Cyan, TextAnchor.MiddleRight);
            Text(tx, y + 26 * s, tw, 44 * s, lap + " / " + Game.TotalLaps, 34, Color.white, TextAnchor.MiddleRight);
            Text(tx, y + hD - 72 * s, tw, 22 * s, "km/s", 20, Cyan, TextAnchor.MiddleRight);
            Text(tx, y + hD - 52 * s, tw, 46 * s, Mathf.RoundToInt(p.Kmh).ToString("00"), 38, Color.white, TextAnchor.MiddleRight);
            Text(x + 12 * s, yE, w - 90 * s, hE, displayedFans.ToString("N0"), 34, Color.white, TextAnchor.MiddleRight);
            float t = g.state == Game.State.Countdown ? 0 : g.raceTime;
            Text(x, yE + hE + 8 * s, w, 26 * s, "SÜRE " + Clock(t) + (p.bestLap < 9999f ? "   EN İYİ " + Clock(p.bestLap) : ""), 18, new Color(0.85f, 0.95f, 1f), TextAnchor.MiddleRight);
            Italic(false);
        }
    }
}
