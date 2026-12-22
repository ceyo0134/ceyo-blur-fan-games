using System.Collections.Generic;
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

        // sira jetonu renkleri: 1 sari, 2 mavi, 3 turuncu, 4-5 kahverengi
        static Color RankCol(int r)
        {
            switch (r)
            {
                case 1: return new Color(1f, 0.82f, 0.2f);
                case 2: return new Color(0.25f, 0.62f, 1f);
                case 3: return new Color(1f, 0.52f, 0.12f);
                default: return new Color(0.56f, 0.34f, 0.2f);
            }
        }

        void RankToken(float cx, float cy, float r, int rank, float alpha, bool lit)
        {
            Color c = RankCol(rank);
            Circle(cx, cy, r + 2.5f * s, new Color(0, 0, 0, 0.6f * alpha), 24);
            if (lit) Circle(cx, cy, r + 6 * s, new Color(c.r, c.g, c.b, 0.35f), 24);
            Circle(cx, cy, r, new Color(c.r * 0.55f, c.g * 0.55f, c.b * 0.55f, alpha), 24);
            Circle(cx, cy - r * 0.12f, r * 0.82f, new Color(c.r, c.g, c.b, alpha), 24);
            Ring(cx, cy, r - 1.5f * s, r + 1.5f * s, new Color(1f, 0.95f, 0.8f, (lit ? 0.95f : 0.45f) * alpha), 28);
        }

        void Token(float cx, float cy, float r, bool filled, Color c)
        {
            Circle(cx, cy, r + 2 * s, new Color(0, 0, 0, 0.55f), 20);
            Circle(cx, cy, r, filled ? new Color(0.45f, 0.5f, 0.62f, 1f) : new Color(0.12f, 0.16f, 0.22f, 0.85f), 20);
            if (filled) Circle(cx, cy - r * 0.2f, r * 0.62f, new Color(0.16f, 0.2f, 0.34f, 1f), 18);
            Ring(cx, cy, r - 1.5f * s, r + 1.5f * s, filled ? new Color(0.82f, 0.88f, 1f, 0.9f) : new Color(1, 1, 1, 0.2f), 24);
        }

        // HUD panelleri: kullanicinin yapay zekayla urettigi tasarimdan yesil perdeden ayiklanmis dokular (Resources/UI)
        static readonly Dictionary<string, Texture2D> plateCache = new Dictionary<string, Texture2D>();
        static Texture2D Plate(string n)
        {
            if (!plateCache.TryGetValue(n, out var t)) { t = Resources.Load<Texture2D>("UI/hud_" + n); plateCache[n] = t; }
            return t;
        }
        // kaynak piksel birimi: 1 kaynak px = K ekran px
        float K { get { return 1.9f * s; } }

        void DrawPlate(string n, float x, float y, float k)
        {
            var t = Plate(n);
            if (t == null || !rep) return;
            GUI.DrawTexture(new Rect(x + ox, y + oy + (x - W * 0.5f) * roll, t.width * 0.5f * k, t.height * 0.5f * k), t, ScaleMode.StretchToFill, true);
        }

        // ------------------------------------------------------------ SOL UST: POZISYON, DAYANIKLILIK, SIRADAKI
        void DrawPosition(Car p)
        {
            float k = K, x = 26 * s, y = 28 * s;
            float yB = y + 82 * k, yC = y + 124 * k;
            bool tex = Plate("a") != null;
            int nextPlace = Mathf.Max(1, p.place - 1);
            if (rep)
            {
                if (tex) { DrawPlate("a", x, y, k); DrawPlate("b", x, yB, k); DrawPlate("c", x, yC, k); }
                GBegin();
                if (!tex) { SoftPanel(x, y, 162 * k, 78 * k, true); SoftPanel(x, yB, 162 * k, 38 * k, true); SoftPanel(x, yC, 162 * k, 54 * k, true); }
                // bes sira jetonu: 1 sari, 2 mavi, 3 turuncu, 4-5 kahverengi; bulundugun sira yanar
                for (int i = 0; i < 5; i++)
                {
                    bool mine = p.place == i + 1;
                    RankToken(x + (22.7f + 29f * i) * k, yB + 19.5f * k, (mine ? 14.5f : 12f) * k, i + 1, mine ? 1f : 0.55f, mine);
                }
                if (p.ShieldActive) Box(x + 8 * k, yB + 34 * k, 146 * k * Mathf.Clamp01(p.shieldTimer / 8f), 3 * s, new Color(0.4f, 0.75f, 1f));
                // siradaki hedef: onundeki arabanin sira jetonu
                RankToken(x + 20 * k, yC + 35 * k, 14 * k, nextPlace, 1f, true);
                GEnd();
            }
            Italic(true);
            Text(x + 12 * k, y + 1 * k, 140 * k, 20 * k, "POZİSYON", 25, Cyan);
            string pl = p.place.ToString();
            float big = 118;
            GlowText(x + 34 * k, y + 14 * k, 70 * k, 64 * k, pl, big, Color.white, TextAnchor.MiddleLeft);
            float off = (pl.Length * 0.55f * big) * s;
            Text(x + 34 * k + off + 4 * k, y + 38 * k, 70 * k, 36 * k, "/" + g.cars.Count, 46, new Color(0.8f, 0.9f, 1f));
            for (int i = 0; i < 5; i++)
                Text(x + (22.7f + 29f * i - 14f) * k, yB + 5.5f * k, 28 * k, 28 * k, (i + 1).ToString(), 24, new Color(0.08f, 0.08f, 0.12f), TextAnchor.MiddleCenter, false);
            Text(x + 10 * k, yC + 1 * k, 140 * k, 20 * k, "SIRADAKİ", 25, Cyan);
            Text(x + 6 * k, yC + 21 * k, 28 * k, 28 * k, nextPlace.ToString(), 26, new Color(0.08f, 0.08f, 0.12f), TextAnchor.MiddleCenter, false);
            Text(x + 42 * k, yC + 22 * k, 100 * k, 26 * k, p.place > 1 ? "HEDEF" : "LİDER", 30, new Color(0.85f, 0.95f, 1f));
            Italic(false);
        }

        // ------------------------------------------------------------ SAG UST: HARITA + TUR + HIZ, TARAFTAR, SURE
        void DrawLapPanel(Car p)
        {
            float k = K;
            float x = W - 26 * s - 162 * k, y = 28 * s, yE = y + 120 * k;
            bool tex = Plate("d") != null;
            float mcx = x + 64 * k, mcy = y + 58 * k, R = 52 * k;
            if (rep)
            {
                if (tex) { DrawPlate("d", x, y, k); DrawPlate("e", x, yE, k); }
                else { GBegin(); SoftPanel(x, y, 162 * k, 118 * k, false); SoftPanel(x, yE, 162 * k, 44 * k, false); Ring(mcx, mcy, R - 1 * s, R + 4 * s, Cyan, 56); GEnd(); }
            }
            DrawTrackMap(p, mcx, mcy, R);
            if (rep)
            {
                GBegin();
                // taraftar simgesi: uc kisi
                float fx = x + 130 * k, fy = yE + 23 * k;
                Circle(fx, fy - 6 * s, 7 * s, Cyan, 14); Circle(fx - 12 * s, fy - 2 * s, 5 * s, new Color(Cyan.r, Cyan.g, Cyan.b, 0.8f), 12); Circle(fx + 12 * s, fy - 2 * s, 5 * s, new Color(Cyan.r, Cyan.g, Cyan.b, 0.8f), 12);
                Quad(fx - 14 * s, fy + 14 * s, fx - 8 * s, fy + 3 * s, fx + 8 * s, fy + 3 * s, fx + 14 * s, fy + 14 * s, Cyan);
                GEnd();
            }
            Italic(true);
            float tx = x + 100 * k, tw = 54 * k;
            int lap = Mathf.Clamp(p.lap, 1, Game.TotalLaps);
            Text(tx - 10 * k, y + 3 * k, tw + 10 * k, 18 * k, "TUR", 22, Cyan, TextAnchor.MiddleRight);
            Text(tx - 10 * k, y + 20 * k, tw + 10 * k, 28 * k, lap + "/" + Game.TotalLaps, 42, Color.white, TextAnchor.MiddleRight);
            Text(tx - 10 * k, y + 70 * k, tw + 10 * k, 18 * k, "km/s", 22, Cyan, TextAnchor.MiddleRight);
            Text(tx - 10 * k, y + 87 * k, tw + 10 * k, 28 * k, Mathf.RoundToInt(p.Kmh).ToString("00"), 44, Color.white, TextAnchor.MiddleRight);
            Text(x + 8 * k, yE + 6 * k, 100 * k, 34 * k, displayedFans.ToString("N0"), 40, Color.white, TextAnchor.MiddleRight);
            float t = g.state == Game.State.Countdown ? 0 : g.raceTime;
            Text(x - 60 * k, yE + 46 * k, 214 * k, 18 * k, "SÜRE " + Clock(t) + (p.bestLap < 9999f ? "   EN İYİ " + Clock(p.bestLap) : ""), 19, new Color(0.85f, 0.95f, 1f), TextAnchor.MiddleRight);
            Italic(false);
        }
    }
}
