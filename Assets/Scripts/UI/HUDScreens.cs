using UnityEngine;

namespace CeyoRush
{
    // Ana menu / garajla ayni neon tarzda diger ekranlar: hizli yaris, ayarlar, kontroller, duraklatma, sonuc.
    public partial class HUD
    {
        // ------------------------------------------------------------ ortak parcalar
        void ScreenTitle(string title, string sub, Color c)
        {
            Italic(true);
            float x = 60 * s, y = 118 * s;
            Color g1 = A(c, 0.35f);
            float o = 3 * s;
            Text(x - o, y, W, 90 * s, title, 70, g1, TextAnchor.MiddleLeft, false);
            Text(x + o, y, W, 90 * s, title, 70, g1, TextAnchor.MiddleLeft, false);
            Text(x, y - o, W, 90 * s, title, 70, g1, TextAnchor.MiddleLeft, false);
            Text(x, y + o, W, 90 * s, title, 70, g1, TextAnchor.MiddleLeft, false);
            Text(x, y, W, 90 * s, title, 70, Color.Lerp(Color.white, c, 0.2f), TextAnchor.MiddleLeft, false);
            Italic(false);
            if (sub.Length > 0) Text(x + 4 * s, y + 84 * s, W, 34 * s, sub, 21, new Color(0.75f, 0.85f, 1f, 0.8f));
            if (rep) { GBegin(); Para(x, y + 120 * s, 520 * s, 4 * s, 3 * s, c); Para(x, y + 128 * s, 260 * s, 2 * s, 1.5f * s, A(c, 0.5f)); GEnd(); }
        }

        void Glass(float x, float y, float w, float h, Color c, float sk = 0)
        {
            if (!rep) return;
            GBegin();
            Color top = new Color(0.04f, 0.08f, 0.2f, 0.82f), bot = new Color(0.01f, 0.025f, 0.08f, 0.9f);
            QuadC(x + sk, y, top, x + w + sk, y, top, x + w, y + h, bot, x, y + h, bot);
            Line(x + sk, y, x + w + sk, y, 2 * s, A(c, 0.8f));
            Line(x, y + h, x + w, y + h, 1.5f * s, A(c, 0.35f));
            GEnd();
        }

        // secenek satiri: solda etiket, sagda < deger >. Donus: -1 / 0 / +1
        int OptionRow(Rect r, string label, string value, Color c)
        {
            bool hover = r.Contains(Event.current.mousePosition);
            float sk = 14 * s;
            if (rep)
            {
                GBegin();
                if (hover) Para(r.x - 4 * s, r.y - 4 * s, r.width + 8 * s, r.height + 8 * s, sk, A(c, 0.18f));
                Color top = hover ? new Color(c.r * 0.3f, c.g * 0.3f, c.b * 0.4f + 0.1f, 0.9f) : new Color(0.04f, 0.08f, 0.2f, 0.82f);
                Color bot = new Color(0.01f, 0.025f, 0.08f, 0.9f);
                QuadC(r.x + sk, r.y, top, r.xMax + sk, r.y, top, r.xMax, r.yMax, bot, r.x, r.yMax, bot);
                Para(r.x, r.y, 6 * s, r.height, sk, c);
                float vx = r.x + r.width * 0.55f, vw = r.width * 0.42f, cy = r.center.y, ah = r.height * 0.18f;
                Tri(vx, cy, vx + ah * 1.2f, cy - ah, vx + ah * 1.2f, cy + ah, A(c, 0.9f));
                Tri(vx + vw, cy, vx + vw - ah * 1.2f, cy + ah, vx + vw - ah * 1.2f, cy - ah, A(c, 0.9f));
                GEnd();
            }
            Italic(true);
            Text(r.x + 28 * s, r.y, r.width * 0.5f, r.height, label, 24, new Color(0.85f, 0.9f, 1f));
            Text(r.x + r.width * 0.55f, r.y, r.width * 0.42f, r.height, value, 26, Color.white, TextAnchor.MiddleCenter);
            Italic(false);
            var e = Event.current;
            if (e.type == EventType.MouseDown && r.Contains(e.mousePosition))
            {
                e.Use();
                Sfx.Play2D(Sfx.Click, 0.6f, 1.1f);
                return e.mousePosition.x < r.x + r.width * 0.55f + r.width * 0.21f && e.mousePosition.x > r.x + r.width * 0.55f ? -1 : 1;
            }
            return 0;
        }

