using UnityEngine;

namespace CeyoRush
{
    // Ana menu (neon kart karuseli), arac secme ekrani, modern dokunmatik tuslar ve dokunmatik duzen editoru.
    public partial class HUD
    {
        // ============================================================ ORTAK
        int menuSel; float menuSelF;
        int axLatch;

        static readonly string[] CardTitle = { "KARİYER", "HIZLI YARIŞ", "GARAJ", "KONTROLLER", "AYARLAR" };
        static readonly string[] CardSub =
        {
            "Ligleri geç, liderleri yen, yeni araçların kilidini aç",
            "Pisti, yönü ve tur sayısını sen seç",
            "Aracını ve rengini seç",
            "Klavye, oyun kolu ve dokunmatik tuş düzeni",
            "Grafik, ses ve görünüm ayarları"
        };
        static readonly Color[] CardCol =
        {
            new Color(1f, 0.72f, 0.2f), new Color(0.25f, 0.85f, 1f), new Color(1f, 0.3f, 0.62f),
            new Color(0.4f, 1f, 0.5f), new Color(0.72f, 0.5f, 1f)
        };

        static Color A(Color c, float a) { return new Color(c.r, c.g, c.b, c.a * a); }

        void RotQuad(float cx, float cy, float w, float h, float ang, Color c)
        {
            float cs = Mathf.Cos(ang), sn = Mathf.Sin(ang);
            float hw = w * 0.5f, hh = h * 0.5f;
            Vector2 a = new Vector2(-hw * cs + hh * sn, -hw * sn - hh * cs);
            Vector2 b = new Vector2(hw * cs + hh * sn, hw * sn - hh * cs);
            Quad(cx + a.x, cy + a.y, cx + b.x, cy + b.y, cx - a.x, cy - a.y, cx - b.x, cy - b.y, c);
        }

