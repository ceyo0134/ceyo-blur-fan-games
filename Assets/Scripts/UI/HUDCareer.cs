using UnityEngine;

namespace CeyoRush
{
    // Kariyer: lig kartlari karuseli (her kartta lider) -> lig ekrani (etap listesi + liderin sartlari).
    public partial class HUD
    {
        float careerSelF;
        int leagueEv;

        // ------------------------------------------------------------ lig kartlari
        void DrawCareerCarousel()
        {
            MenuBackdrop(true);
            int n = Career.Tiers.Length;
            careerTier = Mathf.Clamp(careerTier, 0, n - 1);
            if (rep) careerSelF = Mathf.Lerp(careerSelF, careerTier, 1f - Mathf.Exp(-10f * Time.unscaledDeltaTime));
            Color sc = Career.Neon[careerTier];
            Swoosh(sc);

            float cw = 470 * s, ch = 400 * s, baseX = W * 0.3f, cy = H * 0.53f;
            var e = Event.current;
            int hit = -1;
            // sagdan sola ciz (secili en ustte)
            for (int i = n - 1; i >= 0; i--)
            {
                float d = i - careerSelF;
                if (d < -1.2f) continue;
                float ad = Mathf.Abs(d);
                float k = Mathf.Clamp01(ad / 3f);
                float scl = d < 0 ? 1f - 0.25f * ad : 1f - 0.42f * k;
                float al = d < 0 ? Mathf.Clamp01(1f + d) * 0.7f : 1f - 0.45f * k;
                float x = d < 0 ? baseX + d * cw * 0.9f : baseX + d * cw * 0.6f + Mathf.Clamp01(d) * cw * 0.28f;
                float w = cw * scl, h = ch * scl;
                Rect r = new Rect(x - w * 0.5f, cy - h * 0.5f + (1 - scl) * 40 * s, w, h);
                LeagueCard(i, r, al, i == careerTier);
                if (e.type == EventType.MouseDown && r.Contains(e.mousePosition) && hit < 0 && ad < 3.2f) hit = i;
            }
            if (hit >= 0)
            {
                if (hit == careerTier) OpenLeague(hit);
                else { careerTier = hit; Sfx.Play2D(Sfx.Click, 0.5f, 1.2f); }
                e.Use();
            }
            var tier = Career.Tiers[careerTier];
            bool open = careerTier <= Career.unlockedTier;
            Italic(true);
            Text(0, H - 150 * s, W, 44 * s, open ? (careerTier + 1) + ". " + tier.name + "   •   LİDER: " + tier.boss.name : "KİLİTLİ  •  önce " + Career.Tiers[careerTier - 1].boss.name + " adlı lideri yen",
                 26, open ? Color.white : new Color(1f, 0.5f, 0.45f), TextAnchor.MiddleCenter);
            Italic(false);
            if (Button(new Rect(60 * s, H - 150 * s, 240 * s, 64 * s), "GERİ")) menuScreen = Screen2.Main;
            Footer("SOL / SAĞ  LİG SEÇ        ENTER / DOKUN  GİR        ESC  GERİ");
        }

        void OpenLeague(int t)
        {
            if (t > Career.unlockedTier) { Sfx.Play2D(Sfx.Click, 0.6f, 0.6f); return; }
            careerTier = t;
            leagueEv = 0;
            for (int i = 0; i < 4; i++) if (Career.Count(Career.Lights(t, i)) < 3) { leagueEv = i; break; }
            if (Career.BossOpen(t) && !Career.BossBeaten(t)) leagueEv = 4;
            menuScreen = Screen2.League;
            Sfx.Play2D(Sfx.Click, 0.8f, 1f);
        }