        void KeyChip(float x, float y, string key, string action, Color c)
        {
            lbl.fontSize = Mathf.RoundToInt(18 * s);
            float kw = Mathf.Max(54 * s, lbl.CalcSize(new GUIContent(key)).x + 24 * s);
            if (rep)
            {
                GBegin();
                Box(x, y, kw, 38 * s, A(c, 0.18f));
                Frame(x, y, kw, 38 * s, 1.5f * s, A(c, 0.8f));
                GEnd();
            }
            Text(x, y, kw, 38 * s, key, 18, Color.white, TextAnchor.MiddleCenter, false);
            Text(x + kw + 14 * s, y, 420 * s, 38 * s, action, 19, new Color(0.85f, 0.9f, 1f, 0.9f));
        }

        // pistin kucuk haritasi (kartta)
        void TrackOutline(Rect r, Color c)
        {
            var tr = g.track;
            if (tr == null || tr.P == null || tr.P.Length < 4) return;
            float minx = float.MaxValue, maxx = float.MinValue, minz = float.MaxValue, maxz = float.MinValue;
            int step = Mathf.Max(1, tr.P.Length / 160);
            for (int i = 0; i < tr.P.Length; i += step) { var p = tr.P[i]; minx = Mathf.Min(minx, p.x); maxx = Mathf.Max(maxx, p.x); minz = Mathf.Min(minz, p.z); maxz = Mathf.Max(maxz, p.z); }
            float sc = Mathf.Min(r.width / Mathf.Max(1, maxx - minx), r.height / Mathf.Max(1, maxz - minz)) * 0.88f;
            float ox2 = r.center.x - (minx + maxx) * 0.5f * sc, oy2 = r.center.y + (minz + maxz) * 0.5f * sc;
            Vector2 prev = Vector2.zero, first = Vector2.zero;
            for (int i = 0; i <= tr.P.Length; i += step)
            {
                var p = tr.P[i % tr.P.Length];
                Vector2 q = new Vector2(ox2 + p.x * sc, oy2 - p.z * sc);
                if (i == 0) first = q;
                else
                {
                    Line(prev.x, prev.y, q.x, q.y, 12 * s, A(c, 0.15f));
                    Line(prev.x, prev.y, q.x, q.y, 4.5f * s, c);
                }
                prev = q;
            }
            Line(prev.x, prev.y, first.x, first.y, 4.5f * s, c);
            // baslangic cizgisi
            Circle(first.x, first.y, 9 * s, Color.white, 16);
            Circle(first.x, first.y, 5 * s, new Color(0.05f, 0.05f, 0.08f), 16);
        }

        Color TrackColor(int t)
        {
            var th = TrackDef.All[t].theme;
            return th.neon != null && th.neon.Length > 0 ? Color.Lerp(th.neon[0], Color.white, 0.15f) : Accent;
        }

