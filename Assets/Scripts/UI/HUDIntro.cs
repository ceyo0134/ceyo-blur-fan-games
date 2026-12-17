using UnityEngine;

namespace CeyoRush
{
    // Oyunun kendi acilis ekrani: siyahtan neon logo, hiz cizgileri, studyo adi. Dokununca atlanir.
    public partial class HUD
    {
        const float IntroDur = 3.6f;
        float introStart = -1f;
        bool introDone;


        // BCLUR "B" amblemi: egik, neon cizgilerden olusan B ve arkasinda hiz izi (Blur'un bulaniklik hissi). Kendi tasarimimiz.
        // GBegin/GEnd icinde cagrilir. (cx,cy) merkez, h yukseklik.
        static readonly float[][] BSeg =
        {
            new[]{0.10f,0.00f,0.10f,1.00f},
            new[]{0.10f,0.00f,0.48f,0.00f}, new[]{0.48f,0.00f,0.62f,0.10f}, new[]{0.62f,0.10f,0.62f,0.38f}, new[]{0.62f,0.38f,0.50f,0.50f}, new[]{0.50f,0.50f,0.10f,0.50f},
            new[]{0.50f,0.50f,0.68f,0.62f}, new[]{0.68f,0.62f,0.68f,0.88f}, new[]{0.68f,0.88f,0.54f,1.00f}, new[]{0.54f,1.00f,0.10f,1.00f},
        };

        void DrawLogoB(float cx, float cy, float h, float a)
        {
            Color top = new Color(0.25f, 0.9f, 1f), bot = new Color(1f, 0.3f, 0.72f);
            float ox = cx - h * 0.40f, oy = cy - h * 0.5f, sh = 0.16f;
            // hiz izi: soldan, sonuk
            float[] ys = { 0.22f, 0.5f, 0.78f };
            for (int i = 0; i < ys.Length; i++)
            {
                float yy = oy + ys[i] * h, x1 = ox + (0.10f + (1f - ys[i]) * sh - 0.04f) * h;
                for (int k = 0; k < 5; k++)
                {
                    float x0 = x1 - h * (0.18f + k * 0.17f), x2 = x1 - h * k * 0.17f;
                    Color c = Color.Lerp(top, bot, ys[i]); c.a = a * (0.75f - k * 0.15f);
                    Line(x0, yy, x2, yy, h * (0.055f - k * 0.006f), c);
                }
            }
            for (int pass = 0; pass < 2; pass++)
                foreach (var sg in BSeg)
                {
                    float x0 = ox + (sg[0] + (1f - sg[1]) * sh) * h, y0 = oy + sg[1] * h;
                    float x1 = ox + (sg[2] + (1f - sg[3]) * sh) * h, y1 = oy + sg[3] * h;
                    Color c = Color.Lerp(top, bot, (sg[1] + sg[3]) * 0.5f);
                    if (pass == 0) { c.a = a * 0.2f; Line(x0, y0, x1, y1, h * 0.2f, c); }
                    else { c = Color.Lerp(c, Color.white, 0.25f); c.a = a; Line(x0, y0, x1, y1, h * 0.115f, c); }
                }
        }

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
                Box(cx - bw * 0.5f, cy + 150 * s, bw, 5 * s, new Color(neon.r, neon.g, neon.b, a));
                Box(cx - bw * 0.35f, cy + 162 * s, bw * 0.7f, 3 * s, new Color(pink.r, pink.g, pink.b, a * 0.9f));
                DrawLogoB(cx, cy - 190 * s, 250 * s * (0.9f + 0.1f * reveal), a * reveal);
                GEnd();
            }
            float pop = 1f + Mathf.Clamp01(1f - (t - 0.3f) / 0.5f) * 0.18f;
            Italic(true);
            Color white = new Color(1f, 1f, 1f, a);
            GlowText(0, cy - 20 * s, W, 160 * s, "BCLUR", 104 * pop, white, TextAnchor.MiddleCenter);
            Text(0, cy + 178 * s, W, 50 * s, "CEYO STUDIO", 34, new Color(neon.r, neon.g, neon.b, a * Mathf.Clamp01((t - 0.9f) / 0.5f)), TextAnchor.MiddleCenter);
            Text(0, H - 90 * s, W, 40 * s, "YÜKLENİYOR", 22, new Color(1f, 1f, 1f, a * 0.5f * (0.6f + 0.4f * Mathf.Sin(t * 6f))), TextAnchor.MiddleCenter);
            Italic(false);
            return true;
        }
    }
}
