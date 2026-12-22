using UnityEngine;

namespace CeyoRush
{
    // Etkinlik gostergesi: kontrol noktasi suresi, yikim hedefleri. Ust ortada, pozisyon ve tur panelleri arasinda.
    public partial class HUD
    {
        int quickMode; bool quickHard;

        void DrawEventHud(Car p)
        {
            var ev = g.ev;
            if (ev == null || ev.mode == EventMode.Race || g.state == Game.State.Menu) return;
            Color c = ev.mode == EventMode.Checkpoint ? new Color(0.3f, 0.9f, 1f) : new Color(1f, 0.55f, 0.15f);
            float w = 460 * s, h = 150 * s, x = (W - w) * 0.5f, y = 26 * s;
            bool low = ev.timeLeft < 10f && g.state == Game.State.Race;
            Color tc = low && Mathf.Sin(Time.unscaledTime * 12f) > 0 ? new Color(1f, 0.25f, 0.2f) : Color.white;
            if (rep)
            {
                GBegin();
                Para(x, y, w, h, -18 * s, Dark);
                Para(x - 10 * s, y, 7 * s, h, -18 * s, c);
                Para(x + w + 4 * s, y, 7 * s, h, -18 * s, c);
                float f = ev.mode == EventMode.Destruction ? Mathf.Clamp01(ev.score / (float)Mathf.Max(1, ev.target)) : Mathf.Clamp01(ev.timeLeft / 30f);
                Box(x + 30 * s, y + h - 22 * s, (w - 60 * s) * f, 8 * s, A(c, 0.9f));
                GEnd();
            }
            Italic(true);
            Text(x, y + 6 * s, w, 32 * s, EventMode.Names[ev.mode], 24, c, TextAnchor.MiddleCenter);
            GlowText(x, y + 30 * s, w, 80 * s, Clock(ev.timeLeft).Substring(0, 5), 68, tc, TextAnchor.MiddleCenter);
            string sub = ev.mode == EventMode.Destruction ? "HEDEF  " + ev.score + " / " + ev.target : "KAPI  " + ev.gatesPassed;
            Text(x, y + 104 * s, w, 30 * s, sub, 26, Color.white, TextAnchor.MiddleCenter);
            Italic(false);
        }

        // Hizli yaris: TUR (yaris / kontrol noktasi / yikim) ve HARDCORE satirlari.
        void QuickEventRows(float x, float y, float w, float rh, float gap, Color tc)
        {
            int d = OptionRow(new Rect(x, y, w, rh), "TÜR", EventMode.Names[quickMode], tc);
            if (d != 0) quickMode = (quickMode + d + 3) % 3;
            d = OptionRow(new Rect(x, y + (rh + gap), w, rh), "HARDCORE", quickHard ? "AÇIK  (GÜÇSÜZ)" : "KAPALI", tc);
            if (d != 0) quickHard = !quickHard;
        }
    }
}