        // ============================================================ HIZLI YARIS
        void DrawQuickNew()
        {
            MenuBackdrop(false);
            int n = TrackDef.All.Length;
            quickTrack = Mathf.Clamp(quickTrack, 0, n - 1);
            var td = TrackDef.All[quickTrack];
            Color tc = TrackColor(quickTrack);
            ScreenTitle("HIZLI YARIŞ", "Pisti, yönü, tur sayısını ve zamanı seç", tc);

            float x = 60 * s, y = 260 * s, w = 680 * s, rh = 72 * s, gap = 12 * s;
            int d = OptionRow(new Rect(x, y, w, rh), "PİST", td.name, tc);
            if (d != 0) { quickTrack = (quickTrack + d + n) % n; g.LoadTrack(quickTrack, quickReverse); }
            d = OptionRow(new Rect(x, y + (rh + gap), w, rh), "YÖN", quickReverse ? "TERS" : "NORMAL", tc);
            if (d != 0) { quickReverse = !quickReverse; g.LoadTrack(quickTrack, quickReverse); }
            d = OptionRow(new Rect(x, y + (rh + gap) * 2, w, rh), "TUR", quickLaps.ToString(), tc);
            if (d != 0) quickLaps = Mathf.Clamp(quickLaps + d, 1, 9);
            d = OptionRow(new Rect(x, y + (rh + gap) * 3, w, rh), "ZAMAN", Theme.TimeNames[g.timeMode], tc);
            if (d != 0) { g.timeMode = (g.timeMode + d + 3) % 3; g.LoadTrack(quickTrack, quickReverse); }

            QuickEventRows(x, y + (rh + gap) * 4, w, rh, gap, tc);
            float by = y + (rh + gap) * 6 + 16 * s;
            if (Button(new Rect(x, by, w * 0.4f, 76 * s), "GERİ")) menuScreen = Screen2.Main;
            if (Button(new Rect(x + w * 0.44f, by, w * 0.56f, 76 * s), "ARAÇ SEÇ", true))
            {
                pending = new RaceConfig { track = quickTrack, reverse = quickReverse, laps = quickMode == EventMode.Destruction ? 9 : (quickMode == EventMode.Checkpoint ? Mathf.Min(quickLaps, 3) : quickLaps), mode = quickMode, hardcore = quickHard };
                menuScreen = Screen2.Garage; RefreshPreview();
            }

            // sag: pist karti
            float cx = x + w + 120 * s, cw = Mathf.Min(W - cx - 60 * s, 760 * s), cy = 250 * s, ch = Mathf.Min(H - cy - 120 * s, 600 * s);
            if (cw > 200 * s)
            {
                if (rep)
                {
                    GBegin();
                    for (int k = 4; k >= 1; k--) { float e = k * 8 * s; Box(cx - e, cy - e, cw + 2 * e, ch + 2 * e, A(tc, 0.05f / k)); }
                    GradBox(cx, cy, cw, ch, new Color(tc.r * 0.25f, tc.g * 0.25f, tc.b * 0.35f, 0.9f), new Color(0.01f, 0.02f, 0.06f, 0.95f));
                    Frame(cx, cy, cw, ch, 2.5f * s, A(tc, 0.9f));
                    Box(cx, cy + ch - 6 * s, cw, 6 * s, tc);
                    TrackOutline(new Rect(cx + 30 * s, cy + 90 * s, cw - 60 * s, ch - 200 * s), tc);
                    GEnd();
                }
                Italic(true);
                NeonText(cx, cy + 14 * s, cw, 70 * s, td.name, 50, tc, 1f);
                Italic(false);
                Text(cx + 30 * s, cy + ch - 104 * s, cw - 60 * s, 40 * s, td.sub, 20, new Color(0.8f, 0.88f, 1f));
                Text(cx + 30 * s, cy + ch - 62 * s, cw - 60 * s, 40 * s, (g.track.Length / 1000f).ToString("0.0") + " km   •   " + quickLaps + " TUR" + (quickReverse ? "   •   TERS" : ""), 22, Color.white);
                var th = td.theme;
                string wx = th.rain ? "YAĞMUR" : (th.night ? "GECE" : "GÜNDÜZ");
                Text(cx + 30 * s, cy + ch - 62 * s, cw - 60 * s, 40 * s, wx, 22, A(tc, 1f), TextAnchor.MiddleRight);
            }
            Footer("PİST / YÖN / TUR SATIRINA DOKUN: DEĞİŞTİR        ESC  GERİ");
        }