        // arka planda parlayan kavisli serit
        void Swoosh(Color c)
        {
            if (!rep) return;
            GBegin();
            float t = Time.unscaledTime * 0.25f;
            Vector2 prev = Vector2.zero;
            for (int i = 0; i <= 48; i++)
            {
                float u = i / 48f;
                float x = Mathf.Lerp(-0.05f, 0.92f, u) * W;
                float y = H * (0.55f - 0.32f * Mathf.Sin(u * Mathf.PI * 0.9f) + 0.03f * Mathf.Sin(u * 9f + t * 6f));
                Vector2 p = new Vector2(x, y);
                if (i > 0)
                {
                    float a = Mathf.Sin(u * Mathf.PI);
                    Line(prev.x, prev.y, p.x, p.y, 16 * s, A(c, 0.08f * a));
                    Line(prev.x, prev.y, p.x, p.y, 5 * s, A(c, 0.35f * a));
                    Line(prev.x, prev.y, p.x, p.y, 1.6f * s, new Color(1, 1, 1, 0.6f * a));
                }
                prev = p;
            }
            GEnd();
        }

        void LeagueCard(int t, Rect r, float al, bool sel)
        {
            var tier = Career.Tiers[t];
            bool open = t <= Career.unlockedTier;
            Color nc = open ? Career.Neon[t] : new Color(0.5f, 0.55f, 0.65f);
            float pulse = sel ? 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 3f) : 0f;
            Rect pic = new Rect(r.x + r.width * 0.05f, r.y + r.height * 0.2f, r.width * 0.9f, r.height * 0.58f);
            if (rep)
            {
                GBegin();
                // parlama ve govde
                for (int k = 4; k >= 1; k--) { float e = k * 8 * s; Box(r.x - e, r.y - e, r.width + 2 * e, r.height + 2 * e, A(nc, al * (0.05f + 0.06f * pulse) / k)); }
                GradBox(r.x, r.y, r.width, r.height, new Color(0.06f, 0.1f, 0.25f, 0.85f * al), new Color(0.02f, 0.04f, 0.12f, 0.92f * al));
                Box(r.x, r.yMax - 6 * s, r.width, 6 * s, A(nc, al * (sel ? 1f : 0.6f)));
                Frame(r.x, r.y, r.width, r.height, (sel ? 3f : 1.5f) * s, A(nc, al * (sel ? 0.95f : 0.45f)));
                // portre alani
                if (open)
                {
                    GradBox(pic.x, pic.y, pic.width, pic.height, A(nc, al * 0.45f), new Color(0.02f, 0.03f, 0.08f, al));
                    Bursts(pic, nc, al, t);
                    Silhouette(pic.center.x, pic.yMax, pic.height * 0.78f, tier.boss.color, nc, al);
                }
                else
                {
                    GradBox(pic.x, pic.y, pic.width, pic.height, new Color(0.25f, 0.25f, 0.28f, al), new Color(0.05f, 0.05f, 0.06f, al));
                    Silhouette(pic.center.x, pic.yMax, pic.height * 0.78f, new Color(0.03f, 0.03f, 0.04f), new Color(0.3f, 0.3f, 0.33f), al);
                    LockIcon(pic.x + pic.width * 0.08f, pic.yMax + r.height * 0.11f, 18 * s * (r.width / (470 * s)), A(new Color(1f, 0.3f, 0.35f), al));
                }
                Frame(pic.x, pic.y, pic.width, pic.height, 1.5f * s, new Color(1, 1, 1, 0.15f * al));
                GEnd();
            }
            float fs = r.width / (470 * s);
            // ust baslik (iki satir, parlayan)
            string[] words = tier.name.Split(' ');
            string l1 = words[0], l2 = words.Length > 1 ? string.Join(" ", words, 1, words.Length - 1) : "";
            Italic(true);
            NeonText(r.x, r.y - 30 * s * fs, r.width, 56 * s * fs, l1, 44 * fs, nc, al);
            if (l2.Length > 0) NeonText(r.x, r.y + 18 * s * fs, r.width, 50 * s * fs, l2, 34 * fs, nc, al * 0.9f);
            if (open)
            {
                Text(r.x, r.yMax - r.height * 0.2f, r.width - 30 * s * fs, r.height * 0.2f,
                     Career.TierLightsAll(t) + "/" + Career.MaxTierLights + " IŞIK", 34 * fs, A(new Color(1f, 0.72f, 0.3f), al), TextAnchor.MiddleRight);
                Text(r.x + 24 * s * fs, r.yMax - r.height * 0.2f, r.width, r.height * 0.2f, tier.boss.name, 24 * fs, A(Color.white, al * 0.85f));
            }
            Italic(false);
        }

