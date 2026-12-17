using UnityEngine;

namespace CeyoRush
{
    // Oyunun kendi acilis ekrani: siyahtan neon logo, hiz cizgileri, studyo adi. Dokununca atlanir.
    public partial class HUD
    {
        const float IntroDur = 3.6f;
        float introStart = -1f;
        bool introDone;

        // Acilis calisiyorsa cizer ve true doner.
        bool DrawIntro()
        {
            if (introDone) return false;
            if (introStart < 0) introStart = Time.unscaledTime;
            float t = Time.unscaledTime - introStart;
            var e = Event.current;
            if (t > 0.5f && (e.type == EventType.MouseDown || (e.type == EventType.KeyDown && e.keyCode != KeyCode.None))) t = IntroDur;
            if (t >= IntroDur) { introDone = true; return false; }

            float fadeIn = Mathf.Clamp01(t / 0.5f), fadeOut = Mathf.Clamp01((IntroDur - t) / 0.6f);
            float a = Mathf.Min(fadeIn, fadeOut);
            float cx = W * 0.5f, cy = H * 0.5f;
            Color neon = new Color(0.25f, 0.85f, 1f), pink = new Color(1f, 0.3f, 0.7f);
            if (rep)
            {
                GBegin();
                Box(0, 0, W, H, new Color(0.01f, 0.015f, 0.04f, 1f));
                // hiz cizgileri: ortadan disa dogru akan neon cizgiler
                for (int i = 0; i < 26; i++)
                {
                    float seed = i * 12.9898f;
                    float yy = (Mathf.Sin(seed) * 0.5f + 0.5f) * H;
                    float spd = 0.7f + (Mathf.Cos(seed * 1.7f) * 0.5f + 0.5f) * 1.4f;
                    float len = (160 + (i % 5) * 90) * s;
                    float xx = ((t * spd * 0.9f + (Mathf.Sin(seed * 2.3f) * 0.5f + 0.5f)) % 1.2f) * (W + 400 * s) - 200 * s;
                    Color c = (i % 3 == 0 ? pink : neon);
                    Box(xx, yy, len, 3 * s, new Color(c.r, c.g, c.b, 0.55f * a));
                    Box(xx + len * 0.6f, yy - 1 * s, len * 0.4f, 5 * s, new Color(c.r, c.g, c.b, 0.9f * a));
                }
                // logo cizgileri
                float reveal = Mathf.SmoothStep(0, 1, Mathf.Clamp01((t - 0.3f) / 0.9f));
                float bw = 760 * s * reveal;
                Box(cx - bw * 0.5f, cy + 92 * s, bw, 5 * s, new Color(neon.r, neon.g, neon.b, a));
                Box(cx - bw * 0.35f, cy + 104 * s, bw * 0.7f, 3 * s, new Color(pink.r, pink.g, pink.b, a * 0.9f));
                GEnd();
            }
            float pop = 1f + Mathf.Clamp01(1f - (t - 0.3f) / 0.5f) * 0.18f;
            Italic(true);
            Color white = new Color(1f, 1f, 1f, a);
            GlowText(0, cy - 150 * s, W, 220 * s, "BCLUR", 150 * pop, white, TextAnchor.MiddleCenter);
            Text(0, cy + 120 * s, W, 50 * s, "CEYO STUDIO", 34, new Color(neon.r, neon.g, neon.b, a * Mathf.Clamp01((t - 0.9f) / 0.5f)), TextAnchor.MiddleCenter);
            Text(0, H - 90 * s, W, 40 * s, "YÜKLENİYOR", 22, new Color(1f, 1f, 1f, a * 0.5f * (0.6f + 0.4f * Mathf.Sin(t * 6f))), TextAnchor.MiddleCenter);
            Italic(false);
            return true;
        }
    }
}