        // ============================================================ AYARLAR
        void DrawSettingsNew()
        {
            MenuBackdrop(false);
            Color c = new Color(0.72f, 0.5f, 1f);
            ScreenTitle("AYARLAR", "Grafik, ses ve görünüm", c);
            float x = 60 * s, y = 280 * s, w = 760 * s, rh = 72 * s, gap = 12 * s;
            int gd = OptionRow(new Rect(x, y, w, rh), "GRAFİK", Game.QualityNames[g.quality], c);
            if (gd != 0) { g.quality = (g.quality + gd + 4) % 4; g.autoQ = false; g.ApplyQuality(); }
            if (OptionRow(new Rect(x, y + (rh + gap), w, rh), "HAREKET BULANIKLIĞI", g.blurOn ? "AÇIK" : "KAPALI", c) != 0) { g.blurOn = !g.blurOn; g.ApplyQuality(); }
            if (OptionRow(new Rect(x, y + (rh + gap) * 2, w, rh), "DİKİZ AYNASI", showMirror ? "AÇIK" : "KAPALI", c) != 0) showMirror = !showMirror;
            int d = OptionRow(new Rect(x, y + (rh + gap) * 3, w, rh), "SES", Mathf.RoundToInt(Sfx.master * 100) + "%", c);
            if (d != 0) { Sfx.master = Mathf.Clamp01(Mathf.Round((Sfx.master + d * 0.1f) * 10f) / 10f); PlayerPrefs.SetFloat("vol", Sfx.master); }
            int md = OptionRow(new Rect(x, y + (rh + gap) * 4, w, rh), "MÜZİK", Mathf.RoundToInt(Music.volume * 100) + "%", c);
            if (md != 0) { Music.volume = Mathf.Clamp01(Mathf.Round((Music.volume + md * 0.1f) * 10f) / 10f); PlayerPrefs.SetFloat("mus", Music.volume); }
            float by = y + (rh + gap) * 5 + 10 * s;
            if (Button(new Rect(x, by, w, 76 * s), "DOKUNMATİK TUŞ DÜZENİ")) OpenTouchEditor();
            if (Button(new Rect(x, by + 92 * s, w * 0.4f, 76 * s), "GERİ")) menuScreen = Screen2.Main;
            if (Button(new Rect(x + w * 0.44f, by + 92 * s, w * 0.56f, 76 * s), "YÖNETİCİ")) OpenAdmin();
            // kayit: kod olarak kopyala / panodan yukle (uygulama silinse bile ilerleme geri gelir)
            float sy = by + 184 * s;
            if (Button(new Rect(x, sy, w * 0.48f, 76 * s), "KAYDI KOPYALA"))
            {
                SaveBackup.WriteFile(); GUIUtility.systemCopyBuffer = SaveBackup.Export();
                saveMsg = "KAYIT KODU PANOYA KOPYALANDI"; saveMsgT = Time.unscaledTime + 4f;
            }
            if (Button(new Rect(x + w * 0.52f, sy, w * 0.48f, 76 * s), "KAYDI YÜKLE"))
            {
                if (SaveBackup.Import(GUIUtility.systemCopyBuffer)) { saveMsg = "KAYIT YÜKLENDİ  -  OYUNU YENİDEN AÇ"; }
                else saveMsg = "PANODA GEÇERLİ KAYIT KODU YOK";
                saveMsgT = Time.unscaledTime + 5f;
            }
            if (Time.unscaledTime < saveMsgT) Text(x, sy + 80 * s, w, 36 * s, saveMsg, 22, new Color(1f, 0.9f, 0.4f), TextAnchor.MiddleCenter);
            Footer("SATIRA DOKUN: DEĞİŞTİR        ESC  GERİ");
        }

        string saveMsg = ""; float saveMsgT;