        void NeonText(float x, float y, float w, float h, string t, float size, Color c, float al)
        {
            Color g1 = A(c, 0.35f * al);
            float o = 3 * s;
            Text(x - o, y, w, h, t, size, g1, TextAnchor.MiddleCenter, false);
            Text(x + o, y, w, h, t, size, g1, TextAnchor.MiddleCenter, false);
            Text(x, y - o, w, h, t, size, g1, TextAnchor.MiddleCenter, false);
            Text(x, y + o, w, h, t, size, g1, TextAnchor.MiddleCenter, false);
            Text(x, y, w, h, t, size, A(Color.Lerp(Color.white, c, 0.25f), al), TextAnchor.MiddleCenter, false);
        }

        // portre arkasinda havai fisek/neon isinlar
        void Bursts(Rect pic, Color c, float al, int seed)
        {
            float tm = Time.unscaledTime;
            for (int b = 0; b < 3; b++)
            {
                float bx = pic.x + pic.width * (0.18f + 0.32f * b + 0.05f * Mathf.Sin(seed + b));
                float by = pic.y + pic.height * (0.28f + 0.12f * ((b + seed) % 2));
                float rr = pic.height * (0.18f + 0.04f * b) * (0.9f + 0.1f * Mathf.Sin(tm * 2f + b));
                for (int k = 0; k < 12; k++)
                {
                    float a = k * Mathf.PI / 6f + tm * 0.2f * (b % 2 == 0 ? 1 : -1);
                    Line(bx + Mathf.Cos(a) * rr * 0.25f, by + Mathf.Sin(a) * rr * 0.25f, bx + Mathf.Cos(a) * rr, by + Mathf.Sin(a) * rr, 2.2f * s, A(Color.Lerp(c, Color.white, 0.4f), al * 0.5f));
                }
            }
        }

        // lider silueti (bas + omuzlar), neon kenar
        void Silhouette(float cx, float by, float h, Color body, Color rim, float al)
        {
            float hr = h * 0.17f;
            float hy = by - h * 0.72f;
            Color b = new Color(body.r * 0.6f + 0.02f, body.g * 0.6f + 0.02f, body.b * 0.6f + 0.03f, al);
            // omuzlar
            float sw = h * 0.42f, st = by - h * 0.36f;
            Circle(cx - sw * 0.62f, st + h * 0.1f, h * 0.12f, A(rim, al * 0.8f), 18);
            Circle(cx + sw * 0.62f, st + h * 0.1f, h * 0.12f, A(rim, al * 0.8f), 18);
            Quad(cx - sw * 0.78f, st + h * 0.1f, cx + sw * 0.78f, st + h * 0.1f, cx + sw + 3 * s, by, cx - sw - 3 * s, by, A(rim, al * 0.8f));
            Circle(cx - sw * 0.62f, st + h * 0.1f, h * 0.11f, b, 18);
            Circle(cx + sw * 0.62f, st + h * 0.1f, h * 0.11f, b, 18);
            Quad(cx - sw * 0.75f, st + h * 0.1f, cx + sw * 0.75f, st + h * 0.1f, cx + sw, by, cx - sw, by, b);
            // boyun ve bas
            Box(cx - hr * 0.45f, hy + hr * 0.8f, hr * 0.9f, h * 0.2f, b);
            Circle(cx, hy, hr + 3 * s, A(rim, al * 0.9f), 28);
            Circle(cx, hy, hr, b, 28);
            // gozluk vizoru
            Box(cx - hr * 0.7f, hy - hr * 0.12f, hr * 1.4f, hr * 0.28f, A(rim, al * 0.75f));
        }