        // menu klavye / oyun kolu
        void MenuKeys()
        {
            if (g.state != Game.State.Menu || touchEdit) return;
            float ax = 0;
            try { ax = Input.GetAxisRaw("Horizontal"); } catch { }
            int axs = ax > 0.6f ? 1 : (ax < -0.6f ? -1 : 0);
            bool left = axs == -1 && axLatch != -1, right = axs == 1 && axLatch != 1;
            axLatch = axs;
            bool ok = Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.JoystickButton0);
            bool back = Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.JoystickButton1);
            switch (menuScreen)
            {
                case Screen2.Main:
                    if (left) { menuSel = Mathf.Max(0, menuSel - 1); Sfx.Play2D(Sfx.Click, 0.5f, 1.2f); }
                    if (right) { menuSel = Mathf.Min(CardTitle.Length - 1, menuSel + 1); Sfx.Play2D(Sfx.Click, 0.5f, 1.2f); }
                    if (ok) ActivateCard(menuSel);
                    break;
                case Screen2.Garage:
                    if (left) StepCar(-1);
                    if (right) StepCar(1);
                    if (ok) GarageConfirm();
                    if (back) GarageBack();
                    if (Input.GetKeyDown(KeyCode.Q) || Input.GetKeyDown(KeyCode.JoystickButton4)) SelectClass((CarModel.All[g.selectedModel].Class + 3) % 4);
                    if (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.JoystickButton5)) SelectClass((CarModel.All[g.selectedModel].Class + 1) % 4);
                    break;
                case Screen2.Career:
                case Screen2.League:
                    CareerKeys(left, right, ok, back);
                    break;
                default:
                    if (back) menuScreen = Screen2.Main;
                    break;
            }
        }

        void ActivateCard(int i)
        {
            Sfx.Play2D(Sfx.Click, 0.8f, 1f);
            switch (i)
            {
                case 0: menuScreen = Screen2.Career; careerTier = Mathf.Min(Career.unlockedTier, Career.Tiers.Length - 1); break;
                case 1: menuScreen = Screen2.Quick; break;
                case 2: pending = null; menuScreen = Screen2.Garage; RefreshPreview(); break;
                case 3: menuScreen = Screen2.Controls; break;
                case 4: menuScreen = Screen2.Settings; break;
            }
        }

        // ------------------------------------------------------------ menu arka plani ve ust cubuk
        void MenuBackdrop(bool full)
        {
            if (!rep) return;
            GBegin();
            Color d0 = new Color(0.005f, 0.012f, 0.035f, 0.94f), d1 = new Color(0.005f, 0.012f, 0.035f, 0f);
            if (full)
            {
                Box(0, 0, W, H, new Color(0.005f, 0.01f, 0.03f, 0.45f));
                GradBox(0, 0, W, H * 0.3f, d0, d1);
                GradBox(0, H * 0.62f, W, H * 0.38f, d1, d0);
            }
            else
            {
                QuadC(0, 0, d0, W * 0.62f, 0, d1, W * 0.48f, H, d1, 0, H, d0);
                GradBox(0, 0, W, 120 * s, new Color(0.005f, 0.012f, 0.035f, 0.85f), d1);
            }
            // ust cubuk
            float lp; int lvl = Career.Level(out lp);
            float px = 70 * s, py = 58 * s;
            Circle(px, py, 40 * s, new Color(0.02f, 0.05f, 0.1f, 0.95f), 32);
            Ring(px, py, 38 * s, 43 * s, new Color(1, 1, 1, 0.12f), 40);
            Ring(px, py, 38 * s, 43 * s, Accent2, 40, 0, Mathf.Clamp01(lp));
            Para(130 * s, 92 * s, 420 * s, 4 * s, 2 * s, new Color(1, 1, 1, 0.08f));
            Para(130 * s, 92 * s, 420 * s * Mathf.Clamp01(lp), 4 * s, 2 * s, new Color(1f, 0.8f, 0.3f, 0.95f));
            Box(0, H - 3 * s, W, 3 * s, new Color(Accent2.r, Accent2.g, Accent2.b, 0.55f));
            GEnd();
            Text(px - 40 * s, py - 40 * s, 80 * s, 80 * s, lvl.ToString(), 34, Color.white, TextAnchor.MiddleCenter);
            if (rep) { GBegin(); DrawLogoB(84 * s, 56 * s, 70 * s, 1f); GEnd(); }
            Italic(true); Text(130 * s, 20 * s, 700 * s, 70 * s, "BCLUR", 54, Color.white); Italic(false);
            Text(W - 900 * s, 22 * s, 840 * s, 40 * s, Career.fans.ToString("N0") + " TARAFTAR    " + Career.TotalLights() + " IŞIK", 24, Accent, TextAnchor.MiddleRight);
            Text(W - 900 * s, 58 * s, 840 * s, 34 * s, "TARAFTAR SEVİYESİ " + lvl, 19, new Color(1, 1, 1, 0.6f), TextAnchor.MiddleRight);
        }

        void Footer(string t)
        {
            if (rep) { GBegin(); GradBox(0, H - 64 * s, W, 61 * s, new Color(0, 0, 0, 0), new Color(0, 0, 0, 0.7f)); GEnd(); }
            Text(60 * s, H - 58 * s, W - 120 * s, 50 * s, t, 20, new Color(1, 1, 1, 0.65f));
        }

        // ============================================================ ANA MENU: NEON KART KARUSELI
        void DrawMainCarousel()
        {
            MenuBackdrop(true);
            int n = CardTitle.Length;
            menuSel = Mathf.Clamp(menuSel, 0, n - 1);
            if (rep) menuSelF = Mathf.Lerp(menuSelF, menuSel, 1f - Mathf.Exp(-12f * Time.unscaledDeltaTime));
            float cw = 330 * s, ch = 430 * s, cy = H * 0.5f, step = 365 * s;
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 3.2f);

            // uzaktan yakina ciz
            int[] order = new int[n];
            for (int i = 0; i < n; i++) order[i] = i;
            System.Array.Sort(order, (a, b) => Mathf.Abs(b - menuSelF).CompareTo(Mathf.Abs(a - menuSelF)));
            Rect[] rects = new Rect[n];
            foreach (int i in order)
            {
                float d = i - menuSelF, ad = Mathf.Abs(d);
                if (ad > 2.15f) continue;
                float sc = 1f - 0.17f * Mathf.Min(ad, 2f);
                float al = 1f - 0.38f * Mathf.Min(ad, 2f);
                float cx = W * 0.5f + Mathf.Sign(d) * Mathf.Min(ad, 2.6f) * step * (1f - 0.07f * Mathf.Min(ad, 2f));
                float w = cw * sc, h = ch * sc;
                float persp = Mathf.Clamp(d, -1.6f, 1.6f) * 0.055f;
                bool sel = i == menuSel;
                rects[i] = new Rect(cx - w * 0.5f, cy - h * 0.5f, w, h);
                DrawCard(cx, cy, w, h, persp, CardCol[i], al, sel ? 0.75f + 0.25f * pulse : 0f, i, CardTitle[i], sc);
            }
            Italic(true);
            Text(0, cy + ch * 0.5f + 26 * s, W, 50 * s, CardSub[menuSel], 26, new Color(1, 1, 1, 0.85f), TextAnchor.MiddleCenter);
            Italic(false);
            var m = CarModel.All[g.selectedModel];
            Footer("SOL / SAĞ  SEÇ        ENTER / DOKUN  GİR                    ARAÇ:  " + m.name + "  (" + Game.PlayerColorNames[g.selectedColor] + ")");

            // dokunma / tiklama: once yakindaki kart
            var e = Event.current;
            if (e.type == EventType.MouseDown)
            {
                for (int k = n - 1; k >= 0; k--)
                {
                    int i = order[k];
                    if (Mathf.Abs(i - menuSelF) > 2.4f || !rects[i].Contains(e.mousePosition)) continue;
                    if (i == menuSel) ActivateCard(i);
                    else { menuSel = i; Sfx.Play2D(Sfx.Click, 0.5f, 1.2f); }
                    e.Use();
                    break;
                }
            }
        }

        // perspektifli neon kart. persp>0: sag kart (dis kenar kisa), persp<0: sol kart
        void DrawCard(float cx, float cy, float w, float h, float persp, Color col, float al, float selGlow, int icon, string title, float sc)
        {
            float xl = cx - w * 0.5f, xr = cx + w * 0.5f, yt = cy - h * 0.5f, yb = cy + h * 0.5f;
            float pl = persp < 0 ? -persp * h : 0, pr = persp > 0 ? persp * h : 0;
            if (rep)
            {
                GBegin();
                // dis parlama
                float gl = 0.08f + selGlow * 0.12f;
                for (int k = 4; k >= 1; k--)
                {
                    float e = k * 9 * s;
                    Quad(xl - e, yt + pl - e, xr + e, yt + pr - e, xr + e, yb - pr + e, xl - e, yb - pl + e, A(col, al * gl / k));
                }
                // govde
                Color top = new Color(0.03f, 0.06f, 0.13f, 0.95f * al), bot = new Color(0.005f, 0.012f, 0.03f, 0.96f * al);
                QuadC(xl, yt + pl, top, xr, yt + pr, top, xr, yb - pr, bot, xl, yb - pl, bot);
                // ic renk tonu (ustten)
                float mh = h * 0.55f;
                QuadC(xl, yt + pl, A(col, al * (0.22f + selGlow * 0.12f)), xr, yt + pr, A(col, al * (0.22f + selGlow * 0.12f)),
                      xr, yt + pr + mh, A(col, 0), xl, yt + pl + mh, A(col, 0));
                // alt baslik bandi
                float bh = h * 0.2f;
                Quad(xl, yb - pl - bh, xr, yb - pr - bh, xr, yb - pr, xl, yb - pl, new Color(0, 0, 0, 0.45f * al));
                Line(xl, yb - pl - bh, xr, yb - pr - bh, 2 * s, A(col, al * 0.8f));
                // kenarlik
                float bw = (selGlow > 0 ? 3.5f : 2f) * s;
                Color bc = A(col, al * (selGlow > 0 ? 1f : 0.65f));
                Line(xl, yt + pl, xr, yt + pr, bw, bc); Line(xr, yt + pr, xr, yb - pr, bw, bc);
                Line(xr, yb - pr, xl, yb - pl, bw, bc); Line(xl, yb - pl, xl, yt + pl, bw, bc);
                // kose vurgulari
                float cl = 26 * s * sc;
                Line(xl, yt + pl, xl + cl, yt + pl + (pr - pl) * cl / w, bw * 2f, A(Color.white, al * 0.8f));
                Line(xr, yb - pr, xr - cl, yb - pr + (pr - pl) * cl / w, bw * 2f, A(Color.white, al * 0.8f));
                // ikon
                float ir = w * 0.27f;
                float icy = cy - h * 0.09f;
                Circle(cx, icy, ir * 1.35f, A(col, al * (0.07f + selGlow * 0.08f)), 36);
                DrawIcon(icon, cx, icy, ir, A(col, al));
                GEnd();
            }
            Italic(true);
            Text(xl, yb - Mathf.Max(pl, pr) - h * 0.2f, w, h * 0.2f, title, 30 * sc, A(Color.white, al), TextAnchor.MiddleCenter);
            Italic(false);
        }

        // ------------------------------------------------------------ GL ikonlari
        void DrawIcon(int i, float cx, float cy, float r, Color c)
        {
            switch (i)
            {
                case 0: IconTrophy(cx, cy, r, c); break;
                case 1: IconFlag(cx, cy, r, c); break;
                case 2: IconCar(cx, cy, r, c); break;
                case 3: IconWheel(cx, cy, r, c); break;
                case 4: IconGear(cx, cy, r, c); break;
            }
        }

        void IconTrophy(float cx, float cy, float r, Color c)
        {
            Quad(cx - 0.55f * r, cy - 0.8f * r, cx + 0.55f * r, cy - 0.8f * r, cx + 0.3f * r, cy + 0.05f * r, cx - 0.3f * r, cy + 0.05f * r, c);
            Ring(cx - 0.52f * r, cy - 0.45f * r, 0.2f * r, 0.32f * r, c, 16, 0.5f, 1f);
            Ring(cx + 0.52f * r, cy - 0.45f * r, 0.2f * r, 0.32f * r, c, 16, 0f, 0.5f);
            Box(cx - 0.08f * r, cy + 0.05f * r, 0.16f * r, 0.35f * r, c);
            Box(cx - 0.3f * r, cy + 0.36f * r, 0.6f * r, 0.12f * r, c);
            Box(cx - 0.45f * r, cy + 0.48f * r, 0.9f * r, 0.16f * r, c);
            // yildiz parlamasi
            Color d = new Color(0, 0, 0, c.a * 0.55f);
            RotQuad(cx, cy - 0.42f * r, 0.22f * r, 0.22f * r, Mathf.PI * 0.25f, d);
        }

        void IconFlag(float cx, float cy, float r, Color c)
        {
            Box(cx - 0.7f * r, cy - 0.85f * r, 0.1f * r, 1.7f * r, c);
            int nx = 5, ny = 4;
            float x0 = cx - 0.6f * r, y0 = cy - 0.85f * r, fw = 1.3f * r, fh = 0.95f * r;
            float cwid = fw / nx, chh = fh / ny;
            Color dim = new Color(c.r, c.g, c.b, c.a * 0.18f);
            for (int ix = 0; ix < nx; ix++)
            {
                float w0 = Mathf.Sin(ix * 1.1f + Time.unscaledTime * 3f) * 0.05f * r;
                float w1 = Mathf.Sin((ix + 1) * 1.1f + Time.unscaledTime * 3f) * 0.05f * r;
                for (int iy = 0; iy < ny; iy++)
                {
                    float xa = x0 + ix * cwid, xb = xa + cwid, ya = y0 + iy * chh;
                    Quad(xa, ya + w0, xb, ya + w1, xb, ya + chh + w1, xa, ya + chh + w0, ((ix + iy) & 1) == 0 ? c : dim);
                }
            }
        }

        void IconCar(float cx, float cy, float r, Color c)
        {
            Color d = new Color(0.01f, 0.02f, 0.05f, c.a);
            // govde
            Quad(cx - 0.95f * r, cy - 0.12f * r, cx + 0.9f * r, cy - 0.08f * r, cx + 0.95f * r, cy + 0.3f * r, cx - 0.95f * r, cy + 0.3f * r, c);
            // kabin
            Quad(cx - 0.45f * r, cy - 0.48f * r, cx + 0.25f * r, cy - 0.48f * r, cx + 0.62f * r, cy - 0.1f * r, cx - 0.72f * r, cy - 0.12f * r, c);
            Quad(cx - 0.38f * r, cy - 0.4f * r, cx + 0.2f * r, cy - 0.4f * r, cx + 0.48f * r, cy - 0.14f * r, cx - 0.6f * r, cy - 0.15f * r, d);
            Box(cx - 0.08f * r, cy - 0.42f * r, 0.06f * r, 0.3f * r, c);
            // tekerler
            foreach (float wx in new[] { -0.52f, 0.55f })
            {
                Circle(cx + wx * r, cy + 0.32f * r, 0.26f * r, d, 20);
                Ring(cx + wx * r, cy + 0.32f * r, 0.13f * r, 0.23f * r, c, 20);
            }
        }

        void IconWheel(float cx, float cy, float r, Color c)
        {
            Ring(cx, cy, 0.72f * r, 0.92f * r, c, 40);
            Circle(cx, cy, 0.22f * r, c, 20);
            Line(cx - 0.75f * r, cy - 0.05f * r, cx + 0.75f * r, cy - 0.05f * r, 0.16f * r, c);
            Line(cx, cy, cx, cy + 0.75f * r, 0.16f * r, c);
        }

        void IconGear(float cx, float cy, float r, Color c)
        {
            float rot = Time.unscaledTime * 0.4f;
            Ring(cx, cy, 0.32f * r, 0.7f * r, c, 36);
            for (int k = 0; k < 8; k++)
            {
                float a = rot + k * Mathf.PI * 0.25f;
                RotQuad(cx + Mathf.Cos(a) * 0.78f * r, cy + Mathf.Sin(a) * 0.78f * r, 0.26f * r, 0.3f * r, a + Mathf.PI * 0.5f, c);
            }
        }

        // ============================================================ ARAC SECME EKRANI
        static readonly Color[] ClassCol =
        {
            new Color(1f, 0.3f, 0.42f), new Color(1f, 0.68f, 0.2f), new Color(0.3f, 0.82f, 1f), new Color(0.6f, 1f, 0.45f)
        };
        int carPage, carListSel = -1, carListCls = -1;
        static readonly Texture2D[] classTex = new Texture2D[4];
        static Texture2D ClassBadge(int k)
        {
            k = Mathf.Clamp(k, 0, 3);
            if (classTex[k] == null) classTex[k] = Resources.Load<Texture2D>("UI/class_" + "abcd"[k]);
            return classTex[k];
        }
        static string CarClass(CarModel m, out Color c)
        {
            int k = m.Class; c = ClassCol[k];
            return CarModel.ClassNames[k] + " SINIFI  •  " + CarModel.ClassDesc[k];
        }

        // ------------------------------------------------------------ garaj kamerasi (surukle = dondur, iki parmak / tekerlek = yakinlas)
        bool camDrag; float camIdle = 9f; float pinchPrev;
        void UpdateOrbit(float dt)
        {
            if (g.cam == null) return;
            camIdle += dt;
            if (camIdle > 3.5f && !camDrag) g.cam.orbitYaw += 10f * dt;
            if (menuScreen != Screen2.Garage) return;
            if (Input.touchCount == 2)
            {
                float d = (Input.GetTouch(0).position - Input.GetTouch(1).position).magnitude;
                if (pinchPrev > 0) g.cam.orbitDist = Mathf.Clamp(g.cam.orbitDist - (d - pinchPrev) * 0.012f, 5.5f, 12f);
                pinchPrev = d; camIdle = 0; camDrag = false;
            }
            else pinchPrev = 0;
            float wh = Input.mouseScrollDelta.y;
            if (wh != 0) { g.cam.orbitDist = Mathf.Clamp(g.cam.orbitDist - wh * 0.6f, 5.5f, 12f); camIdle = 0; }
            // oyun kolu sag cubuk yoksa klavye: , . ile dondur
            if (Input.GetKey(KeyCode.Comma)) { g.cam.orbitYaw -= 90f * dt; camIdle = 0; }
            if (Input.GetKey(KeyCode.Period)) { g.cam.orbitYaw += 90f * dt; camIdle = 0; }
        }

        void GarageCameraDrag(Rect noGo1, Rect noGo2)
        {
            if (g.cam == null) return;
            var e = Event.current;
            if (e.type == EventType.MouseDown && !noGo1.Contains(e.mousePosition) && !noGo2.Contains(e.mousePosition) && e.mousePosition.y < H - 70 * s)
            { camDrag = true; camIdle = 0; e.Use(); }
            else if (e.type == EventType.MouseDrag && camDrag && Input.touchCount < 2)
            {
                g.cam.orbitYaw += e.delta.x * 0.35f / Mathf.Max(0.5f, s);
                g.cam.orbitPitch = Mathf.Clamp(g.cam.orbitPitch + e.delta.y * 0.2f / Mathf.Max(0.5f, s), 2f, 45f);
                camIdle = 0; e.Use();
            }
            else if (e.type == EventType.MouseUp) camDrag = false;
        }

        // vitrin araci altinda parlak doner platform
        void Turntable(Transform car)
        {
            // CreatePrimitive kullanilmiyor: telefonda collider sinifi derlemeden atiliyor
            var mb = new MeshBuilder();
            mb.Cylinder(Matrix4x4.identity, 3.7f, 3.7f, 0.01f, 64, true);
            MeshBuilder.Make("PlatformIsik", mb.ToMesh("tt_glow"), Res.Cached("tt_glow", () => Res.Add(new Color(0.15f, 0.55f, 1f, 0.9f))), car, false, false)
                .transform.localPosition = new Vector3(0, 0.004f, 0);
            mb.Clear();
            mb.Cylinder(Matrix4x4.identity, 3.5f, 3.5f, 0.02f, 64, true);
            MeshBuilder.Make("Platform", mb.ToMesh("tt_disc"), Res.Cached("tt_disc", () => Res.Lit(new Color(0.02f, 0.025f, 0.035f), 0.95f, 0.6f)), car, false, true)
                .transform.localPosition = new Vector3(0, 0.008f, 0);
        }

        static float CarDifficulty(CarModel m)
        {
            return Mathf.Clamp01(m.SpeedStat * 0.6f + (1f - m.GripStat) * 0.45f + m.AccelStat * 0.15f - m.DurStat * 0.15f);
        }

        void StepCar(int d)
        {
            int n = CarModel.All.Length;
            g.selectedModel = (g.selectedModel + d + n) % n;
            RefreshPreview();
            Sfx.Play2D(Sfx.Click, 0.5f, 1.15f);
        }

        void SelectClass(int c)
        {
            var all = CarModel.All;
            if (all[g.selectedModel].Class == c) return;
            for (int i = 0; i < all.Length; i++) if (all[i].Class == c) { g.selectedModel = i; break; }
            RefreshPreview();
            Sfx.Play2D(Sfx.Click, 0.6f, 1.05f);
        }

        bool GarageLocked()
        {
            return pending != null && pending.Career && !Career.CarUnlocked(g.selectedModel);
        }

        void GarageBack()
        {
            bool careerMode = pending != null && pending.Career;
            menuScreen = pending == null ? Screen2.Main : (careerMode ? Screen2.League : Screen2.Quick);
        }

        void GarageConfirm()
        {
            if (pending == null) { menuScreen = Screen2.Main; return; }
            if (GarageLocked()) return;
            try { g.StartRace(pending); }
            catch (System.Exception ex) { Debug.LogException(ex); g.ToMenu(); menuScreen = Screen2.Garage; }
        }

        void DrawGarage()
        {
            MenuBackdrop(false);
            var all = CarModel.All;
            int n = all.Length;
            var m = all[g.selectedModel];
            bool careerMode = pending != null && pending.Career;
            bool locked = GarageLocked();
            string head = pending == null ? "GARAJ" : (careerMode ? Career.Tiers[pending.tier].events[pending.ev].name : TrackDef.All[pending.track].name + (pending.reverse ? " (TERS)" : ""));

            // ust: sinif sekmeleri + o sinifin araclari
            int curCls = m.Class;
            float sx = 60 * s, sy = 150 * s, sw = W - 120 * s, gap = 8 * s;
            Italic(true);
            Text(sx, sy - 36 * s, sw, 30 * s, head.ToUpper() + "   •   ARAÇ SEÇ", 20, Accent);
            Italic(false);
            var e = Event.current;
            float tabW = 138 * s, th = 66 * s, sk = 12 * s;
            for (int c = 0; c < 4; c++)
            {
                Rect tr2 = new Rect(sx + c * (tabW + gap), sy, tabW, th);
                bool on = c == curCls;
                if (rep)
                {
                    GBegin();
                    if (on) Para(tr2.x - 4 * s, tr2.y - 4 * s, tr2.width + 8 * s, tr2.height + 8 * s, sk, A(ClassCol[c], 0.3f));
                    Para(tr2.x, tr2.y, tr2.width, tr2.height, sk, on ? ClassCol[c] : new Color(0.04f, 0.08f, 0.15f, 0.88f));
                    if (!on) Para(tr2.x, tr2.yMax - 4 * s, tr2.width, 4 * s, 0, A(ClassCol[c], 0.7f));
                    GEnd();
                }
                var ctex = ClassBadge(c);
                if (ctex != null)
                {   // sinif rozeti (harf + arac simgesi)
                    if (rep)
                    {
                        var oldc = GUI.color; GUI.color = on ? new Color(0.02f, 0.03f, 0.06f) : Color.white;
                        GUI.DrawTexture(new Rect(tr2.x + sk * 0.5f + 8 * s, tr2.y + 8 * s, tr2.width - sk - 16 * s, tr2.height - 16 * s), ctex, ScaleMode.ScaleToFit, true);
                        GUI.color = oldc;
                    }
                }
                else
                {
                    Italic(true);
                    Text(tr2.x + sk * 0.5f, tr2.y, tr2.width, tr2.height, CarModel.ClassNames[c], 38, on ? new Color(0.02f, 0.03f, 0.06f) : Color.white, TextAnchor.MiddleCenter, false);
                    Italic(false);
                }
                if (e.type == EventType.MouseDown && tr2.Contains(e.mousePosition)) { SelectClass(c); e.Use(); }
            }
            // sinifin araclari
            System.Collections.Generic.List<int> list = new System.Collections.Generic.List<int>();
            for (int i = 0; i < n; i++) if (all[i].Class == curCls) list.Add(i);
            float lx = sx + 4 * (tabW + gap) + 30 * s, lw = sw - (lx - sx);
            // cok arac varsa sayfalama: bir sayfada en fazla 5 arac, oklarla gezilir
            const int perPage = 5;
            int pages = Mathf.Max(1, (list.Count + perPage - 1) / perPage);
            if (carListSel != g.selectedModel || carListCls != curCls)
            {
                carListSel = g.selectedModel; carListCls = curCls;
                int pos = list.IndexOf(g.selectedModel); if (pos >= 0) carPage = pos / perPage;
            }
            carPage = Mathf.Clamp(carPage, 0, pages - 1);
            float arrowW = pages > 1 ? 58 * s : 0f;
            if (pages > 1)
            {
                if (Button(new Rect(lx, sy, arrowW - gap, th), "<")) { carPage = (carPage + pages - 1) % pages; Sfx.Play2D(Sfx.Click, 0.5f, 1f); }
                if (Button(new Rect(lx + lw - arrowW + gap, sy, arrowW - gap, th), ">")) { carPage = (carPage + 1) % pages; Sfx.Play2D(Sfx.Click, 0.5f, 1f); }
            }
            int first = carPage * perPage, shown = Mathf.Min(perPage, list.Count - first);
            float lx0 = lx + arrowW, lw0 = lw - arrowW * 2f;
            float tw = Mathf.Min(300 * s, (lw0 - gap * (shown - 1)) / Mathf.Max(1, shown));
            for (int j = first; j < first + shown; j++)
            {
                int i = list[j]; int jj = j - first;
                Color cc = ClassCol[curCls];
                bool sel = i == g.selectedModel;
                bool lk = careerMode && !Career.CarUnlocked(i);
                float x = lx0 + jj * (tw + gap), y = sy, h = th;
                if (sel) { y -= 6 * s; h += 12 * s; }
                if (rep)
                {
                    GBegin();
                    if (sel) Para(x - 5 * s, y - 5 * s, tw + 10 * s, h + 10 * s, sk, A(cc, 0.3f));
                    Color top = lk ? new Color(0.06f, 0.06f, 0.08f, 0.9f) : (sel ? new Color(cc.r * 0.5f, cc.g * 0.5f, cc.b * 0.5f, 0.95f) : new Color(0.04f, 0.08f, 0.15f, 0.88f));
                    Color bot = new Color(0.01f, 0.02f, 0.04f, 0.92f);
                    QuadC(x + sk, y, top, x + tw + sk, y, top, x + tw, y + h, bot, x, y + h, bot);
                    Para(x, y + h - 5 * s, tw, 5 * s, 0, lk ? new Color(1, 1, 1, 0.15f) : A(cc, sel ? 1f : 0.6f));
                    if (sel) { Line(x + sk, y, x + tw + sk, y, 2.5f * s, Color.white); Line(x, y + h, x + tw, y + h, 2.5f * s, Color.white); }
                    if (lk) LockIcon(x + 14 * s, y + h * 0.42f, 10 * s, new Color(1f, 0.3f, 0.35f, 0.9f));
                    GEnd();
                }
                Italic(true);
                Text(x + sk * 0.5f + (lk ? 26 * s : 0), y, tw - (lk ? 26 * s : 0), h - 5 * s, all[i].name, 17, sel ? Color.white : new Color(1, 1, 1, lk ? 0.4f : 0.8f), TextAnchor.MiddleCenter, false);
                Italic(false);
                if (e.type == EventType.MouseDown && new Rect(x, y, tw + sk, h).Contains(e.mousePosition))
                {
                    g.selectedModel = i; RefreshPreview(); Sfx.Play2D(Sfx.Click, 0.5f, 1.15f); e.Use();
                }
            }

            // sol bilgi paneli
            float px = 60 * s, py = sy + th + 34 * s, pw = 600 * s;
            if (rep) { GBegin(); FadePanel(px - 20 * s, py - 10 * s, pw + 160 * s, H - py - 70 * s, 0, true); GEnd(); }
            Color clsCol; string cls = CarClass(m, out clsCol);
            if (rep) { GBegin(); Para(px, py, 300 * s, 34 * s, 10 * s, clsCol); GEnd(); }
            Italic(true);
            Text(px + 5 * s, py, 300 * s, 34 * s, cls, 19, new Color(0.02f, 0.03f, 0.06f), TextAnchor.MiddleCenter, false);
            Text(px, py + 38 * s, pw, 66 * s, m.name, 52, locked ? new Color(1, 1, 1, 0.45f) : Color.white);
            Italic(false);
            float ry = py + 118 * s;
            if (locked)
            {
                Text(px, py + 98 * s, pw, 28 * s, "KİLİTLİ: " + Career.UnlockText(g.selectedModel), 19, new Color(1f, 0.45f, 0.4f));
                ry += 18 * s;
            }
            SquareStat(px, ry, pw, "HIZLANMA", m.AccelStat, "", Accent);
            SquareStat(px, ry + 54 * s, pw, "AZAMİ HIZ", m.SpeedStat, Mathf.RoundToInt(m.maxSpeed * 3.6f) + " km/s", Accent);
            SquareStat(px, ry + 108 * s, pw, "YOL TUTUŞ", m.GripStat, "", Accent);
            SquareStat(px, ry + 162 * s, pw, "ZORLUK", CarDifficulty(m), "", Accent2);
            // dayaniklilik: yesil bolmeler
            float dy = ry + 222 * s;
            Text(px, dy, pw, 26 * s, "DAYANIKLILIK", 19, new Color(0.8f, 0.86f, 1f));
            Text(px, dy, pw, 26 * s, Mathf.RoundToInt(m.durability) + " HP", 19, new Color(1, 1, 1, 0.7f), TextAnchor.MiddleRight);
            if (rep)
            {
                GBegin();
                int seg = 12, on = 3 + Mathf.RoundToInt(m.DurStat * (seg - 3));
                float segW = (pw - (seg - 1) * 5 * s) / seg;
                for (int k = 0; k < seg; k++)
                {
                    float x = px + k * (segW + 5 * s);
                    Para(x, dy + 30 * s, segW, 16 * s, 5 * s, k < on ? new Color(0.35f, 1f, 0.45f, 0.95f) : new Color(1, 1, 1, 0.09f));
                }
                GEnd();
            }
            // renk
            float cy = dy + 70 * s;
            Text(px, cy, pw, 28 * s, "RENK:  " + Game.PlayerColorNames[g.selectedColor], 19, new Color(0.8f, 0.86f, 1f));
            float csz = 56 * s;
            for (int i = 0; i < Game.PlayerColors.Length; i++)
            {
                Rect r = new Rect(px + i * (csz + 14 * s), cy + 32 * s, csz, csz * 0.7f);
                bool sel = i == g.selectedColor;
                if (rep)
                {
                    GBegin();
                    if (sel) Para(r.x - 4 * s, r.y - 4 * s, r.width + 8 * s, r.height + 8 * s, 8 * s, Color.white);
                    Para(r.x, r.y, r.width, r.height, 8 * s, Game.PlayerColors[i]);
                    GEnd();
                }
                if (GUI.Button(r, "", GUIStyle.none)) { g.selectedColor = i; RefreshPreview(); Sfx.Play2D(Sfx.Click, 0.7f, 1.1f); }
            }
            // butonlar
            float by = cy + 32 * s + csz * 0.7f + 30 * s, bw2 = pw * 0.48f, bh = 72 * s;
            if (Button(new Rect(px, by, bw2, bh), "GERİ")) GarageBack();
            Rect ok = new Rect(px + pw * 0.52f, by, bw2, bh);
            if (pending == null) { if (Button(ok, "TAMAM", true)) GarageConfirm(); }
            else if (locked) Text(ok.x, ok.y, ok.width, ok.height, "ARAÇ KİLİTLİ", 24, new Color(1f, 0.45f, 0.4f), TextAnchor.MiddleCenter);
            else if (Button(ok, "YARIŞ!", true)) GarageConfirm();

            // aracin yaninda buyuk oklar
            float ay = H * 0.55f, asz = 84 * s;
            if (ArrowBtn(new Rect(W * 0.43f, ay - asz * 0.5f, asz * 0.7f, asz), -1)) StepCar(-1);
            if (ArrowBtn(new Rect(W - 60 * s - asz * 0.7f, ay - asz * 0.5f, asz * 0.7f, asz), 1)) StepCar(1);
            // mod secimi (sag alt)
            Rect modR = new Rect(W - 60 * s - 640 * s, H - 230 * s, 640 * s, 80 * s);
            Color mc = new Color(0.4f, 1f, 0.6f);
            int md = OptionRow(modR, "MOD", Mods.Names[(int)Mods.Current], mc);
            if (md != 0) Mods.Step(md);
            Text(modR.x + 30 * s, modR.yMax + 4 * s, modR.width, 30 * s, Mods.Desc[(int)Mods.Current], 19, new Color(0.8f, 1f, 0.85f));
            string nl = Mods.NextLockedText();
            if (nl.Length > 0) Text(modR.x + 30 * s, modR.yMax + 32 * s, modR.width, 28 * s, nl, 16, new Color(1, 1, 1, 0.5f));

            GarageCameraDrag(new Rect(0, 0, W, sy + th + 20 * s), new Rect(0, 0, px + pw + 140 * s, H));
            Footer("SOL / SAĞ  ARAÇ      Q / E  SINIF      EKRANI SÜRÜKLE  KAMERAYI DÖNDÜR      ENTER  " + (pending == null ? "TAMAM" : "YARIŞ") + "      ESC  GERİ");
        }

        bool ArrowBtn(Rect r, int dir)
        {
            bool hover = r.Contains(Event.current.mousePosition);
            if (rep)
            {
                GBegin();
                float cx = r.center.x, cy = r.center.y, hw = r.width * 0.5f, hh = r.height * 0.5f;
                Color c = hover ? Color.white : new Color(1, 1, 1, 0.75f);
                Color glow = A(Accent, 0.25f);
                if (dir < 0)
                {
                    Tri(cx + hw + 6 * s, cy - hh - 8 * s, cx + hw + 6 * s, cy + hh + 8 * s, cx - hw - 8 * s, cy, glow);
                    Tri(cx + hw, cy - hh, cx + hw, cy + hh, cx - hw, cy, c);
                }
                else
                {
                    Tri(cx - hw - 6 * s, cy - hh - 8 * s, cx + hw + 8 * s, cy, cx - hw - 6 * s, cy + hh + 8 * s, glow);
                    Tri(cx - hw, cy - hh, cx + hw, cy, cx - hw, cy + hh, c);
                }
                GEnd();
            }
            return GUI.Button(new Rect(r.x - 20 * s, r.y - 20 * s, r.width + 40 * s, r.height + 40 * s), "", GUIStyle.none);
        }

        // 5 kareli ozellik gostergesi
        void SquareStat(float x, float y, float w, string label, float v, string val, Color col)
        {
            Text(x, y, w, 26 * s, label, 19, new Color(0.8f, 0.86f, 1f));
            if (val.Length > 0) Text(x, y, w, 26 * s, val, 19, new Color(1, 1, 1, 0.7f), TextAnchor.MiddleRight);
            if (!rep) return;
            GBegin();
            int on = 1 + Mathf.RoundToInt(Mathf.Clamp01(v) * 4f);
            float sq = 30 * s, gp = 8 * s, sx0 = x + w - 5 * (sq + gp) + gp - (val.Length > 0 ? 130 * s : 0);
            for (int k = 0; k < 5; k++)
            {
                float qx = sx0 + k * (sq + gp);
                if (k < on) Box(qx - 3 * s, y - 1 * s, sq + 6 * s, sq * 0.8f + 6 * s, A(col, 0.22f));
                Box(qx, y + 2 * s, sq, sq * 0.8f, k < on ? col : new Color(1, 1, 1, 0.1f));
            }
            GEnd();
        }

        // ============================================================ MODERN DOKUNMATIK TUSLAR
        static readonly Color[] TouchCol =
        {
            new Color(0.55f, 0.8f, 1f), new Color(0.55f, 0.8f, 1f), new Color(0.3f, 1f, 0.5f), new Color(1f, 0.32f, 0.26f),
            new Color(1f, 0.75f, 0.2f), new Color(1f, 0.32f, 0.62f), new Color(0.66f, 0.46f, 1f), new Color(0.85f, 0.9f, 1f), new Color(0.85f, 0.9f, 1f)
        };
        static readonly string[] TouchLbl = { "", "", "GAZ", "FREN", "DRİFT", "ATEŞ", "GERİ", "", "" };

        void DrawTouch()
        {
            var inp = g.input;
            TouchLayout.Load();
            DrawTouchButtons(inp.pressed, TouchLayout.opacity, false);
            if (TouchLayout.slideSteer && rep)
            {
                GBegin();
                float op = TouchLayout.opacity;
                if (inp.slideFinger >= 0)
                {
                    Vector2 o = inp.slideOrigin, c = inp.slideCur;
                    float S2 = Mathf.Min(W / 1920f * 1.15f, H / 1080f);
                    float k = Mathf.Clamp((c.x - o.x) / (110f * S2), -1f, 1f);
                    Ring(o.x, o.y, 104 * s, 110 * s, new Color(1, 1, 1, 0.3f * op), 40);
                    Ring(o.x, o.y, 104 * s, 112 * s, A(Accent, op), 24, k < 0 ? 1f + k * 0.25f : 0f, k < 0 ? 1f : k * 0.25f);
                    Circle(o.x + k * 110 * s, o.y, 46 * s, A(Accent, 0.55f * op), 28);
                    Ring(o.x + k * 110 * s, o.y, 42 * s, 48 * s, new Color(1, 1, 1, 0.8f * op), 28);
                }
                else
                {
                    float hx = W * 0.14f, hy = H * 0.8f;
                    Ring(hx, hy, 100 * s, 104 * s, new Color(1, 1, 1, 0.15f * op), 40);
                    Tri(hx - 130 * s, hy, hx - 112 * s, hy - 14 * s, hx - 112 * s, hy + 14 * s, new Color(1, 1, 1, 0.3f * op));
                    Tri(hx + 130 * s, hy, hx + 112 * s, hy + 14 * s, hx + 112 * s, hy - 14 * s, new Color(1, 1, 1, 0.3f * op));
                }
                GEnd();
            }
        }

        void DrawTouchButtons(bool[] pressed, float op, bool editor)
        {
            var cur = g.player != null ? g.player.CurrentItem : null;
            Texture2D itemTex = cur.HasValue ? PowerInfo.Tex(cur.Value) : null;
            if (rep)
            {
                GBegin();
                for (int i = 0; i < TouchLayout.Count; i++)
                {
                    if (!TouchLayout.Visible(i)) continue;
                    Vector2 c = TouchLayout.Center(i);
                    float r = TouchLayout.Radius(i);
                    bool p = pressed != null && pressed[i];
                    Color col = TouchCol[i];
                    if (i == (int)TouchLayout.B.Fire && cur.HasValue) col = PowerInfo.Col(cur.Value);
                    float rr = p ? r * 0.93f : r;
                    if (p) Circle(c.x, c.y, r * 1.3f, A(col, 0.22f * op), 36);
                    Circle(c.x, c.y, rr, new Color(0.02f, 0.04f, 0.09f, 0.5f * op), 36);
                    Circle(c.x, c.y, rr * 0.84f, A(col, (p ? 0.42f : 0.08f) * op), 36);
                    Ring(c.x, c.y, rr * 0.9f, rr, A(col, (p ? 1f : 0.75f) * op), 40);
                    Ring(c.x, c.y, rr * 0.76f, rr * 0.8f, new Color(1, 1, 1, 0.16f * op), 24, -0.14f, 0.14f);
                    TouchGlyph(i, c.x, c.y, rr, new Color(1, 1, 1, (p ? 1f : 0.85f) * op), itemTex != null);
                }
                GEnd();
            }
            for (int i = 0; i < TouchLayout.Count; i++)
            {
                if (!TouchLayout.Visible(i) || TouchLbl[i].Length == 0) continue;
                Vector2 c = TouchLayout.Center(i);
                float r = TouchLayout.Radius(i);
                float fs = Mathf.Clamp(r / s * 0.3f, 13f, 30f);
                Color tc = new Color(1, 1, 1, 0.92f * op);
                Italic(true);
                if (i == (int)TouchLayout.B.Fire && itemTex != null)
                {
                    if (rep)
                    {
                        float iw = r * 1.15f, ih = iw * 191f / 256f;
                        var old = GUI.color; GUI.color = new Color(1, 1, 1, op);
                        GUI.DrawTexture(new Rect(c.x - iw * 0.5f, c.y - ih * 0.62f, iw, ih), itemTex, ScaleMode.ScaleToFit, true);
                        GUI.color = old;
                    }
                    Text(c.x - r, c.y + r * 0.28f, r * 2, r * 0.45f, TouchLbl[i], fs * 0.75f, tc, TextAnchor.MiddleCenter);
                }
                else if (i == (int)TouchLayout.B.Gas || i == (int)TouchLayout.B.Brake)
                    Text(c.x - r, c.y + r * 0.1f, r * 2, r * 0.5f, TouchLbl[i], fs, tc, TextAnchor.MiddleCenter);
                else Text(c.x - r, c.y - r * 0.5f, r * 2, r, TouchLbl[i], fs, tc, TextAnchor.MiddleCenter);
                Italic(false);
            }
        }

        void TouchGlyph(int i, float cx, float cy, float r, Color c, bool hasItem)
        {
            switch ((TouchLayout.B)i)
            {
                case TouchLayout.B.Left:
                    Tri(cx - 0.42f * r, cy, cx + 0.22f * r, cy - 0.38f * r, cx + 0.22f * r, cy + 0.38f * r, c); break;
                case TouchLayout.B.Right:
                    Tri(cx + 0.42f * r, cy, cx - 0.22f * r, cy + 0.38f * r, cx - 0.22f * r, cy - 0.38f * r, c); break;
                case TouchLayout.B.Gas:
                    Tri(cx, cy - 0.52f * r, cx + 0.3f * r, cy - 0.18f * r, cx - 0.3f * r, cy - 0.18f * r, c);
                    Tri(cx, cy - 0.32f * r, cx + 0.3f * r, cy + 0.02f * r, cx - 0.3f * r, cy + 0.02f * r, A(c, 0.5f)); break;
                case TouchLayout.B.Brake:
                    Box(cx - 0.28f * r, cy - 0.42f * r, 0.56f * r, 0.12f * r, c);
                    Box(cx - 0.28f * r, cy - 0.22f * r, 0.56f * r, 0.12f * r, A(c, 0.5f)); break;
                case TouchLayout.B.Fire:
                    if (!hasItem)
                    {
                        Ring(cx, cy, 0.3f * r, 0.38f * r, A(c, 0.6f), 24);
                        Box(cx - 0.02f * r, cy - 0.5f * r, 0.04f * r, 0.2f * r, A(c, 0.6f));
                        Box(cx - 0.02f * r, cy + 0.3f * r, 0.04f * r, 0.2f * r, A(c, 0.6f));
                    }
                    break;
                case TouchLayout.B.Cycle:
                    Ring(cx, cy, 0.3f * r, 0.42f * r, c, 20, 0.05f, 0.45f);
                    Ring(cx, cy, 0.3f * r, 0.42f * r, c, 20, 0.55f, 0.95f);
                    Tri(cx - 0.36f * r, cy + 0.02f * r, cx - 0.56f * r, cy - 0.22f * r, cx - 0.16f * r, cy - 0.22f * r, c);
                    Tri(cx + 0.36f * r, cy - 0.02f * r, cx + 0.56f * r, cy + 0.22f * r, cx + 0.16f * r, cy + 0.22f * r, c); break;
                case TouchLayout.B.Pause:
                    Box(cx - 0.28f * r, cy - 0.36f * r, 0.18f * r, 0.72f * r, c);
                    Box(cx + 0.1f * r, cy - 0.36f * r, 0.18f * r, 0.72f * r, c); break;
            }
        }

        // ============================================================ DOKUNMATIK DUZEN EDITORU
        bool touchEdit; int teSel = 2; bool teDrag; Vector2 teGrab;

        public void OpenTouchEditor() { TouchLayout.Load(); touchEdit = true; teSel = (int)TouchLayout.B.Gas; teDrag = false; }

        void DrawTouchEditor()
        {
            if (rep)
            {
                GBegin();
                Box(0, 0, W, H, new Color(0.005f, 0.01f, 0.03f, g.state == Game.State.Menu ? 0.72f : 0.45f));
                // izgara
                for (float gx = 0; gx < W; gx += 120 * s) Box(gx, 0, 1, H, new Color(1, 1, 1, 0.04f));
                for (float gy = 0; gy < H; gy += 120 * s) Box(0, gy, W, 1, new Color(1, 1, 1, 0.04f));
                if (TouchLayout.slideSteer)
                {
                    Box(0, H * 0.3f, W * 0.45f, H * 0.7f, A(Accent, 0.07f));
                    Frame(0, H * 0.3f, W * 0.45f, H * 0.7f, 2 * s, A(Accent, 0.35f));
                }
                GEnd();
            }
            if (TouchLayout.slideSteer)
                Text(20 * s, H * 0.3f + 10 * s, W * 0.45f, 40 * s, "KAYDIRMALI DİREKSİYON ALANI: parmağını sağa sola kaydır", 18, A(Accent, 0.9f));

            bool[] sel = new bool[TouchLayout.Count];
            if (teSel >= 0) sel[teSel] = true;
            DrawTouchButtons(sel, Mathf.Max(0.55f, TouchLayout.opacity), true);
            if (rep && teSel >= 0 && TouchLayout.Visible(teSel))
            {
                GBegin();
                Vector2 c = TouchLayout.Center(teSel);
                float r = TouchLayout.Radius(teSel);
                float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 6f);
                for (int k = 0; k < 16; k++) if ((k & 1) == 0) Ring(c.x, c.y, r * 1.12f, r * 1.12f + 3 * s, new Color(1, 1, 1, 0.6f + 0.4f * pulse), 4, k / 16f, (k + 1) / 16f);
                GEnd();
            }

            // arac cubugu
            float tbw = Mathf.Min(1240 * s, W - 40 * s), tbx = (W - tbw) * 0.5f, tby = 14 * s, rh = 58 * s, gp = 10 * s;
            Rect bar = new Rect(tbx - 12 * s, tby - 8 * s, tbw + 24 * s, rh * 2 + gp + 16 * s);
            if (rep) { GBegin(); Box(bar.x, bar.y, bar.width, bar.height, new Color(0.01f, 0.03f, 0.07f, 0.92f)); Box(bar.x, bar.yMax - 3 * s, bar.width, 3 * s, Accent2); GEnd(); }
            float cw = (tbw - gp * 5) / 6f;
            string nm = teSel >= 0 ? TouchLayout.Names[teSel] : "-";
            Italic(true); Text(tbx, tby, cw * 2, rh, "SEÇİLİ: " + nm, 22, Color.white); Italic(false);
            if (teSel >= 0)
            {
                Text(tbx + (cw + gp) * 2, tby, cw, rh, "BOYUT " + Mathf.RoundToInt(TouchLayout.scale[teSel] * 100) + "%", 19, new Color(0.8f, 0.86f, 1f), TextAnchor.MiddleCenter);
                if (Button(new Rect(tbx + (cw + gp) * 3, tby, cw * 0.48f, rh), "-")) TouchLayout.scale[teSel] = Mathf.Max(0.6f, TouchLayout.scale[teSel] - 0.1f);
                if (Button(new Rect(tbx + (cw + gp) * 3 + cw * 0.52f, tby, cw * 0.48f, rh), "+")) TouchLayout.scale[teSel] = Mathf.Min(1.8f, TouchLayout.scale[teSel] + 0.1f);
            }
            Text(tbx + (cw + gp) * 4, tby, cw, rh, "SAYDAMLIK " + Mathf.RoundToInt(TouchLayout.opacity * 100) + "%", 19, new Color(0.8f, 0.86f, 1f), TextAnchor.MiddleCenter);
            if (Button(new Rect(tbx + (cw + gp) * 5, tby, cw * 0.48f, rh), "-")) TouchLayout.opacity = Mathf.Max(0.25f, TouchLayout.opacity - 0.1f);
            if (Button(new Rect(tbx + (cw + gp) * 5 + cw * 0.52f, tby, cw * 0.48f, rh), "+")) TouchLayout.opacity = Mathf.Min(1f, TouchLayout.opacity + 0.1f);
            float y2 = tby + rh + gp, bw3 = (tbw - gp * 3) / 4f;
            if (Button(new Rect(tbx, y2, bw3 * 1.4f, rh), "DİREKSİYON: " + (TouchLayout.slideSteer ? "KAYDIRMA" : "TUŞLAR")))
            {
                TouchLayout.slideSteer = !TouchLayout.slideSteer;
                if (teSel >= 0 && !TouchLayout.Visible(teSel)) teSel = (int)TouchLayout.B.Gas;
            }
            float rest = (tbw - bw3 * 1.4f - gp * 3) / 3f;
            if (Button(new Rect(tbx + bw3 * 1.4f + gp, y2, rest, rh), "VARSAYILAN")) TouchLayout.ResetDefaults();
            if (Button(new Rect(tbx + bw3 * 1.4f + gp + (rest + gp), y2, rest, rh), "İPTAL")) { TouchLayout.Revert(); touchEdit = false; }
            if (Button(new Rect(tbx + bw3 * 1.4f + gp + (rest + gp) * 2, y2, rest, rh), "KAYDET", true)) { TouchLayout.Save(); touchEdit = false; }
            Text(0, H - 50 * s, W, 40 * s, "Bir tuşu sürükleyerek taşı, seçip boyutunu değiştir. KAYDET ile bitir.", 20, new Color(1, 1, 1, 0.7f), TextAnchor.MiddleCenter);

            // surukleme
            var e = Event.current;
            Vector2 mp = e.mousePosition;
            if (e.type == EventType.MouseDown && !bar.Contains(mp))
            {
                int best = -1; float bd = float.MaxValue;
                for (int i = 0; i < TouchLayout.Count; i++)
                {
                    if (!TouchLayout.Visible(i)) continue;
                    float r = TouchLayout.Radius(i) * 1.3f;
                    float d = (TouchLayout.Center(i) - mp).sqrMagnitude;
                    if (d < r * r && d < bd) { bd = d; best = i; }
                }
                if (best >= 0)
                {
                    teSel = best; teDrag = true; teGrab = TouchLayout.Center(best) - mp; e.Use();
                    Sfx.Play2D(Sfx.Click, 0.4f, 1.3f);
                }
            }
            else if (e.type == EventType.MouseDrag && teDrag && teSel >= 0)
            {
                float r = TouchLayout.Radius(teSel);
                Vector2 c = mp + teGrab;
                c.x = Mathf.Clamp(c.x, r, W - r);
                c.y = Mathf.Clamp(c.y, Mathf.Min(bar.yMax + r, H - r), H - r);
                TouchLayout.pos[teSel] = new Vector2(c.x / W, c.y / H);
                e.Use();
            }
            else if (e.type == EventType.MouseUp) teDrag = false;
        }
    }
}