        // ============================================================ KONTROLLER
        void DrawControlsNew()
        {
            MenuBackdrop(false);
            Color c = new Color(0.4f, 1f, 0.5f);
            ScreenTitle("KONTROLLER", "Klavye, oyun kolu ve dokunmatik", c);
            float y = 300 * s, gap = 30 * s;
            float pw = Mathf.Min(560 * s, (W - 120 * s - gap * 2) / 3f), ph = Mathf.Min(H - y - 220 * s, 470 * s);
            string[] heads = { "KLAVYE", "OYUN KOLU", "DOKUNMATİK" };
            Color[] cols = { Accent, Accent2, new Color(1f, 0.75f, 0.25f) };
            string[][] keys =
            {
                new[] { "W S", "GAZ / FREN", "A D", "DİREKSİYON", "SPACE", "EL FRENİ / DRİFT", "YUKARI OK", "GÜCÜ KULLAN", "AŞAĞI OK", "ARKAYA KULLAN", "SOL OK", "GÜÇ SEÇ", "SAĞ OK", "GÜCÜ YOLA AT", "ESC", "DURAKLAT" },
                new[] { "SOL ÇUBUK / OK", "DİREKSİYON", "R2 / L2", "GAZ / FREN", "X (ÇAPRAZ) / A", "GÜCÜ KULLAN", "X + GERİ", "ARKAYA KULLAN", "KARE / X", "GÜÇ SEÇ", "YUVARLAK / B", "EL FRENİ", "ÜÇGEN / Y", "GÜCÜ YOLA AT", "OPTIONS / START", "DURAKLAT" },
                new[] { "GAZ", "SAĞ ALT", "FREN", "GAZIN SOLU", "DRİFT", "FRENİN ÜSTÜ", "ATEŞ", "SAĞ ORTA", "GERİ", "ATEŞİN SOLU", "SEÇ", "ALT ORTA", "II", "DURAKLAT", "SOL / SAĞ", "veya KAYDIRMA" },
            };
            for (int p = 0; p < 3; p++)
            {
                float px = 60 * s + p * (pw + gap);
                Glass(px, y, pw, ph, cols[p], 0);
                Italic(true); Text(px + 22 * s, y + 10 * s, pw, 50 * s, heads[p], 30, cols[p]); Italic(false);
                float ky = y + 70 * s, kgap = Mathf.Min(48 * s, (ph - 84 * s) / 8f);
                for (int k = 0; k < keys[p].Length; k += 2) { KeyChip(px + 22 * s, ky, keys[p][k], keys[p][k + 1], cols[p]); ky += kgap; }
            }
            float by = y + ph + 26 * s;
            if (Button(new Rect(60 * s, by, 300 * s, 76 * s), "GERİ")) menuScreen = Screen2.Main;
            if (Button(new Rect(380 * s, by, 520 * s, 76 * s), "DOKUNMATİK TUŞ DÜZENİ", true)) OpenTouchEditor();
            Footer("İPUCU: DRİFT BİTİNCE KISA HIZ ARTIŞI KAZANIRSIN  •  KOMBO 5 SN İÇİNDE ARDIŞIK HAREKETLE ARTAR");
        }