        void LockIcon(float x, float y, float r, Color c)
        {
            Ring(x + r, y - r * 0.2f, r * 0.45f, r * 0.7f, c, 16, -0.25f, 0.25f);
            Box(x + r * 0.3f - r * 0.0f, y - r * 0.2f, r * 0.25f, r * 0.4f, c);
            Box(x + r * 1.45f, y - r * 0.2f, r * 0.25f, r * 0.4f, c);
            Box(x, y + r * 0.1f, r * 2f, r * 1.4f, c);
        }

        // ------------------------------------------------------------ lig ekrani
        void DrawLeague()
        {
            MenuBackdrop(false);
            int t = Mathf.Clamp(careerTier, 0, Career.Tiers.Length - 1);
            var tier = Career.Tiers[t];
            Color nc = Career.Neon[t];
            leagueEv = Mathf.Clamp(leagueEv, 0, 4);
            var e = Event.current;

            // sol: etap paneli listesi
            float px = 60 * s, py = 150 * s, pw = 640 * s, ph = 118 * s, gap = 18 * s;
            float avail = H - py - 170 * s;
            if (ph * 5 + gap * 4 > avail) { ph = (avail - gap * 4) / 5f; }
            for (int i = 0; i < 5; i++)
            {
                var ev = tier.events[i];
                bool boss = i == 4;
                bool evOpen = !boss || Career.BossOpen(t);
                bool sel = i == leagueEv;
                Rect r = new Rect(px + (sel ? 24 * s : 0), py + i * (ph + gap), pw, ph);
                Color pc = boss ? new Color(1f, 0.35f, 0.55f) : nc;
                if (rep)
                {
                    GBegin();
                    float sk = 16 * s;
                    if (sel) for (int k = 3; k >= 1; k--) { float g2 = k * 7 * s; Para(r.x - g2, r.y - g2, r.width + 2 * g2, r.height + 2 * g2, sk, A(pc, 0.07f / k * 2f)); }
                    Color top = sel ? new Color(pc.r * 0.35f, pc.g * 0.35f, pc.b * 0.45f + 0.15f, 0.9f) : new Color(0.04f, 0.08f, 0.22f, evOpen ? 0.75f : 0.45f);
                    Color bot = new Color(0.01f, 0.03f, 0.1f, sel ? 0.92f : 0.7f);
                    QuadC(r.x + sk, r.y, top, r.xMax + sk, r.y, top, r.xMax, r.yMax, bot, r.x, r.yMax, bot);
                    Line(r.x + sk, r.y, r.xMax + sk, r.y, (sel ? 3f : 1.5f) * s, A(pc, sel ? 1f : 0.45f));
                    Line(r.x, r.yMax, r.xMax, r.yMax, (sel ? 3f : 1.5f) * s, A(pc, sel ? 1f : 0.3f));
                    // etap ikonu
                    float ix = r.x + 58 * s, iy = r.y + ph * 0.36f, ir = Mathf.Min(30 * s, ph * 0.28f);
                    Color ic = evOpen ? (sel ? Color.white : A(pc, 0.9f)) : new Color(1, 1, 1, 0.25f);
                    if (boss) IconTrophy(ix, iy, ir, ic);
                    else { IconCar(ix - ir * 0.15f, iy + ir * 0.1f, ir, ic); IconFlag(ix + ir * 0.75f, iy - ir * 0.45f, ir * 0.45f, ic); }
                    // isik yuvalari
                    int mask = Career.Lights(t, i);
                    for (int k = 0; k < 3; k++)
                    {
                        bool lit = (mask & (1 << k)) != 0;
                        float lx = r.x + 150 * s + k * 52 * s, ly = r.y + ph * 0.7f, lr = Mathf.Min(19 * s, ph * 0.16f);
                        Color lc = k == 0 ? new Color(0.35f, 0.8f, 1f) : (k == 1 ? (boss ? new Color(1f, 0.35f, 0.55f) : new Color(1f, 0.8f, 0.25f)) : new Color(1f, 0.88f, 0.35f));
                        if (lit) Circle(lx, ly, lr * 1.5f, A(lc, 0.3f), 18);
                        Circle(lx, ly, lr, lit ? lc : new Color(0.5f, 0.55f, 0.65f, 0.35f), 18);
                        Ring(lx, ly, lr * 0.78f, lr, new Color(1, 1, 1, lit ? 0.7f : 0.2f), 18);
                    }
                    if (!evOpen) LockIcon(r.xMax - 70 * s, r.y + ph * 0.45f, 16 * s, new Color(1f, 0.3f, 0.35f, 0.9f));
                    GEnd();
                }
                string label = boss && !evOpen ? "LİDER YARIŞI" : ev.name;
                Italic(true);
                Text(r.x + 108 * s, r.y + 4 * s, r.width - 120 * s, ph * 0.5f, label, sel ? 30 : 26, evOpen ? Color.white : new Color(1, 1, 1, 0.4f));
                Italic(false);
                var td = TrackDef.All[ev.track];
                string info = td.name + (ev.reverse ? " TERS" : "") + "  •  " + ev.laps + " TUR";
                Text(r.x + 320 * s, r.y + ph * 0.5f, r.width - 330 * s, ph * 0.42f, info, 17, new Color(0.75f, 0.85f, 1f, evOpen ? 0.8f : 0.3f), TextAnchor.MiddleRight);
                if (e.type == EventType.MouseDown && r.Contains(e.mousePosition))
                {
                    if (sel && evOpen) StartLeagueEvent();
                    else { leagueEv = i; Sfx.Play2D(Sfx.Click, 0.5f, 1.2f); }
                    e.Use();
                }
            }

            // sag: lig basligi + liderin sartlari
            float rx = px + pw + 110 * s, rw = W - rx - 60 * s;
            Italic(true);
            string[] words = tier.name.Split(' ');
            string l1 = words[0], l2 = words.Length > 1 ? string.Join(" ", words, 1, words.Length - 1) : "";
            NeonText(rx, 120 * s, rw, 110 * s, l1, 96, nc, 1f);
            if (l2.Length > 0) NeonText(rx, 215 * s, rw, 90 * s, l2, 70, nc, 1f);
            Italic(false);
            if (rep) { GBegin(); Bursts(new Rect(rx + rw * 0.1f, 110 * s, rw * 0.8f, 200 * s), nc, 0.5f, t); GEnd(); }

            float dy = 330 * s, dh = 66 * s;
            Rect hdr = new Rect(rx, dy, rw, 64 * s);
            if (rep)
            {
                GBegin();
                Box(hdr.x, hdr.y, hdr.width, hdr.height, new Color(0.03f, 0.05f, 0.12f, 0.92f));
                Frame(hdr.x, hdr.y, hdr.width, hdr.height, 1.5f * s, A(nc, 0.5f));
                Box(hdr.x + 10 * s, hdr.y + 8 * s, 48 * s, 48 * s, nc);
                Silhouette(hdr.x + 34 * s, hdr.y + 56 * s, 44 * s, tier.boss.color, Color.white, 1f);
                GEnd();
            }
            Italic(true);
            Text(hdr.x + 72 * s, hdr.y, hdr.width - 80 * s, hdr.height, tier.boss.name + " — ŞARTLARI", 28, Color.Lerp(nc, Color.white, 0.3f));
            Italic(false);
            float ry = dy + 76 * s;
            int lightsNow = Career.TierLights(t);
            DemandRow(rx, ry, rw, dh, "Etaplardan " + tier.lightsToBoss + " ışık topla", lightsNow, tier.lightsToBoss, nc);
            for (int k = 0; k < Career.DemandCount; k++)
                DemandRow(rx, ry + (k + 1) * (dh + 8 * s), rw, dh, Career.DemandText(t, k), Career.DemandValue(t, k), Career.DemandTarget(t, k), nc);
            float by = ry + (Career.DemandCount + 1) * (dh + 8 * s) + 8 * s;
            string st = Career.BossBeaten(t) ? "LİDER YENİLDİ  •  " + CarModel.All[tier.boss.car].name + " AÇILDI"
                      : (Career.BossOpen(t) ? "LİDER YARIŞI AÇIK!  " + tier.boss.name + " seni bekliyor" : "Şartları tamamla, " + tier.boss.name + " ile yarış");
            Text(rx, by, rw, 36 * s, st, 21, Career.BossBeaten(t) ? new Color(0.4f, 1f, 0.5f) : (Career.BossOpen(t) ? new Color(1f, 0.8f, 0.3f) : new Color(1, 1, 1, 0.7f)));

            // butonlar
            float bbY = H - 140 * s;
            if (Button(new Rect(px, bbY, 240 * s, 68 * s), "GERİ")) menuScreen = Screen2.Career;
            bool canStart = leagueEv < 4 || Career.BossOpen(t);
            if (canStart && Button(new Rect(px + 260 * s, bbY, 380 * s, 68 * s), leagueEv == 4 ? "LİDERE MEYDAN OKU" : "ARAÇ SEÇ", true)) StartLeagueEvent();
            Footer("YUKARI / AŞAĞI  ETAP        ENTER  BAŞLA        ESC  GERİ          IŞIKLAR:  - İLK 3   - TARAFTAR HEDEFİ / LİDERİ GEÇ   - BİRİNCİLİK");
        }

        void DemandRow(float x, float y, float w, float h, string text, int cur, int target, Color nc)
        {
            float p = target > 0 ? Mathf.Clamp01(cur / (float)target) : 1f;
            bool done = p >= 1f;
            if (rep)
            {
                GBegin();
                Box(x, y, w, h, new Color(0.03f, 0.04f, 0.1f, 0.88f));
                Box(x + 10 * s, y + h * 0.56f, w - 20 * s, h * 0.3f, new Color(0.35f, 0.2f, 0.55f, 0.45f));
                Box(x + 10 * s, y + h * 0.56f, (w - 20 * s) * p, h * 0.3f, done ? new Color(0.35f, 1f, 0.5f, 0.85f) : new Color(0.62f, 0.4f, 1f, 0.85f));
                Frame(x, y, w, h, 1f * s, new Color(1, 1, 1, 0.08f));
                GEnd();
            }
            Text(x + 14 * s, y + 2 * s, w - 28 * s, h * 0.52f, text, 19, done ? new Color(0.6f, 1f, 0.7f) : Color.white);
            Text(x + 14 * s, y + h * 0.5f, w - 28 * s, h * 0.42f, Mathf.Min(cur, target).ToString("N0") + "/" + target.ToString("N0"), 20, Color.white, TextAnchor.MiddleRight);
        }