        // ============================================================ DURAKLATMA
        void DrawPauseNew()
        {
            var p = g.player;
            if (rep)
            {
                GBegin();
                Box(0, 0, W, H, new Color(0.005f, 0.01f, 0.03f, 0.55f));
                Color d0 = new Color(0.005f, 0.012f, 0.035f, 0.95f), d1 = new Color(0.005f, 0.012f, 0.035f, 0f);
                QuadC(0, 0, d0, W * 0.55f, 0, d1, W * 0.42f, H, d1, 0, H, d0);
                GEnd();
            }
            ScreenTitle("DURAKLATILDI", g.track != null ? TrackDef.All[Mathf.Clamp(g.cfg != null ? g.cfg.track : 0, 0, TrackDef.All.Length - 1)].name + "   •   TUR " + Mathf.Clamp(p != null ? p.lap : 1, 1, Game.TotalLaps) + "/" + Game.TotalLaps + "   •   SIRA " + (p != null ? p.place : 1) + "/" + g.cars.Count : "", Accent2);
            float x = 60 * s, y = 300 * s, w = 600 * s, bh = 76 * s, gap = 14 * s;
            if (Button(new Rect(x, y, w, bh), "DEVAM ET", true)) g.SetPaused(false);
            if (Button(new Rect(x, y + (bh + gap), w, bh), "YENİDEN BAŞLAT")) g.StartRace(g.cfg);
            if (Button(new Rect(x, y + (bh + gap) * 2, w * 0.58f, bh), "DOKUNMATİK TUŞ DÜZENİ")) OpenTouchEditor();
            if (Button(new Rect(x + w * 0.62f, y + (bh + gap) * 2, w * 0.38f, bh), "YÖNETİCİ")) { g.SetPaused(false); OpenAdmin(); }
            if (Button(new Rect(x, y + (bh + gap) * 3, w, bh), "ANA MENÜ")) { g.ToMenu(); menuScreen = Screen2.Main; RefreshPreview(); }
            int d = OptionRow(new Rect(x, y + (bh + gap) * 4 + 10 * s, w, bh), "SES", Mathf.RoundToInt(Sfx.master * 100) + "%", Accent2);
            if (d != 0) { Sfx.master = Mathf.Clamp01(Mathf.Round((Sfx.master + d * 0.1f) * 10f) / 10f); PlayerPrefs.SetFloat("vol", Sfx.master); }
        }

        // ============================================================ SONUC
        void DrawResultsNew()
        {
            if (DrawResultSequence()) return;
            var p = g.player;
            var sc = g.score;
            var st = sc.stats;
            if (rep)
            {
                GBegin();
                Box(0, 0, W, H, new Color(0.005f, 0.01f, 0.03f, 0.72f));
                GradBox(0, 0, W, 120 * s, new Color(0.005f, 0.012f, 0.035f, 0.9f), new Color(0, 0, 0, 0));
                Box(0, H - 3 * s, W, 3 * s, A(Accent2, 0.6f));
                GEnd();
            }
            bool pod = p.place <= 3;
            Color tc = p.place == 1 ? new Color(1f, 0.8f, 0.25f) : (pod ? new Color(0.35f, 0.9f, 1f) : Accent2);
            string title = p.place == 1 ? "ZAFER!" : (pod ? "PODYUM!" : "YARIŞ BİTTİ");
            ScreenTitle(title, (g.cfg != null && g.cfg.Career ? Career.Tiers[g.cfg.tier].events[g.cfg.ev].name + "   •   " : "") + TrackDef.All[Mathf.Clamp(g.cfg.track, 0, TrackDef.All.Length - 1)].name, tc);
            Italic(true);
            Text(W - 520 * s, 100 * s, 460 * s, 120 * s, p.place + "/" + g.cars.Count, 96, tc, TextAnchor.MiddleRight);
            Italic(false);

            // sol: siralama
            float tx = 60 * s, ty = 290 * s, tw = Mathf.Min(W * 0.5f, 900 * s);
            float rowH = Mathf.Min(76 * s, (H - ty - (g.careerResult != null ? 290 : 160) * s) / Mathf.Max(1, g.cars.Count));
            float winner = g.standings.Count > 0 && g.standings[0].finished ? g.standings[0].finishTime : 0;
            for (int i = 0; i < g.standings.Count; i++)
            {
                var c = g.standings[i];
                float ry = ty + i * rowH;
                float sk = 12 * s;
                if (rep)
                {
                    GBegin();
                    Color top = c.isPlayer ? new Color(tc.r * 0.45f, tc.g * 0.45f, tc.b * 0.5f, 0.92f) : new Color(0.04f, 0.08f, 0.2f, 0.78f);
                    Color bot = new Color(0.01f, 0.025f, 0.08f, 0.88f);
                    QuadC(tx + sk, ry, top, tx + tw + sk, ry, top, tx + tw, ry + rowH - 6 * s, bot, tx, ry + rowH - 6 * s, bot);
                    if (c.isPlayer) { Line(tx + sk, ry, tx + tw + sk, ry, 2.5f * s, tc); Line(tx, ry + rowH - 6 * s, tx + tw, ry + rowH - 6 * s, 2.5f * s, tc); }
                    Para(tx + 84 * s, ry + 8 * s, 10 * s, rowH - 22 * s, 4 * s, c.color);
                    GEnd();
                }
                float fs = Mathf.Min(26, rowH / s * 0.42f);
                Italic(true);
                Text(tx + 18 * s, ry, 70 * s, rowH - 6 * s, (i + 1).ToString(), fs * 1.5f, i < 3 ? new Color(1f, 0.82f, 0.3f) : Color.white, TextAnchor.MiddleCenter);
                Text(tx + 108 * s, ry, 330 * s, rowH - 6 * s, c.driverName, fs, Color.white);
                Italic(false);
                Text(tx + 380 * s, ry, 300 * s, rowH - 6 * s, c.model.name, fs * 0.8f, new Color(0.8f, 0.86f, 1f, 0.8f));
                string t = c.finished ? (i == 0 ? FormatTime(c.finishTime) : "+" + FormatTime(c.finishTime - winner)) : (c.wrecked ? "İMHA" : "TUR " + Mathf.Clamp(c.lap, 1, Game.TotalLaps));
                Text(tx, ry, tw - 20 * s, rowH - 6 * s, t, fs * 0.9f, c.finished ? Color.white : new Color(1, 1, 1, 0.5f), TextAnchor.MiddleRight);
            }

            // sag: buyuk karolar + istatistikler
            float sx = tx + tw + 60 * s, sw = W - sx - 60 * s, sy = ty;
            string[] bigL = { "PUAN", "TARAFTAR", "EN İYİ TUR" };
            string[] bigV = { sc.points.ToString("N0"), sc.fans.ToString("N0"), st.bestLap < 9999 ? FormatTime(st.bestLap) : "-" };
            Color[] bigC = { Accent, new Color(1f, 0.75f, 0.25f), Accent2 };
            float bw3 = (sw - 2 * 16 * s) / 3f, bh3 = 120 * s;
            for (int k = 0; k < 3; k++)
            {
                float bx = sx + k * (bw3 + 16 * s);
                Glass(bx, sy, bw3, bh3, bigC[k]);
                Text(bx + 16 * s, sy + 8 * s, bw3, 34 * s, bigL[k], 18, A(bigC[k], 1f));
                Italic(true); Text(bx, sy + 40 * s, bw3 - 16 * s, 70 * s, bigV[k], 40, Color.white, TextAnchor.MiddleRight); Italic(false);
            }
            string[,] rows =
            {
                { "YARIŞ SÜRESİ", FormatTime(p.finishTime) }, { "EN YÜKSEK HIZ", Mathf.RoundToInt(p.topSpeed) + " km/s" },
                { "SOLLAMA", st.overtakes.ToString() }, { "İSABET", st.hits.ToString() },
                { "İMHA", st.takedowns.ToString() }, { "PİSTTEN SAVURMA", st.knockoffs.ToString() },
                { "DRİFT SÜRESİ", st.driftTime.ToString("0.0") + " sn" }, { "EN UZUN DRİFT", st.bestDrift.ToString("0.0") + " sn" },
                { "ALINAN HASAR", Mathf.RoundToInt(st.damageTaken).ToString() }, { "KALKAN SAVUNMASI", st.blocks.ToString() },
                { "GÜÇ TOPLANAN", st.pickups.ToString() }, { "GÜÇ KULLANILAN", st.powerupsUsed.ToString() },
            };
            int nr = rows.GetLength(0);
            float gy = sy + bh3 + 24 * s, half = (sw - 16 * s) / 2f;
            float rh = Mathf.Min(48 * s, (H - gy - 150 * s) / (nr / 2));
            for (int i = 0; i < nr; i++)
            {
                float rx = sx + (i % 2) * (half + 16 * s), ry2 = gy + (i / 2) * rh;
                if (rep) { GBegin(); Box(rx, ry2, half, rh - 5 * s, new Color(0.03f, 0.06f, 0.15f, 0.75f)); Box(rx, ry2, 4 * s, rh - 5 * s, A(Accent, 0.7f)); GEnd(); }
                Text(rx + 16 * s, ry2, half, rh - 5 * s, rows[i, 0], 17, new Color(0.8f, 0.86f, 1f));
                Text(rx, ry2, half - 14 * s, rh - 5 * s, rows[i, 1], 20, Color.white, TextAnchor.MiddleRight);
            }

            // kariyer sonucu
            var cr = g.careerResult;
            if (cr != null)
            {
                float cx = tx, cyy = H - 250 * s, cw2 = tw;
                Glass(cx, cyy, cw2, 130 * s, new Color(1f, 0.75f, 0.25f), 12 * s);
                if (rep)
                {
                    GBegin();
                    string[] ln = { "İLK 3", g.cfg.boss != null ? "LİDERİ GEÇ" : "TARAFTAR", "BİRİNCİ" };
                    Color[] on = { new Color(0.35f, 0.8f, 1f), g.cfg.boss != null ? new Color(1f, 0.35f, 0.55f) : new Color(1f, 0.8f, 0.25f), new Color(1f, 0.88f, 0.35f) };
                    for (int k = 0; k < 3; k++)
                    {
                        bool lit = (cr.newMask & (1 << k)) != 0;
                        float lx = cx + 70 * s + k * 120 * s, ly = cyy + 56 * s;
                        if (lit) Circle(lx, ly, 38 * s, A(on[k], 0.3f), 24);
                        Circle(lx, ly, 26 * s, lit ? on[k] : new Color(0.5f, 0.55f, 0.65f, 0.3f), 24);
                        Ring(lx, ly, 21 * s, 26 * s, new Color(1, 1, 1, lit ? 0.8f : 0.2f), 24);
                    }
                    GEnd();
                }
                string[] ln2 = { "İLK 3", g.cfg.boss != null ? "LİDERİ GEÇ" : "TARAFTAR", "BİRİNCİ" };
                for (int k = 0; k < 3; k++) Text(cx + 10 * s + k * 120 * s, cyy + 88 * s, 120 * s, 30 * s, ln2[k], 14, new Color(1, 1, 1, 0.75f), TextAnchor.MiddleCenter);
                string msg = "+" + cr.fansEarned.ToString("N0") + " TARAFTAR" + (cr.gained > 0 ? "   +" + cr.gained + " IŞIK" : "");
                if (cr.bossWon) msg += "   LİDER YENİLDİ!";
                if (cr.tierUnlocked) msg += "   YENİ LİG!";
                Italic(true); Text(cx + 400 * s, cyy + 14 * s, cw2 - 420 * s, 50 * s, msg, 24, new Color(1f, 0.85f, 0.4f)); Italic(false);
                if (cr.unlockedCars.Length > 0) Text(cx + 400 * s, cyy + 66 * s, cw2 - 420 * s, 40 * s, "YENİ ARAÇ: " + cr.unlockedCars, 19, new Color(0.4f, 1f, 0.5f));
            }

            float bw = 380 * s, bh = 76 * s, by = H - bh - 40 * s;
            if (Button(new Rect(W - bw * 2 - 80 * s, by, bw, bh), "TEKRAR YARIŞ", true)) g.StartRace(g.cfg);
            if (g.cfg.Career)
            {
                if (Button(new Rect(W - bw - 60 * s, by, bw, bh), "KARİYER")) { g.ToMenu(); menuScreen = Screen2.League; careerTier = Mathf.Clamp(g.cfg.tier, 0, Career.Tiers.Length - 1); RefreshPreview(); }
            }
            else if (Button(new Rect(W - bw - 60 * s, by, bw, bh), "ANA MENÜ")) { g.ToMenu(); menuScreen = Screen2.Main; RefreshPreview(); }
        }
    }
}