        void StartLeagueEvent()
        {
            int t = careerTier;
            if (leagueEv == 4 && !Career.BossOpen(t)) return;
            pending = Career.MakeConfig(t, leagueEv);
            menuScreen = Screen2.Garage;
            if (!Career.CarUnlocked(g.selectedModel)) g.selectedModel = FirstUnlocked();
            RefreshPreview();
            Sfx.Play2D(Sfx.Click, 0.8f, 1f);
        }

        // kariyer ekranlari icin klavye / oyun kolu
        void CareerKeys(bool left, bool right, bool ok, bool back)
        {
            float ay = 0;
            try { ay = Input.GetAxisRaw("Vertical"); } catch { }
            int ays = ay > 0.6f ? 1 : (ay < -0.6f ? -1 : 0);
            bool up = ays == 1 && ayLatch != 1, down = ays == -1 && ayLatch != -1;
            ayLatch = ays;
            if (menuScreen == Screen2.Career)
            {
                if (left) careerTier = Mathf.Max(0, careerTier - 1);
                if (right) careerTier = Mathf.Min(Career.Tiers.Length - 1, careerTier + 1);
                if (ok) OpenLeague(careerTier);
                if (back) menuScreen = Screen2.Main;
            }
            else if (menuScreen == Screen2.League)
            {
                if (up) leagueEv = Mathf.Max(0, leagueEv - 1);
                if (down) leagueEv = Mathf.Min(4, leagueEv + 1);
                if (ok) StartLeagueEvent();
                if (back) menuScreen = Screen2.Career;
            }
        }
        int ayLatch;
    }
}
