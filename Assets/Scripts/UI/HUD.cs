using System.Collections.Generic;
using UnityEngine;

namespace CeyoRush
{
    // Tum arayuz: yaris HUD'u, menuler, sonuc ekrani, dokunmatik kontroller (IMGUI + GL cizim).
    public class HUD : MonoBehaviour
    {
        Game g;
        float s; // olcek
        float W, H;

        // uyarilar (her kare Game tarafindan ayarlanir)
        public bool alertMissile, alertMine, alertShock, alertDamage, alertWrongWay;
        public bool showMirror = true;
        public float damageFlash;

        class Msg { public string text; public Color col; public float t; public float dur; public int fans; }
        readonly List<Msg> feed = new List<Msg>();
        readonly List<Msg> warns = new List<Msg>();
        string bigText; Color bigCol; float bigT = 99;
        float itemUsedT = 99; PowerType itemUsedType;
        float itemGainT = 99;
        float comboLostT = 99;
        int displayedPoints, displayedFans;

        enum Screen2 { Main, Garage, Controls, Settings, Career, Quick }
        RaceConfig pending = new RaceConfig();
        int careerTier;
        int quickTrack; bool quickReverse; int quickLaps = 3;
        Screen2 menuScreen = Screen2.Main;

        GUIStyle lbl, btn, btnSel;
        Texture2D texBtn, texBtnHover, texBtnActive, texBtnSel;
        Vector2[] mapPts;
        GameObject preview;

        static readonly Color Panel = new Color(0.02f, 0.05f, 0.1f, 0.72f);
        static readonly Color PanelDark = new Color(0.01f, 0.02f, 0.05f, 0.85f);
        static readonly Color Accent = new Color(0.25f, 0.62f, 1f, 1f);
        static readonly Color Accent2 = new Color(1f, 0.32f, 0.62f, 1f);

        // Hata yakalayici: telefonda bir sey bozulursa sebebi ekranda gorunsun.
        string errText; float errT = 99;
        void OnEnable() { Application.logMessageReceived += OnLog; }
        void OnDisable() { Application.logMessageReceived -= OnLog; }
        void OnLog(string cond, string stack, LogType type)
        {
            if (type != LogType.Exception && type != LogType.Error) return;
            string st = stack ?? "";
            int nl = 0, cut = st.Length;
            for (int i = 0; i < st.Length; i++) if (st[i] == '\n' && ++nl == 3) { cut = i; break; }
            errText = "HATA: " + cond + "\n" + st.Substring(0, cut);
            if (errText.Length > 400) errText = errText.Substring(0, 400);
            errT = 0;
        }

        void DrawError()
        {
            if (errText == null || errT > 20f) return;
            float w = W - 40 * s, h = 120 * s;
            if (rep) { GBegin(); Box(20 * s, 20 * s, w, h, new Color(0.5f, 0f, 0f, 0.85f)); GEnd(); }
            var old = lbl.wordWrap; lbl.wordWrap = true;
            Text(32 * s, 24 * s, w - 24 * s, h - 8 * s, errText, 16, Color.white, TextAnchor.UpperLeft, false);
            lbl.wordWrap = old;
        }

        void Start()
        {
            g = Game.I;
            BuildMapPts();
            quickTrack = PlayerPrefs.GetInt("track", 0);
            careerTier = Mathf.Clamp(Career.unlockedTier, 0, Career.Tiers.Length - 1);
            texBtn = Solid(new Color(0.04f, 0.09f, 0.18f, 0.88f));
            texBtnHover = Solid(new Color(0.1f, 0.28f, 0.55f, 0.95f));
            texBtnActive = Solid(new Color(0.2f, 0.5f, 0.95f, 1f));
            texBtnSel = Solid(new Color(0.75f, 0.2f, 0.5f, 0.95f));
            RefreshPreview();
        }

        void BuildMapPts()
        {
            var tr = g.track;
            var pts = new List<Vector2>();
            for (int i = 0; i < tr.N; i += 3) pts.Add(new Vector2(tr.P[i].x, tr.P[i].z));
            mapPts = pts.ToArray();
            boundsReady = false;
        }

        public void OnTrackChanged()
        {
            BuildMapPts();
            if (preview != null) RefreshPreview();
        }

        static Texture2D Solid(Color c)
        {
            var t = new Texture2D(1, 1);
            t.SetPixel(0, 0, c); t.Apply();
            return t;
        }

        void InitStyles()
        {
            if (lbl == null)
            {
                lbl = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, wordWrap = false, clipping = TextClipping.Overflow };
                lbl.normal.textColor = Color.white;
                btn = new GUIStyle(GUI.skin.button) { fontStyle = FontStyle.Bold };
                btn.normal.background = texBtn; btn.hover.background = texBtnHover; btn.active.background = texBtnActive;
                btn.focused.background = texBtn;
                btn.normal.textColor = Color.white; btn.hover.textColor = Color.white; btn.active.textColor = Color.white;
                btn.border = new RectOffset(0, 0, 0, 0);
                btnSel = new GUIStyle(btn);
                btnSel.normal.background = texBtnSel; btnSel.hover.background = texBtnSel;
            }
            btn.fontSize = Mathf.Max(10, Mathf.RoundToInt(30 * s));
            btnSel.fontSize = btn.fontSize;
        }

        // ------------------------------------------------------------ dis API
        public void Warn(string text, Color c, float dur)
        {
            foreach (var w in warns) if (w.text == text) { w.t = 0; return; }
            warns.Add(new Msg { text = text, col = c, t = 0, dur = dur });
            if (warns.Count > 4) warns.RemoveAt(0);
        }

        public void Feed(string text, Color c, int fans = 0)
        {
            feed.Insert(0, new Msg { text = text, col = c, t = 0, dur = 3.2f, fans = fans });
            if (feed.Count > 6) feed.RemoveAt(feed.Count - 1);
        }

        public void BigText(string t, Color c) { bigText = t; bigCol = c; bigT = 0; }
        public void DamageFlash(float k) { damageFlash = Mathf.Max(damageFlash, k); }
        public void ItemUsed(PowerType t) { itemUsedT = 0; itemUsedType = t; }
        public void ItemGained(PowerType t) { itemGainT = 0; }
        public void ComboLost() { comboLostT = 0; }
        public void OnRaceStart() { feed.Clear(); warns.Clear(); bigT = 99; displayedPoints = 0; displayedFans = 0; if (preview != null) preview.SetActive(false); }
        public void OnResults() { }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            foreach (var m in feed) m.t += dt;
            feed.RemoveAll(m => m.t > m.dur);
            foreach (var m in warns) m.t += dt;
            warns.RemoveAll(m => m.t > m.dur);
            errT += dt;
            bigT += dt;
            if (g.state != Game.State.Menu && g.state != Game.State.Results && !g.paused) UpdateHudMotion(dt); itemUsedT += dt; itemGainT += dt; comboLostT += dt;
            damageFlash = Mathf.MoveTowards(damageFlash, 0, dt * 2.5f);
            displayedPoints = (int)Mathf.MoveTowards(displayedPoints, g.score.points, Mathf.Max(20, Mathf.Abs(g.score.points - displayedPoints) * 6f) * dt);
            displayedFans = (int)Mathf.MoveTowards(displayedFans, g.score.fans, Mathf.Max(10, Mathf.Abs(g.score.fans - displayedFans) * 6f) * dt);
            if (g.state == Game.State.Menu && preview != null)
            {
                if (!preview.activeSelf) preview.SetActive(true);
                preview.transform.Rotate(0, 18f * dt, 0);
            }
            if (g.cam != null) g.cam.showcase = (g.state == Game.State.Menu && menuScreen == Screen2.Garage && preview != null) ? preview.transform : null;
        }

        public void RefreshPreview()
        {
            if (preview != null) Destroy(preview);
            var tr = g.track;
            int i = tr.Wrap(30);
            preview = new GameObject("Vitrin");
            preview.transform.position = tr.P[i] + tr.R[i] * 4f;
            CarBuilder.Build(preview, CarModel.All[g.selectedModel], Game.PlayerColors[g.selectedColor], true, 0);
            preview.SetActive(g.state == Game.State.Menu);
        }

        // ------------------------------------------------------------ GL yardimcilari (GUI koordinatlari)
        bool rep;
        void GBegin() { GL.PushMatrix(); Res.UIMat.SetPass(0); GL.LoadPixelMatrix(); GL.Begin(GL.TRIANGLES); }
        void GEnd() { GL.End(); GL.PopMatrix(); }
        // HUD hareketi: yaris sirasinda tum HUD aracin ivmesiyle hafifce kayar, yatar ve carpmada titrer
        float ox, oy, roll;
        void V(float x, float y) { GL.Vertex3(x + ox, H - (y + oy + (x - W * 0.5f) * roll), 0); }
        Vector2 hudOfs, hudOfsVel; float hudRoll, hudRollVel, jolt; Vector3 prevPV;
        public void Jolt(float a) { jolt = Mathf.Min(1.5f, jolt + a); }
        void UpdateHudMotion(float dt)
        {
            var p = g.player;
            if (p == null || dt <= 0) { hudOfs = Vector2.zero; hudRoll = 0; return; }
            Vector3 v = p.vel;
            Vector3 a = (v - prevPV) / dt; prevPV = v;
            if (a.sqrMagnitude > 2500f) a = Vector3.zero;   // isinlanma/carpma sicramasi
            float lat = Vector3.Dot(a, p.Right), lon = Vector3.Dot(a, p.Forward);
            Vector2 tgt = new Vector2(-lat * 2.2f, lon * 1.6f) * s;
            tgt = Vector2.ClampMagnitude(tgt, 26f * s);
            float tRoll = Mathf.Clamp(lat * 0.0009f, -0.012f, 0.012f);
            // yay-sonumleyici: hedefe salinarak oturur
            hudOfsVel += ((tgt - hudOfs) * 60f - hudOfsVel * 9f) * dt;
            hudOfs += hudOfsVel * dt;
            hudRollVel += ((tRoll - hudRoll) * 50f - hudRollVel * 8f) * dt;
            hudRoll += hudRollVel * dt;
            jolt = Mathf.MoveTowards(jolt, 0, dt * 2.2f);
        }
        void Tri(float x0, float y0, float x1, float y1, float x2, float y2, Color c) { GL.Color(c); V(x0, y0); V(x1, y1); V(x2, y2); }
        void Quad(float x0, float y0, float x1, float y1, float x2, float y2, float x3, float y3, Color c)
        {
            GL.Color(c); V(x0, y0); V(x1, y1); V(x2, y2); V(x0, y0); V(x2, y2); V(x3, y3);
        }
        void Box(float x, float y, float w, float h, Color c) { Quad(x, y, x + w, y, x + w, y + h, x, y + h, c); }
        void Para(float x, float y, float w, float h, float skew, Color c) { Quad(x + skew, y, x + w + skew, y, x + w, y + h, x, y + h, c); }
        void GradBox(float x, float y, float w, float h, Color top, Color bot)
        {
            GL.Color(top); V(x, y); V(x + w, y); GL.Color(bot); V(x + w, y + h);
            GL.Color(top); V(x, y); GL.Color(bot); V(x + w, y + h); V(x, y + h);
        }
        void Circle(float cx, float cy, float r, Color c, int seg = 32)
        {
            for (int i = 0; i < seg; i++)
            {
                float a0 = i / (float)seg * Mathf.PI * 2, a1 = (i + 1) / (float)seg * Mathf.PI * 2;
                Tri(cx, cy, cx + Mathf.Cos(a0) * r, cy + Mathf.Sin(a0) * r, cx + Mathf.Cos(a1) * r, cy + Mathf.Sin(a1) * r, c);
            }
        }
        void Ring(float cx, float cy, float r0, float r1, Color c, int seg = 48, float from = 0, float to = 1)
        {
            for (int i = 0; i < seg; i++)
            {
                float t0 = Mathf.Lerp(from, to, i / (float)seg), t1 = Mathf.Lerp(from, to, (i + 1) / (float)seg);
                float a0 = t0 * Mathf.PI * 2 - Mathf.PI * 0.5f, a1 = t1 * Mathf.PI * 2 - Mathf.PI * 0.5f;
                Quad(cx + Mathf.Cos(a0) * r0, cy + Mathf.Sin(a0) * r0, cx + Mathf.Cos(a0) * r1, cy + Mathf.Sin(a0) * r1,
                     cx + Mathf.Cos(a1) * r1, cy + Mathf.Sin(a1) * r1, cx + Mathf.Cos(a1) * r0, cy + Mathf.Sin(a1) * r0, c);
            }
        }
        void Line(float x0, float y0, float x1, float y1, float w, Color c)
        {
            Vector2 d = new Vector2(x1 - x0, y1 - y0);
            if (d.sqrMagnitude < 1e-4f) return;
            Vector2 n = new Vector2(-d.y, d.x).normalized * w * 0.5f;
            Quad(x0 + n.x, y0 + n.y, x1 + n.x, y1 + n.y, x1 - n.x, y1 - n.y, x0 - n.x, y0 - n.y, c);
        }
        void Frame(float x, float y, float w, float h, float t, Color c)
        {
            Box(x, y, w, t, c); Box(x, y + h - t, w, t, c); Box(x, y, t, h, c); Box(x + w - t, y, t, h, c);
        }

        // ------------------------------------------------------------ metin
        void Text(float x, float y, float w, float h, string t, float size, Color c, TextAnchor a = TextAnchor.MiddleLeft, bool shadow = true)
        {
            lbl.fontSize = Mathf.Max(8, Mathf.RoundToInt(size * s));
            lbl.alignment = a;
            if (ox != 0 || oy != 0 || roll != 0) { y += oy + (x + w * 0.5f - W * 0.5f) * roll; x += ox; }
            if (shadow)
            {
                lbl.normal.textColor = new Color(0, 0, 0, c.a * 0.7f);
                GUI.Label(new Rect(x + 2 * s, y + 2 * s, w, h), t, lbl);
            }
            lbl.normal.textColor = c;
            GUI.Label(new Rect(x, y, w, h), t, lbl);
        }

        // Modern buton: egik (paralelkenar) koyu cam panel, solda renkli serit, ustunde ince parlak cizgi, italik yazi.
        bool Button(Rect r, string t, bool selected = false)
        {
            bool hover = r.Contains(Event.current.mousePosition);
            if (rep)
            {
                float sk = Mathf.Min(r.height * 0.28f, 22 * s);
                GBegin();
                Color top = selected ? new Color(0.85f, 0.18f, 0.5f, 0.95f) : (hover ? new Color(0.12f, 0.32f, 0.62f, 0.95f) : new Color(0.03f, 0.07f, 0.14f, 0.82f));
                Color bot = selected ? new Color(0.45f, 0.06f, 0.28f, 0.95f) : (hover ? new Color(0.05f, 0.16f, 0.36f, 0.95f) : new Color(0.01f, 0.03f, 0.07f, 0.82f));
                GL.Color(top); V(r.x + sk, r.y); V(r.xMax, r.y); GL.Color(bot); V(r.xMax - sk, r.yMax);
                GL.Color(top); V(r.x + sk, r.y); GL.Color(bot); V(r.xMax - sk, r.yMax); V(r.x, r.yMax);
                Color stripe = selected ? new Color(1f, 0.75f, 0.9f) : (hover ? Accent : new Color(Accent.r, Accent.g, Accent.b, 0.55f));
                Para(r.x, r.y, 6 * s, r.height, sk, stripe);
                Line(r.x + sk, r.y + 1 * s, r.xMax, r.y + 1 * s, 2 * s, new Color(1, 1, 1, hover || selected ? 0.35f : 0.12f));
                GEnd();
            }
            Italic(true);
            Text(r.x + 24 * s, r.y, r.width - 30 * s, r.height, t, t.Length <= 2 ? 34 : 27, Color.white, t.Length <= 2 ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft);
            Italic(false);
            bool b = GUI.Button(r, "", GUIStyle.none);
            if (b) Sfx.Play2D(Sfx.Click, 0.7f, 1f);
            return b;
        }

        // ------------------------------------------------------------ OnGUI
        void OnGUI()
        {
            if (g == null) return;
            W = Screen.width; H = Screen.height;
            s = Mathf.Min(H / 1080f, W / 1920f * 1.15f);
            InitStyles();
            rep = Event.current.type == EventType.Repaint;
            GUI.depth = 0;

            switch (g.state)
            {
                case Game.State.Menu: DrawMenu(); break;
                case Game.State.Countdown:
                case Game.State.Race:
                case Game.State.Finished:
                    DrawRaceHUD();
                    if (g.input.touchActive && g.state != Game.State.Finished) DrawTouch();
                    if (g.paused) DrawPause();
                    break;
                case Game.State.Results: DrawResults(); break;
            }
            DrawError();
        }

        // ============================================================ YARIS HUD
        void DrawRaceHUD()
        {
            var p = g.player;
            if (p == null) return;

            // hasar kenar parlamasi
            if (rep && damageFlash > 0.01f)
            {
                GBegin();
                Color c0 = new Color(1f, 0.05f, 0.05f, damageFlash * 0.45f), c1 = new Color(1f, 0, 0, 0);
                float e = 140 * s;
                GradBox(0, 0, W, e, c0, c1);
                GL.Color(c1); V(0, H - e); V(W, H - e); GL.Color(c0); V(W, H); GL.Color(c1); V(0, H - e); GL.Color(c0); V(W, H); V(0, H);
                GEnd();
            }

            DrawMarkers(p);
            // HUD hareketi (isaretciler dunyaya bagli, onlar haric)
            float jt = Time.unscaledTime * 38f;
            ox = hudOfs.x + (Mathf.PerlinNoise(jt, 0) - 0.5f) * jolt * 22f * s;
            oy = hudOfs.y + (Mathf.PerlinNoise(0, jt) - 0.5f) * jolt * 22f * s;
            roll = hudRoll;
            DrawPosition(p);
            DrawLapPanel(p);
            DrawMirror(p);
            DrawTrackMap(p);
            DrawSpeedo(p);
            DrawScore();
            DrawItems(p);
            DrawWarnings();
            DrawBigText();
            ox = oy = roll = 0;
        }

        // ------------------------------------------------------------ tasarim yardimcilari (oyuncunun HUD tasarimi)
        static readonly Color Edge = new Color(0.15f, 0.65f, 1f, 1f);
        static readonly Color EdgeGlow = new Color(0.15f, 0.6f, 1f, 0.28f);
        static readonly Color Dark = new Color(0.01f, 0.05f, 0.09f, 0.92f);
        static readonly Color DarkClear = new Color(0.01f, 0.05f, 0.09f, 0f);

        void QuadC(float x0, float y0, Color c0, float x1, float y1, Color c1, float x2, float y2, Color c2, float x3, float y3, Color c3)
        {
            GL.Color(c0); V(x0, y0); GL.Color(c1); V(x1, y1); GL.Color(c2); V(x2, y2);
            GL.Color(c0); V(x0, y0); GL.Color(c2); V(x2, y2); GL.Color(c3); V(x3, y3);
        }

        // egik koyu panel: bir taraftan opak, diger tarafa saydamlasan
        void FadePanel(float x, float y, float w, float h, float skew, bool fadeRight)
        {
            Color l = fadeRight ? Dark : DarkClear, r = fadeRight ? DarkClear : Dark;
            QuadC(x + skew, y, l, x + w + skew, y, r, x + w, y + h, r, x, y + h, l);
            // ust ince parlama
            Color hl = new Color(0.5f, 0.85f, 1f, 0.35f), hc = new Color(0.5f, 0.85f, 1f, 0f);
            QuadC(x + skew, y, fadeRight ? hl : hc, x + w + skew, y, fadeRight ? hc : hl, x + w + skew - 1.5f * s, y + 2 * s, fadeRight ? hc : hl, x + skew - 1.5f * s, y + 2 * s, fadeRight ? hl : hc);
        }

        // parlayan mavi egik serit
        void EdgeStripe(float x, float y, float w, float h, float skew)
        {
            Para(x - 4 * s, y - 3 * s, w + 8 * s, h + 6 * s, skew, EdgeGlow);
            Para(x, y, w, h, skew, Edge);
        }

        void Italic(bool on) { lbl.fontStyle = on ? FontStyle.BoldAndItalic : FontStyle.Bold; }

        // parlayan yazi
        void GlowText(float x, float y, float w, float h, string t, float size, Color c, TextAnchor a)
        {
            Text(x, y, w, h, t, size, c, a, true);
        }

        // ------------------------------------------------------------ SOL UST: POSITION
        void DrawPosition(Car p)
        {
            float x = 24 * s, y = 36 * s, w = 430 * s, h = 148 * s, sk = 22 * s;
            if (rep)
            {
                GBegin();
                FadePanel(x + 40 * s, y, w, h, sk, true);
                EdgeStripe(x + 6 * s, y + 4 * s, 9 * s, h - 8 * s, sk * 0.95f);
                EdgeStripe(x + 26 * s, y, 12 * s, h, sk);
                // dayaniklilik: panelin altinda segmentli cubuk
                float hp = p.Health01;
                Color segCol = hp > 0.5f ? new Color(0.25f, 0.85f, 1f) : (hp > 0.25f ? new Color(1f, 0.8f, 0.2f) : new Color(1f, 0.25f, 0.2f));
                if (hp <= 0.25f && Mathf.Sin(Time.unscaledTime * 12f) > 0) segCol.a = 0.4f;
                float bx = x + 62 * s, by = y + h + 10 * s, bw = 250 * s, bh = 14 * s;
                Para(bx - 6 * s, by - 5 * s, bw + 12 * s, bh + 10 * s, 6 * s, new Color(0.01f, 0.04f, 0.08f, 0.8f));
                float sw = bw / 6f;
                for (int i = 0; i < 6; i++)
                {
                    float fill = Mathf.Clamp01(hp * 6f - i);
                    Para(bx + i * sw, by, sw - 4 * s, bh, 4 * s, new Color(1, 1, 1, 0.1f));
                    if (fill > 0) Para(bx + i * sw, by, (sw - 4 * s) * fill, bh, 4 * s, segCol);
                }
                if (p.ShieldActive) Para(bx - 6 * s, by + bh + 7 * s, (bw + 12 * s) * Mathf.Clamp01(p.shieldTimer / 8f), 3 * s, 2 * s, new Color(0.4f, 0.75f, 1f));
                GEnd();
            }
            Italic(true);
            Text(x + 86 * s, y + 6 * s, 300 * s, 40 * s, "POSITION", 30, Color.white);
            string pl = p.place.ToString();
            float big = 104;
            GlowText(x + 82 * s, y + 34 * s, 260 * s, 120 * s, pl, big, Color.white, TextAnchor.MiddleLeft);
            float off = (pl.Length * 0.56f * big + 8) * s;
            Text(x + 82 * s + off, y + 58 * s, 200 * s, 100 * s, "/" + Game.CarCount, 66, new Color(0.8f, 0.84f, 0.88f));
            Italic(false);
        }

        // ------------------------------------------------------------ SAG UST: LAP + TIME + BEST
        void DrawLapPanel(Car p)
        {
            float w = 380 * s, h = 126 * s, sk = -20 * s;
            float x = W - w - 60 * s, y = 36 * s;
            if (rep)
            {
                GBegin();
                FadePanel(x - 40 * s, y, w, h, -sk, false);
                EdgeStripe(x + w - 26 * s, y, 12 * s, h, -sk);
                EdgeStripe(x + w - 4 * s, y + 4 * s, 9 * s, h - 8 * s, -sk * 0.95f);
                // TIME / BEST satirlari
                float rw = 380 * s, rh = 50 * s, rx = W - rw - 46 * s;
                for (int i = 0; i < 2; i++)
                {
                    float ry = y + h + 14 * s + i * (rh + 8 * s);
                    Para(rx, ry, rw, rh, 12 * s, Dark);
                    Para(rx - 14 * s, ry, 6 * s, rh, 12 * s, Edge);
                    Para(rx + rw + 4 * s, ry, 5 * s, rh, 12 * s, new Color(Edge.r, Edge.g, Edge.b, 0.5f));
                    float ix = rx + 40 * s, iy = ry + rh * 0.5f;
                    if (i == 0)
                    {
                        // kronometre ikonu
                        Ring(ix, iy + 2 * s, 13 * s, 17 * s, Color.white, 24);
                        Box(ix - 3 * s, iy - 21 * s, 6 * s, 5 * s, Color.white);
                        float a = (g.raceTime % 60f) / 60f * Mathf.PI * 2f - Mathf.PI * 0.5f;
                        Line(ix, iy + 2 * s, ix + Mathf.Cos(a) * 10 * s, iy + 2 * s + Mathf.Sin(a) * 10 * s, 3 * s, Color.white);
                    }
                    else
                    {
                        // kupa ikonu
                        Quad(ix - 13 * s, iy - 16 * s, ix + 13 * s, iy - 16 * s, ix + 8 * s, iy + 2 * s, ix - 8 * s, iy + 2 * s, Color.white);
                        Ring(ix - 13 * s, iy - 8 * s, 4 * s, 7 * s, Color.white, 12);
                        Ring(ix + 13 * s, iy - 8 * s, 4 * s, 7 * s, Color.white, 12);
                        Box(ix - 2.5f * s, iy + 2 * s, 5 * s, 8 * s, Color.white);
                        Box(ix - 10 * s, iy + 10 * s, 20 * s, 5 * s, Color.white);
                    }
                }
                GEnd();
            }
            Italic(true);
            int lap = Mathf.Clamp(p.lap, 1, Game.TotalLaps);
            Text(x, y + 6 * s, w - 50 * s, 40 * s, "LAP", 30, Color.white, TextAnchor.MiddleRight);
            float big = 104;
            string tot = "/" + Game.TotalLaps;
            float totW = tot.Length * 0.6f * 66 * s;
            Text(x, y + 58 * s, w - 50 * s, 100 * s, tot, 66, new Color(0.8f, 0.84f, 0.88f), TextAnchor.MiddleRight);
            GlowText(x, y + 34 * s, w - 50 * s - totW, 120 * s, lap.ToString(), big, Color.white, TextAnchor.MiddleRight);
            {
                float rw = 380 * s, rh = 50 * s, rx = W - rw - 46 * s;
                float r0 = y + h + 14 * s, r1 = r0 + rh + 8 * s;
                float t = g.state == Game.State.Countdown ? 0 : g.raceTime;
                Text(rx + 68 * s, r0, 140 * s, rh, "TIME", 28, Color.white);
                Text(rx, r0, rw - 24 * s, rh, Clock(t), 28, Color.white, TextAnchor.MiddleRight);
                Text(rx + 68 * s, r1, 140 * s, rh, "BEST", 28, Color.white);
                Text(rx, r1, rw - 24 * s, rh, p.bestLap < 9999f ? Clock(p.bestLap) : "--:--.--", 28, Color.white, TextAnchor.MiddleRight);
            }
            Italic(false);
        }

        static string Clock(float t)
        {
            if (t < 0 || t > 5999) return "--:--.--";
            int m = (int)(t / 60f);
            float sec = t - m * 60;
            return m.ToString("00") + ":" + sec.ToString("00.00");
        }

        // ------------------------------------------------------------ SOL ALT: PIST HARITASI (egik perspektif)
        Rect mapBounds;
        bool boundsReady;

        Vector2 TrackMapPos(Vector3 w, float x, float y, float mw, float mh, float sk)
        {
            float u = (w.x - mapBounds.xMin) / mapBounds.width;
            float v = (w.z - mapBounds.yMin) / mapBounds.height;
            return new Vector2(x + u * mw + v * sk, y + (1f - v) * mh);
        }

        void DrawTrackMap(Car p)
        {
            if (!boundsReady)
            {
                float minX = float.MaxValue, maxX = float.MinValue, minZ = float.MaxValue, maxZ = float.MinValue;
                foreach (var m in mapPts) { minX = Mathf.Min(minX, m.x); maxX = Mathf.Max(maxX, m.x); minZ = Mathf.Min(minZ, m.y); maxZ = Mathf.Max(maxZ, m.y); }
                mapBounds = Rect.MinMaxRect(minX, minZ, maxX, maxZ);
                boundsReady = true;
            }
            float px = 26 * s, py = H - 260 * s - (g.input.touchActive ? 175 * s : 0), pw = 370 * s, ph = 190 * s, sk = 44 * s;
            float mx = px + 46 * s, my = py + 26 * s, mw = pw - 120 * s, mh = ph - 60 * s;
            if (!rep) return;
            GBegin();
            // panel: egik, yesil-mavi tonlu koyu taban + parlak kenar
            Quad(px + sk, py, px + pw + sk * 0.4f, py - 10 * s, px + pw - sk * 0.3f, py + ph - 30 * s, px, py + ph, new Color(0.02f, 0.12f, 0.12f, 0.7f));
            Line(px + sk, py, px + pw + sk * 0.4f, py - 10 * s, 4 * s, EdgeGlow);
            Line(px, py + ph, px + pw - sk * 0.3f, py + ph - 30 * s, 6 * s, EdgeGlow);
            Line(px, py + ph, px + pw - sk * 0.3f, py + ph - 30 * s, 2.5f * s, Edge);
            Line(px, py + ph, px + sk, py, 3 * s, new Color(Edge.r, Edge.g, Edge.b, 0.6f));
            // pist: koyu dis cizgi + acik ic cizgi
            for (int pass = 0; pass < 2; pass++)
            {
                float lw = pass == 0 ? 14 * s : 7 * s;
                Color lc = pass == 0 ? new Color(0.02f, 0.08f, 0.08f, 0.9f) : new Color(0.88f, 0.95f, 0.95f, 1f);
                for (int i = 0; i < mapPts.Length; i++)
                {
                    var a = mapPts[i]; var b = mapPts[(i + 1) % mapPts.Length];
                    Vector2 sa = TrackMapPos(new Vector3(a.x, 0, a.y), mx, my, mw, mh, sk);
                    Vector2 sb = TrackMapPos(new Vector3(b.x, 0, b.y), mx, my, mw, mh, sk);
                    Line(sa.x, sa.y, sb.x, sb.y, lw, lc);
                    if (pass == 0) Circle(sa.x, sa.y, lw * 0.5f, lc, 6);
                }
            }
            // bitis bayragi (damali)
            {
                Vector2 f = TrackMapPos(g.track.P[0], mx, my, mw, mh, sk);
                float cs = 7 * s;
                for (int yy = 0; yy < 3; yy++)
                    for (int xx = 0; xx < 3; xx++)
                        Box(f.x - cs * 1.5f + xx * cs, f.y - cs * 3.2f + yy * cs, cs, cs, ((xx + yy) & 1) == 0 ? Color.white : new Color(0.05f, 0.05f, 0.05f));
                Box(f.x - cs * 1.5f - 2 * s, f.y - cs * 3.2f, 2 * s, cs * 4.2f, Color.white);
            }
            // rakipler
            foreach (var c in g.cars)
            {
                if (c == p) continue;
                Vector2 sp = TrackMapPos(c.pos, mx, my, mw, mh, sk);
                Color col = c.wrecked ? new Color(0.5f, 0.5f, 0.5f) : (c.place < p.place ? new Color(1f, 0.35f, 0.2f) : new Color(1f, 0.75f, 0.2f));
                Circle(sp.x, sp.y, 5.5f * s, new Color(0, 0, 0, 0.7f), 8);
                Circle(sp.x, sp.y, 4f * s, col, 8);
            }
            // oyuncu: hareket yonune bakan mavi ok
            {
                Vector2 sp = TrackMapPos(p.pos, mx, my, mw, mh, sk);
                Vector2 ahead = TrackMapPos(p.pos + p.Forward * 30f, mx, my, mw, mh, sk);
                Vector2 d = (ahead - sp); d = d.sqrMagnitude > 1e-4f ? d.normalized : Vector2.up;
                Vector2 n = new Vector2(-d.y, d.x);
                float L = 20 * s, Wd = 12 * s;
                Vector2 tip = sp + d * L * 0.6f, b1 = sp - d * L * 0.5f + n * Wd, b2 = sp - d * L * 0.5f - n * Wd;
                Tri(tip.x + 2 * s, tip.y + 2 * s, b1.x + 2 * s, b1.y + 2 * s, b2.x + 2 * s, b2.y + 2 * s, new Color(0, 0, 0, 0.6f));
                Tri(tip.x, tip.y, b1.x, b1.y, b2.x, b2.y, new Color(0.3f, 0.65f, 1f));
                Vector2 m2 = sp - d * L * 0.15f;
                Tri(tip.x, tip.y, b1.x * 0.5f + m2.x * 0.5f, b1.y * 0.5f + m2.y * 0.5f, m2.x, m2.y, new Color(0.85f, 0.95f, 1f));
            }
            GEnd();
        }

        // ------------------------------------------------------------ SAG ALT: HIZ GOSTERGESI + VITES
        void DrawSpeedo(Car p)
        {
            float s0 = s;
            bool touch = g.input.touchActive;
            if (touch) s = s0 * 0.7f;
            float RX = touch ? W * 0.5f + 320 * s : W, BY = touch ? H + 10 * s0 : H;
            try
            {
            float cx = RX - 210 * s, cy = BY - 70 * s;   // yay merkezi
            float R = 210 * s, th = 22 * s;
            float kmh = p.Kmh;
            float maxK = 260f;
            float k = Mathf.Clamp01(kmh / maxK);
            float rpm, gearF;
            Sfx.GearRpm(p, out rpm, out gearF);
            string gear = p.ForwardSpeed < -0.5f ? "R" : (p.Speed < 0.8f && Mathf.Abs(p.throttle) < 0.1f ? "N" : (Mathf.RoundToInt(gearF) + 1).ToString());
            if (rep)
            {
                GBegin();
                // gosterge tabani (koyu, sola saydamlasan)
                float bx = RX - 500 * s, by = BY - 180 * s;
                QuadC(bx, by + 30 * s, DarkClear, RX - 120 * s, by - 10 * s, Dark, RX - 60 * s, BY - 40 * s, Dark, bx - 30 * s, BY - 40 * s, DarkClear);
                // vites kutusu
                float gx = RX - 640 * s, gy = BY - 170 * s, gw = 160 * s, gh = 118 * s;
                Para(gx, gy, gw, gh, 22 * s, Dark);
                EdgeStripe(gx - 26 * s, gy + 6 * s, 8 * s, gh - 12 * s, 20 * s);
                EdgeStripe(gx - 12 * s, gy, 10 * s, gh, 22 * s);
                Line(gx + 22 * s, gy, gx + gw + 22 * s, gy, 2 * s, new Color(0.5f, 0.85f, 1f, 0.5f));
                // yay: 180 dereceden (sol) ~35 dereceye (sag ust) kadar segmentli
                float a0 = 180f, a1 = 32f;
                int seg = 34;
                float redFrom = 0.84f;
                for (int i = 0; i < seg; i++)
                {
                    float t0 = i / (float)seg, t1 = (i + 0.82f) / seg;
                    float aa = Mathf.Lerp(a0, a1, t0) * Mathf.Deg2Rad, ab = Mathf.Lerp(a0, a1, t1) * Mathf.Deg2Rad;
                    float r0 = R - th, r1 = R;
                    bool lit = t0 < k;
                    bool red = t0 >= redFrom;
                    Color c = red ? new Color(1f, 0.12f, 0.12f) : Color.Lerp(new Color(0.15f, 0.55f, 1f), new Color(0.55f, 0.95f, 1f), t0 / redFrom);
                    if (!lit) c = red ? new Color(0.45f, 0.05f, 0.05f, 0.75f) : new Color(0.1f, 0.25f, 0.4f, 0.55f);
                    Quad(cx + Mathf.Cos(aa) * r0, cy - Mathf.Sin(aa) * r0, cx + Mathf.Cos(aa) * r1, cy - Mathf.Sin(aa) * r1,
                         cx + Mathf.Cos(ab) * r1, cy - Mathf.Sin(ab) * r1, cx + Mathf.Cos(ab) * r0, cy - Mathf.Sin(ab) * r0, c);
                    if (lit)
                    {
                        Color gc = new Color(c.r, c.g, c.b, 0.25f);
                        Quad(cx + Mathf.Cos(aa) * (r0 - 6 * s), cy - Mathf.Sin(aa) * (r0 - 6 * s), cx + Mathf.Cos(aa) * (r1 + 6 * s), cy - Mathf.Sin(aa) * (r1 + 6 * s),
                             cx + Mathf.Cos(ab) * (r1 + 6 * s), cy - Mathf.Sin(ab) * (r1 + 6 * s), cx + Mathf.Cos(ab) * (r0 - 6 * s), cy - Mathf.Sin(ab) * (r0 - 6 * s), gc);
                    }
                }
                // ince dis cizgi
                Ring2(cx, cy, R + 4 * s, R + 6 * s, a0, a1, new Color(0.5f, 0.8f, 1f, 0.5f));
                if (p.nitroTimer > 0) Ring2(cx, cy, R + 10 * s, R + 16 * s, a0, Mathf.Lerp(a0, a1, k), new Color(0.6f, 0.9f, 1f, 0.8f));
                GEnd();
            }
            Italic(true);
            Text(RX - 640 * s + 10 * s, BY - 172 * s, 160 * s, 90 * s, gear, 70, Color.white, TextAnchor.MiddleCenter);
            Text(RX - 640 * s + 10 * s, BY - 100 * s, 160 * s, 40 * s, "GEAR", 26, Color.white, TextAnchor.MiddleCenter);
            Text(RX - 470 * s, BY - 205 * s, 380 * s, 120 * s, Mathf.RoundToInt(kmh).ToString(), 104, Color.white, TextAnchor.MiddleRight);
            Text(RX - 470 * s, BY - 100 * s, 360 * s, 40 * s, "KM/H", 28, Color.white, TextAnchor.MiddleRight);
            Italic(false);
                    }
            finally { s = s0; }
        }

        // derece cinsinden (0 = sag, 90 = yukari) yay halkasi
        void Ring2(float cx, float cy, float r0, float r1, float fromDeg, float toDeg, Color c)
        {
            int seg = 40;
            for (int i = 0; i < seg; i++)
            {
                float aa = Mathf.Lerp(fromDeg, toDeg, i / (float)seg) * Mathf.Deg2Rad, ab = Mathf.Lerp(fromDeg, toDeg, (i + 1) / (float)seg) * Mathf.Deg2Rad;
                Quad(cx + Mathf.Cos(aa) * r0, cy - Mathf.Sin(aa) * r0, cx + Mathf.Cos(aa) * r1, cy - Mathf.Sin(aa) * r1,
                     cx + Mathf.Cos(ab) * r1, cy - Mathf.Sin(ab) * r1, cx + Mathf.Cos(ab) * r0, cy - Mathf.Sin(ab) * r0, c);
            }
        }
        void DrawMirror(Car p)
        {
            if (!showMirror) return;
            float w = 620 * s, h = 150 * s;
            float x = (W - w) * 0.5f, y = 18 * s;
            if (rep)
            {
                GBegin();
                // yuvarlatilmis cerceve
                float r = 26 * s;
                Box(x - 8 * s + r, y - 8 * s, w + 16 * s - 2 * r, h + 16 * s, new Color(0.02f, 0.02f, 0.03f, 0.95f));
                Box(x - 8 * s, y - 8 * s + r, w + 16 * s, h + 16 * s - 2 * r, new Color(0.02f, 0.02f, 0.03f, 0.95f));
                Circle(x - 8 * s + r, y - 8 * s + r, r, new Color(0.02f, 0.02f, 0.03f, 0.95f), 12);
                Circle(x + w + 8 * s - r, y - 8 * s + r, r, new Color(0.02f, 0.02f, 0.03f, 0.95f), 12);
                Circle(x - 8 * s + r, y + h + 8 * s - r, r, new Color(0.02f, 0.02f, 0.03f, 0.95f), 12);
                Circle(x + w + 8 * s - r, y + h + 8 * s - r, r, new Color(0.02f, 0.02f, 0.03f, 0.95f), 12);
                GEnd();
            }
            if (g.cam.mirrorRT != null)
                GUI.DrawTextureWithTexCoords(new Rect(x, y, w, h), g.cam.mirrorRT, new Rect(1, 0, -1, 1));
            if (rep)
            {
                GBegin();
                // cam yansimasi
                GradBox(x, y, w, h * 0.35f, new Color(1, 1, 1, 0.08f), new Color(1, 1, 1, 0));
                // dayaniklilik gostergesi (5 segment)
                float bw = 210 * s, bh = 34 * s;
                float bx = (W - bw) * 0.5f, by = y + h + 6 * s;
                Box(bx, by, bw, bh, new Color(0.02f, 0.02f, 0.03f, 0.95f));
                float hp = p.Health01;
                Color segCol = hp > 0.5f ? new Color(0.2f, 1f, 0.3f) : (hp > 0.25f ? new Color(1f, 0.85f, 0.15f) : new Color(1f, 0.2f, 0.15f));
                if (hp <= 0.25f && Mathf.Sin(Time.unscaledTime * 12f) > 0) segCol *= 0.5f;
                float sw = (bw - 14 * s) / 5f;
                for (int i = 0; i < 5; i++)
                {
                    float fill = Mathf.Clamp01(hp * 5f - i);
                    float sx = bx + 7 * s + i * sw;
                    Box(sx + 2 * s, by + 7 * s, sw - 4 * s, bh - 14 * s, new Color(0.1f, 0.15f, 0.1f, 1f));
                    if (fill > 0) Box(sx + 2 * s, by + 7 * s, (sw - 4 * s) * fill, bh - 14 * s, segCol);
                }
                if (p.ShieldActive) Frame(bx - 3 * s, by - 3 * s, bw + 6 * s, bh + 6 * s, 3 * s, new Color(0.3f, 0.7f, 1f, 0.9f));
                GEnd();
            }
        }

        void DrawScore()
        {
            var sc = g.score;
            float w = 330 * s;
            float x = W - w - 26 * s, y = H * 0.42f;
            if (rep)
            {
                GBegin();
                Para(x, y, w, 150 * s, -14 * s, Panel);
                Para(x, y, 5 * s, 150 * s, 0, Accent2);
                // kombo zaman cubugu
                float k = Mathf.Clamp01(sc.comboTimer / Score.ComboWindow);
                Box(x + 20 * s, y + 132 * s, (w - 40 * s), 6 * s, new Color(1, 1, 1, 0.12f));
                if (sc.combo > 1 || k > 0) Box(x + 20 * s, y + 132 * s, (w - 40 * s) * k, 6 * s, Color.Lerp(Accent2, new Color(1f, 0.85f, 0.2f), sc.combo / 10f));
                GEnd();
            }
            Text(x + 22 * s, y + 6 * s, 160 * s, 34 * s, "PUAN", 22, Accent);
            Text(x + 22 * s, y + 6 * s, w - 44 * s, 40 * s, displayedPoints.ToString("N0"), 32, Color.white, TextAnchor.MiddleRight);
            Text(x + 22 * s, y + 46 * s, 160 * s, 34 * s, "TARAFTAR", 22, Accent);
            Text(x + 22 * s, y + 46 * s, w - 44 * s, 40 * s, displayedFans.ToString("N0"), 32, new Color(1f, 0.85f, 0.4f), TextAnchor.MiddleRight);
            Text(x + 22 * s, y + 88 * s, 160 * s, 40 * s, "KOMBO", 22, Accent);
            float pop = sc.comboTimer > Score.ComboWindow - 0.25f ? 1.25f : 1f;
            Color cc = sc.combo >= 5 ? new Color(1f, 0.85f, 0.2f) : (sc.combo > 1 ? Accent2 : new Color(1, 1, 1, 0.5f));
            if (comboLostT < 0.8f) { cc = new Color(1f, 0.3f, 0.3f, 1f - comboLostT); }
            Text(x + 22 * s, y + 84 * s, w - 44 * s, 46 * s, "x" + sc.combo, 40 * pop, cc, TextAnchor.MiddleRight);

            // bildirim akisi
            float fy = y + 160 * s;
            for (int i = 0; i < feed.Count; i++)
            {
                var m = feed[i];
                float a = Mathf.Clamp01((m.dur - m.t) / 0.5f) * Mathf.Clamp01(m.t / 0.12f);
                float slide = (1f - Mathf.Clamp01(m.t / 0.15f)) * 80 * s;
                float rowH = 40 * s;
                if (rep)
                {
                    GBegin();
                    Para(x + 30 * s + slide, fy, w - 30 * s, rowH - 4 * s, -10 * s, new Color(0.02f, 0.04f, 0.08f, 0.6f * a));
                    Box(x + 30 * s + slide, fy, 4 * s, rowH - 4 * s, new Color(m.col.r, m.col.g, m.col.b, a));
                    GEnd();
                }
                Text(x + 42 * s + slide, fy, w - 50 * s, rowH - 4 * s, m.text, 22, new Color(m.col.r, m.col.g, m.col.b, a), TextAnchor.MiddleLeft);
                if (m.fans > 0) Text(x + 42 * s + slide, fy, w - 60 * s, rowH - 4 * s, "+" + m.fans, 18, new Color(1f, 0.85f, 0.4f, a), TextAnchor.MiddleRight);
                fy += rowH;
            }
        }

        void DrawItems(Car p)
        {
            float size = 112 * s, gap = 16 * s;
            float total = size * 3 + gap * 2;
            float x0 = (W - total) * 0.5f, y = H - size - 40 * s;
            // aktif etkiler
            float ey = y - 46 * s;
            if (rep)
            {
                GBegin();
                if (p.nitroTimer > 0) EffectBar(x0, ey, total, "NİTRO", p.nitroTimer / 3.2f, new Color(0.55f, 0.85f, 1f));
                else if (p.shieldTimer > 0) EffectBar(x0, ey, total, "KALKAN", p.shieldTimer / 8f, new Color(0.3f, 0.55f, 1f));
                else if (p.driftBoostTimer > 0) EffectBar(x0, ey, total, "DRİFT GÜCÜ", p.driftBoostTimer / 1.4f, new Color(1f, 0.8f, 0.3f));
                GEnd();
            }
            if (p.nitroTimer > 0) Text(x0, ey - 4 * s, total, 26 * s, "NİTRO", 18, Color.white, TextAnchor.MiddleCenter);
            else if (p.shieldTimer > 0) Text(x0, ey - 4 * s, total, 26 * s, "KALKAN", 18, Color.white, TextAnchor.MiddleCenter);
            else if (p.driftBoostTimer > 0) Text(x0, ey - 4 * s, total, 26 * s, "DRİFT GÜCÜ", 18, Color.white, TextAnchor.MiddleCenter);

            // kullanim animasyonu 3D rafta oynar; ekranda sadece gucun adi kisaca gorunur
            if (itemUsedT < 0.8f)
            {
                float k = itemUsedT / 0.8f;
                Color c = PowerInfo.Col(itemUsedType);
                Text(0, y - 20 * s - k * 30 * s, W, 44 * s, PowerInfo.Name(itemUsedType), 30, new Color(c.r, c.g, c.b, 1f - k), TextAnchor.MiddleCenter);
            }
            // ipucu
            if (p.items.Count > 0 && !g.input.touchActive)
            {
                var it = p.CurrentItem.Value;
                Text(0, y + size + 4 * s, W, 30 * s, PowerInfo.Desc(it) + "   [E] İleri  [Q] Geri  [TAB] Değiştir", 18, new Color(1, 1, 1, 0.6f), TextAnchor.MiddleCenter);
            }
        }

        void EffectBar(float x, float y, float w, string label, float k, Color c)
        {
            Box(x, y, w, 20 * s, new Color(0, 0, 0, 0.6f));
            Box(x + 2 * s, y + 2 * s, (w - 4 * s) * Mathf.Clamp01(k), 16 * s, c);
        }

        void DrawIcon(PowerType t, float cx, float cy, float sz, Color c)
        {
            float h = sz * 0.5f;
            Color w = new Color(1, 1, 1, c.a);
            switch (t)
            {
                case PowerType.Missile:
                    Box(cx - h * 0.18f, cy - h * 0.5f, h * 0.36f, h * 1.2f, c);
                    Tri(cx - h * 0.18f, cy - h * 0.5f, cx + h * 0.18f, cy - h * 0.5f, cx, cy - h * 0.95f, w);
                    Tri(cx - h * 0.18f, cy + h * 0.3f, cx - h * 0.5f, cy + h * 0.75f, cx - h * 0.18f, cy + h * 0.7f, c);
                    Tri(cx + h * 0.18f, cy + h * 0.3f, cx + h * 0.5f, cy + h * 0.75f, cx + h * 0.18f, cy + h * 0.7f, c);
                    Tri(cx - h * 0.12f, cy + h * 0.7f, cx + h * 0.12f, cy + h * 0.7f, cx, cy + h * 1.0f, new Color(1f, 0.8f, 0.3f, c.a));
                    break;
                case PowerType.Wave:
                    Ring(cx, cy, h * 0.75f, h * 0.95f, c, 32);
                    Ring(cx, cy, h * 0.4f, h * 0.56f, new Color(0.5f, 0.6f, 1f, c.a), 28);
                    Circle(cx, cy, h * 0.18f, w, 12);
                    break;
                case PowerType.Mine:
                    for (int i = 0; i < 8; i++)
                    {
                        float a = i / 8f * Mathf.PI * 2;
                        Line(cx, cy, cx + Mathf.Cos(a) * h * 0.95f, cy + Mathf.Sin(a) * h * 0.95f, h * 0.14f, new Color(0.3f, 0.3f, 0.32f, c.a));
                    }
                    Circle(cx, cy, h * 0.62f, new Color(0.15f, 0.15f, 0.17f, c.a), 20);
                    Circle(cx, cy, h * 0.3f, c, 16);
                    break;
                case PowerType.Shock:
                    for (int i = 0; i < 3; i++)
                    {
                        float a = i / 3f * Mathf.PI * 2 - Mathf.PI * 0.5f;
                        Circle(cx + Mathf.Cos(a) * h * 0.55f, cy + Mathf.Sin(a) * h * 0.55f, h * 0.3f, c, 14);
                        Circle(cx + Mathf.Cos(a) * h * 0.55f, cy + Mathf.Sin(a) * h * 0.55f, h * 0.14f, w, 10);
                    }
                    Line(cx - h * 0.2f, cy - h * 0.15f, cx + h * 0.1f, cy + h * 0.05f, h * 0.1f, w);
                    Line(cx + h * 0.1f, cy + h * 0.05f, cx - h * 0.05f, cy + h * 0.3f, h * 0.1f, w);
                    break;
                case PowerType.Bolt:
                    for (int i = -1; i <= 1; i++)
                    {
                        float x = cx + i * h * 0.55f;
                        Tri(x, cy - h * 0.9f, x + h * 0.2f, cy - h * 0.4f, x - h * 0.2f, cy - h * 0.4f, w);
                        Box(x - h * 0.1f, cy - h * 0.4f, h * 0.2f, h * 1.1f, c);
                    }
                    break;
                case PowerType.Nitro:
                    Box(cx - h * 0.3f, cy - h * 0.7f, h * 0.6f, h * 0.9f, c);
                    Box(cx - h * 0.12f, cy - h * 0.9f, h * 0.24f, h * 0.2f, w);
                    Tri(cx - h * 0.3f, cy + h * 0.2f, cx + h * 0.3f, cy + h * 0.2f, cx, cy + h * 1.0f, new Color(0.4f, 0.7f, 1f, c.a));
                    Tri(cx - h * 0.15f, cy + h * 0.2f, cx + h * 0.15f, cy + h * 0.2f, cx, cy + h * 0.7f, w);
                    break;
                case PowerType.Shield:
                    {
                        float top = cy - h * 0.85f, mid = cy + h * 0.1f, bot = cy + h * 0.95f;
                        Quad(cx - h * 0.75f, top + h * 0.15f, cx, top, cx + h * 0.75f, top + h * 0.15f, cx + h * 0.7f, mid, c);
                        Tri(cx - h * 0.75f, top + h * 0.15f, cx + h * 0.7f, mid, cx - h * 0.7f, mid, c);
                        Tri(cx - h * 0.7f, mid, cx + h * 0.7f, mid, cx, bot, c);
                        Quad(cx - h * 0.4f, top + h * 0.3f, cx, top + h * 0.2f, cx + h * 0.4f, top + h * 0.3f, cx, mid + h * 0.3f, new Color(1, 1, 1, 0.35f * c.a));
                    }
                    break;
                default:
                    Box(cx - h * 0.75f, cy - h * 0.22f, h * 1.5f, h * 0.44f, c);
                    Box(cx - h * 0.22f, cy - h * 0.75f, h * 0.44f, h * 1.5f, c);
                    Box(cx - h * 0.55f, cy - h * 0.08f, h * 1.1f, h * 0.16f, w);
                    Box(cx - h * 0.08f, cy - h * 0.55f, h * 0.16f, h * 1.1f, w);
                    break;
            }
        }

        void DrawWarnings()
        {
            float y = (showMirror ? 230 : 60) * s;
            var list = new List<KeyValuePair<string, Color>>();
            if (alertWrongWay) list.Add(new KeyValuePair<string, Color>("TERS YÖN!", new Color(1f, 0.2f, 0.2f)));
            if (alertMissile) list.Add(new KeyValuePair<string, Color>("FÜZE GELİYOR!", new Color(1f, 0.2f, 0.15f)));
            if (alertMine) list.Add(new KeyValuePair<string, Color>("MAYIN TEHLİKESİ", new Color(1f, 0.6f, 0.1f)));
            if (alertShock) list.Add(new KeyValuePair<string, Color>("ELEKTRİK ALANI", new Color(0.4f, 0.85f, 1f)));
            if (alertDamage) list.Add(new KeyValuePair<string, Color>("AĞIR HASAR - ONARIM BUL", new Color(1f, 0.3f, 0.2f)));
            foreach (var w in warns) list.Add(new KeyValuePair<string, Color>(w.text, new Color(w.col.r, w.col.g, w.col.b, Mathf.Clamp01((w.dur - w.t) / 0.3f))));
            bool flash = Mathf.Sin(Time.unscaledTime * 14f) > -0.2f;
            foreach (var kv in list)
            {
                float bw = 470 * s, bh = 46 * s;
                float bx = (W - bw) * 0.5f;
                Color c = kv.Value;
                bool persistent = kv.Key == "TERS YÖN!" || kv.Key == "FÜZE GELİYOR!" || kv.Key == "MAYIN TEHLİKESİ";
                float a = persistent && !flash ? 0.35f : 1f;
                if (rep)
                {
                    GBegin();
                    Para(bx, y, bw, bh, 12 * s, new Color(0.08f, 0.01f, 0.01f, 0.7f * c.a * a));
                    Box(bx, y + bh - 4 * s, bw, 4 * s, new Color(c.r, c.g, c.b, c.a * a));
                    GEnd();
                }
                Text(bx, y, bw, bh, kv.Key, 28, new Color(c.r, c.g, c.b, c.a * a), TextAnchor.MiddleCenter);
                y += bh + 8 * s;
            }
        }

        void DrawBigText()
        {
            if (g.state == Game.State.Countdown)
            {
                int n = Mathf.CeilToInt(g.countdown);
                if (n <= 3 && n >= 1)
                {
                    float f = g.countdown - Mathf.Floor(g.countdown);
                    float sc = 1f + f * 0.6f;
                    Text(0, H * 0.32f, W, 220 * s, n.ToString(), 170 * sc, new Color(1f, 0.3f + (3 - n) * 0.25f, 0.2f, Mathf.Clamp01(f * 2f + 0.2f)), TextAnchor.MiddleCenter);
                }
                else Text(0, H * 0.36f, W, 120 * s, "HAZIR OL", 70, Color.white, TextAnchor.MiddleCenter);
                Text(0, H * 0.55f, W, 50 * s, "Işıklar sönmeden hemen önce gaza bas = MÜKEMMEL START", 24, new Color(1, 1, 1, 0.7f), TextAnchor.MiddleCenter);
                return;
            }
            if (bigT < 1.8f && bigText != null)
            {
                float k = bigT / 1.8f;
                float sc = bigT < 0.15f ? Mathf.Lerp(1.8f, 1f, bigT / 0.15f) : 1f;
                float a = k > 0.75f ? (1f - k) / 0.25f : 1f;
                Text(0, H * 0.3f, W, 200 * s, bigText, 110 * sc, new Color(bigCol.r, bigCol.g, bigCol.b, a), TextAnchor.MiddleCenter);
            }
        }

        // rakip isaretleri + hedef kilidi
        void DrawMarkers(Car p)
        {
            var cam = g.cam.cam;
            if (cam == null) return;
            Car target = null;
            var cur = p.CurrentItem;
            if (cur.HasValue && (cur.Value == PowerType.Missile || cur.Value == PowerType.Bolt) && g.state == Game.State.Race)
                target = cur.Value == PowerType.Missile ? g.combat.FindAhead(p, 230f, 55f) : g.combat.FindAhead(p, 120f, 14f);
            foreach (var c in g.cars)
            {
                if (c == p || c.wrecked) continue;
                float d = Vector3.Distance(c.pos, p.pos);
                if (d > 90f && c != target) continue;
                Vector3 sp = cam.WorldToScreenPoint(c.WorldPos + Vector3.up * 2.2f);
                if (sp.z < 1f) continue;
                float x = sp.x, y = H - sp.y;
                float a = Mathf.Clamp01(1f - d / 90f) * 0.9f + 0.1f;
                if (c == target)
                {
                    Vector3 sp2 = cam.WorldToScreenPoint(c.WorldPos + Vector3.up * 0.7f);
                    float tx = sp2.x, ty = H - sp2.y;
                    float r = Mathf.Clamp(900f / Mathf.Max(d, 1f), 22f, 90f) * s;
                    Color tc = cur.Value == PowerType.Missile ? new Color(1f, 0.25f, 0.2f) : new Color(0.4f, 1f, 0.35f);
                    float rot = Time.unscaledTime * 3f;
                    if (rep)
                    {
                        GBegin();
                        for (int k = 0; k < 4; k++)
                        {
                            float ang = rot + k * Mathf.PI * 0.5f;
                            float cx2 = tx + Mathf.Cos(ang) * r, cy2 = ty + Mathf.Sin(ang) * r;
                            float cx3 = tx + Mathf.Cos(ang) * r * 0.7f, cy3 = ty + Mathf.Sin(ang) * r * 0.7f;
                            Line(cx2, cy2, cx3, cy3, 4 * s, tc);
                        }
                        Ring(tx, ty, r * 0.9f, r * 0.9f + 3 * s, new Color(tc.r, tc.g, tc.b, 0.7f), 32);
                        GEnd();
                    }
                    Text(tx - 100 * s, ty + r, 200 * s, 30 * s, "KİLİT", 18, tc, TextAnchor.MiddleCenter);
                }
                if (d < 90f)
                {
                    if (rep)
                    {
                        GBegin();
                        Tri(x - 8 * s, y - 6 * s, x + 8 * s, y - 6 * s, x, y + 6 * s, new Color(1f, 0.55f, 0.2f, a));
                        GEnd();
                    }
                    Text(x - 100 * s, y - 34 * s, 200 * s, 26 * s, c.place + ". " + c.driverName, 16, new Color(1, 1, 1, a * 0.9f), TextAnchor.MiddleCenter);
                }
            }
        }

        // ============================================================ DOKUNMATIK
        void DrawTouch()
        {
            var i = g.input;
            i.LayoutTouch();
            if (rep)
            {
                GBegin();
                TouchBtn(i.rLeft, new Color(1, 1, 1, 0.12f));
                TouchBtn(i.rRight, new Color(1, 1, 1, 0.12f));
                TouchBtn(i.rGas, new Color(0.2f, 1f, 0.4f, 0.18f));
                TouchBtn(i.rBrake, new Color(1f, 0.3f, 0.2f, 0.18f));
                TouchBtn(i.rDrift, new Color(1f, 0.8f, 0.2f, 0.18f));
                TouchBtn(i.rFire, new Color(1f, 0.3f, 0.6f, 0.22f));
                TouchBtn(i.rBack, new Color(0.6f, 0.4f, 1f, 0.2f));
                TouchBtn(i.rCycle, new Color(1, 1, 1, 0.12f));
                TouchBtn(i.rPause, new Color(1, 1, 1, 0.12f));
                // oklar
                var l = i.rLeft; Tri(l.center.x - 40 * s, l.center.y, l.center.x + 25 * s, l.center.y - 40 * s, l.center.x + 25 * s, l.center.y + 40 * s, new Color(1, 1, 1, 0.6f));
                var r = i.rRight; Tri(r.center.x + 40 * s, r.center.y, r.center.x - 25 * s, r.center.y + 40 * s, r.center.x - 25 * s, r.center.y - 40 * s, new Color(1, 1, 1, 0.6f));
                GEnd();
            }
            Text(i.rGas.x, i.rGas.y, i.rGas.width, i.rGas.height, "GAZ", 30, Color.white, TextAnchor.MiddleCenter);
            Text(i.rBrake.x, i.rBrake.y, i.rBrake.width, i.rBrake.height, "FREN", 26, Color.white, TextAnchor.MiddleCenter);
            Text(i.rDrift.x, i.rDrift.y, i.rDrift.width, i.rDrift.height, "DRİFT", 24, Color.white, TextAnchor.MiddleCenter);
            var cur = g.player != null ? g.player.CurrentItem : null;
            if (cur.HasValue && PowerInfo.Tex(cur.Value) != null && Event.current.type == EventType.Repaint)
            {
                float iw = i.rFire.width * 0.78f, ih = iw * 191f / 256f;
                GUI.DrawTexture(new Rect(i.rFire.center.x - iw * 0.5f, i.rFire.y + 6 * s, iw, ih), PowerInfo.Tex(cur.Value), ScaleMode.ScaleToFit, true);
                Text(i.rFire.x, i.rFire.yMax - 40 * s, i.rFire.width, 36 * s, "ATEŞ", 22, Color.white, TextAnchor.MiddleCenter);
            }
            else Text(i.rFire.x, i.rFire.y, i.rFire.width, i.rFire.height, "ATEŞ", 26, Color.white, TextAnchor.MiddleCenter);
            Text(i.rBack.x, i.rBack.y, i.rBack.width, i.rBack.height, "GERİ", 22, Color.white, TextAnchor.MiddleCenter);
            Text(i.rCycle.x, i.rCycle.y, i.rCycle.width, i.rCycle.height, "SEÇ", 40, Color.white, TextAnchor.MiddleCenter);
            Text(i.rPause.x, i.rPause.y, i.rPause.width, i.rPause.height, "II", 28, Color.white, TextAnchor.MiddleCenter);
        }

        void TouchBtn(Rect r, Color c)
        {
            Box(r.x, r.y, r.width, r.height, c);
            Frame(r.x, r.y, r.width, r.height, 2 * s, new Color(1, 1, 1, 0.3f));
        }

        // ============================================================ DURAKLATMA
        void DrawPause()
        {
            if (rep) { GBegin(); Box(0, 0, W, H, new Color(0, 0, 0, 0.6f)); GEnd(); }
            Text(0, H * 0.22f, W, 120 * s, "DURAKLATILDI", 80, Color.white, TextAnchor.MiddleCenter);
            float bw = 460 * s, bh = 76 * s, x = (W - bw) * 0.5f, y = H * 0.42f;
            if (Button(new Rect(x, y, bw, bh), "DEVAM ET")) g.SetPaused(false);
            if (Button(new Rect(x, y + bh + 16 * s, bw, bh), "YENİDEN BAŞLAT")) g.StartRace(g.cfg);
            if (Button(new Rect(x, y + (bh + 16 * s) * 2, bw, bh), "ANA MENÜ")) { g.ToMenu(); menuScreen = Screen2.Main; RefreshPreview(); }
            float vy = y + (bh + 16 * s) * 3 + 10 * s;
            Text(x, vy, bw, 40 * s, "SES: " + Mathf.RoundToInt(Sfx.master * 100) + "%", 24, Color.white, TextAnchor.MiddleCenter);
            if (Button(new Rect(x, vy + 44 * s, bw * 0.48f, 60 * s), "-")) { Sfx.master = Mathf.Max(0, Sfx.master - 0.1f); PlayerPrefs.SetFloat("vol", Sfx.master); }
            if (Button(new Rect(x + bw * 0.52f, vy + 44 * s, bw * 0.48f, 60 * s), "+")) { Sfx.master = Mathf.Min(1, Sfx.master + 0.1f); PlayerPrefs.SetFloat("vol", Sfx.master); }
        }

        // ============================================================ ANA MENU
        void DrawMenu()
        {
            if (rep)
            {
                GBegin();
                // soldan saga saydamlasan koyu cam + egik neon seritler
                Color d0 = new Color(0.005f, 0.012f, 0.035f, 0.92f), d1 = new Color(0.005f, 0.012f, 0.035f, 0f);
                QuadC(0, 0, d0, W * 0.62f, 0, d1, W * 0.48f, H, d1, 0, H, d0);
                Para(60 * s, 230 * s, 520 * s, 5 * s, 3 * s, Accent2);
                Para(60 * s, 240 * s, 300 * s, 3 * s, 2 * s, Accent);
                float lp; Career.Level(out lp);
                Box(66 * s, 216 * s, 500 * s, 4 * s, new Color(1, 1, 1, 0.08f));
                Box(66 * s, 216 * s, 500 * s * Mathf.Clamp01(lp), 4 * s, new Color(1f, 0.8f, 0.3f, 0.9f));
                Box(0, H - 4 * s, W, 4 * s, new Color(Accent2.r, Accent2.g, Accent2.b, 0.6f));
                GEnd();
            }
            Italic(true); Text(60 * s, 60 * s, 900 * s, 130 * s, "CEYO RUSH", 112, Color.white); Italic(false);
            float lvP; int lvl = Career.Level(out lvP);
            Text(66 * s, 170 * s, 900 * s, 50 * s, "TARAFTAR SEVİYESİ " + lvl + "   |   " + Career.fans.ToString("N0") + " TARAFTAR   |   " + Career.TotalLights() + " IŞIK", 26, Accent);

            float x = 60 * s, y = 290 * s, bw = 520 * s, bh = 82 * s, gap = 18 * s;
            switch (menuScreen)
            {
                case Screen2.Main:
                    if (Button(new Rect(x, y, bw, bh), "KARİYER", true)) menuScreen = Screen2.Career;
                    if (Button(new Rect(x, y + (bh + gap), bw, bh), "HIZLI YARIŞ")) menuScreen = Screen2.Quick;
                    if (Button(new Rect(x, y + (bh + gap) * 2, bw, bh), "GARAJ / ARAÇ SEÇ")) { pending = null; menuScreen = Screen2.Garage; RefreshPreview(); }
                    if (Button(new Rect(x, y + (bh + gap) * 3, bw, bh), "KONTROLLER")) menuScreen = Screen2.Controls;
                    if (Button(new Rect(x, y + (bh + gap) * 4, bw, bh), "AYARLAR")) menuScreen = Screen2.Settings;
                    var m = CarModel.All[g.selectedModel];
                    Text(x, y + (bh + gap) * 5 + 10 * s, bw, 40 * s, "SEÇİLİ ARAÇ:  " + m.name + "  (" + Game.PlayerColorNames[g.selectedColor] + ")", 24, new Color(1, 1, 1, 0.8f));
                    Text(x, H - 70 * s, W, 40 * s, "Pistteki parlayan küreleri topla, rakiplerini alt et, taraftar kazan!", 22, new Color(1, 1, 1, 0.6f));
                    break;
                case Screen2.Garage: DrawGarage(x, y, bw); break;
                case Screen2.Controls: DrawControls(x, y); break;
                case Screen2.Settings: DrawSettings(x, y, bw, bh, gap); break;
                case Screen2.Career: DrawCareer(x, y); break;
                case Screen2.Quick: DrawQuick(x, y, bw, bh, gap); break;
            }
        }

        void DrawGarage(float x, float y, float bw)
        {
            var m = CarModel.All[g.selectedModel];
            float bh = 72 * s;
            bool careerMode = pending != null && pending.Career;
            bool locked = careerMode && !Career.CarUnlocked(g.selectedModel);
            string head = pending == null ? "GARAJ" : (careerMode ? Career.Tiers[pending.tier].events[pending.ev].name : TrackDef.All[pending.track].name + (pending.reverse ? " (TERS)" : ""));
            Text(x, y - 56 * s, bw, 46 * s, head + "   ARAÇ " + (g.selectedModel + 1) + "/" + CarModel.All.Length, 30, Accent);
            if (Button(new Rect(x, y, 90 * s, bh), "<")) { g.selectedModel = (g.selectedModel + CarModel.All.Length - 1) % CarModel.All.Length; RefreshPreview(); }
            Text(x + 100 * s, y, bw - 200 * s, bh, m.name, 44, locked ? new Color(1, 1, 1, 0.4f) : Color.white, TextAnchor.MiddleCenter);
            if (locked) Text(x + 100 * s, y + bh - 6 * s, bw - 200 * s, 30 * s, "KİLİTLİ: " + Career.UnlockText(g.selectedModel), 20, new Color(1f, 0.45f, 0.4f), TextAnchor.MiddleCenter);
            if (Button(new Rect(x + bw - 90 * s, y, 90 * s, bh), ">")) { g.selectedModel = (g.selectedModel + 1) % CarModel.All.Length; RefreshPreview(); }
            float sy = y + bh + 30 * s;
            StatBar(x, sy, bw, "AZAMİ HIZ", m.SpeedStat, Mathf.RoundToInt(m.maxSpeed * 3.6f) + " km/s");
            StatBar(x, sy + 56 * s, bw, "HIZLANMA", m.AccelStat, "");
            StatBar(x, sy + 112 * s, bw, "YOL TUTUŞ", m.GripStat, "");
            StatBar(x, sy + 168 * s, bw, "DAYANIKLILIK", m.DurStat, Mathf.RoundToInt(m.durability) + " HP");
            float cy = sy + 240 * s;
            Text(x, cy, bw, 40 * s, "RENK", 26, Accent);
            float sw = 70 * s;
            for (int i = 0; i < Game.PlayerColors.Length; i++)
            {
                Rect r = new Rect(x + i * (sw + 12 * s), cy + 44 * s, sw, sw);
                if (rep)
                {
                    GBegin();
                    Box(r.x, r.y, r.width, r.height, Game.PlayerColors[i]);
                    Frame(r.x - 3 * s, r.y - 3 * s, r.width + 6 * s, r.height + 6 * s, 3 * s, i == g.selectedColor ? Color.white : new Color(1, 1, 1, 0.2f));
                    GEnd();
                }
                if (GUI.Button(r, "", GUIStyle.none)) { g.selectedColor = i; RefreshPreview(); Sfx.Play2D(Sfx.Click, 0.7f, 1.1f); }
            }
            if (Button(new Rect(x, cy + 150 * s, bw * 0.48f, 76 * s), "GERİ")) menuScreen = pending == null ? Screen2.Main : (careerMode ? Screen2.Career : Screen2.Quick);
            if (pending == null)
            {
                if (Button(new Rect(x + bw * 0.52f, cy + 150 * s, bw * 0.48f, 76 * s), "TAMAM", true)) menuScreen = Screen2.Main;
            }
            else if (locked) Text(x + bw * 0.52f, cy + 150 * s, bw * 0.48f, 76 * s, "ARAÇ KİLİTLİ", 26, new Color(1f, 0.45f, 0.4f), TextAnchor.MiddleCenter);
            else if (Button(new Rect(x + bw * 0.52f, cy + 150 * s, bw * 0.48f, 76 * s), "YARIŞ!", true))
            {
                try { g.StartRace(pending); }
                catch (System.Exception ex) { Debug.LogException(ex); g.ToMenu(); menuScreen = Screen2.Garage; }
            }
        }

        // ------------------------------------------------------------ KARIYER
        void Lights(float x, float y, float sz, int mask, bool boss)
        {
            if (!rep) return;
            GBegin();
            Color[] on = { new Color(0.3f, 0.75f, 1f), boss ? new Color(1f, 0.3f, 0.5f) : new Color(1f, 0.8f, 0.2f), new Color(1f, 0.85f, 0.3f) };
            for (int k = 0; k < 3; k++)
            {
                bool lit = (mask & (1 << k)) != 0;
                float cx = x + k * sz * 1.35f + sz * 0.5f, cy = y + sz * 0.5f;
                if (lit) Circle(cx, cy, sz * 0.75f, new Color(on[k].r, on[k].g, on[k].b, 0.25f), 20);
                Circle(cx, cy, sz * 0.5f, lit ? on[k] : new Color(1, 1, 1, 0.12f), 20);
            }
            GEnd();
        }

        void DrawCareer(float x, float y)
        {
            int nT = Career.Tiers.Length;
            careerTier = Mathf.Clamp(careerTier, 0, nT - 1);
            var tier = Career.Tiers[careerTier];
            bool open = careerTier <= Career.unlockedTier;
            float bw = 820 * s, bh = 64 * s;
            if (Button(new Rect(x, y, 80 * s, 70 * s), "<")) careerTier = (careerTier + nT - 1) % nT;
            Text(x + 90 * s, y, bw - 180 * s, 70 * s, (careerTier + 1) + ". " + tier.name, 40, open ? Color.white : new Color(1, 1, 1, 0.35f), TextAnchor.MiddleCenter);
            if (Button(new Rect(x + bw - 80 * s, y, 80 * s, 70 * s), ">")) careerTier = (careerTier + 1) % nT;
            Text(x, y + 74 * s, bw, 32 * s, "IŞIKLAR:  ● İLK 3    ● TARAFTAR HEDEFİ    ● BİRİNCİLİK         LİG IŞIĞI " + Career.TierLights(careerTier) + "/12", 19, new Color(1, 1, 1, 0.65f));
            float ry = y + 116 * s;
            if (!open)
            {
                Text(x, ry, bw, 60 * s, "KİLİTLİ  -  önce " + Career.Tiers[careerTier - 1].boss.name + " adlı lideri yen", 28, new Color(1f, 0.45f, 0.4f));
                if (Button(new Rect(x, ry + 80 * s, 300 * s, 70 * s), "GERİ")) menuScreen = Screen2.Main;
                return;
            }
            for (int e = 0; e < 5; e++)
            {
                var ev = tier.events[e];
                bool boss = e == 4;
                bool evOpen = !boss || Career.BossOpen(careerTier);
                var td = TrackDef.All[ev.track];
                Rect r = new Rect(x, ry, bw - 190 * s, bh);
                string label = ev.name;
                if (boss && !evOpen) label = "LİDER: ???   (" + tier.lightsToBoss + " IŞIK GEREKLİ)";
                if (evOpen && Button(r, "")) { pending = Career.MakeConfig(careerTier, e); menuScreen = Screen2.Garage; if (!Career.CarUnlocked(g.selectedModel)) g.selectedModel = FirstUnlocked(); RefreshPreview(); }
                if (!evOpen && rep) { GBegin(); Box(r.x, r.y, r.width, r.height, new Color(0.04f, 0.06f, 0.1f, 0.7f)); GEnd(); }
                Color tc = boss ? new Color(1f, 0.4f, 0.6f) : Color.white;
                if (!evOpen) tc = new Color(1, 1, 1, 0.35f);
                Text(r.x + 18 * s, r.y, r.width, bh * 0.62f, label, 25, tc);
                string info = td.name + (ev.reverse ? " TERS" : "") + "  •  " + ev.laps + " TUR" + (ev.fanTarget > 0 ? "  •  HEDEF " + ev.fanTarget.ToString("N0") + " TARAFTAR" : "  •  " + tier.boss.title + "'ı geç");
                Text(r.x + 18 * s, r.y + bh * 0.5f, r.width, bh * 0.5f, info, 17, new Color(0.75f, 0.85f, 1f, evOpen ? 0.85f : 0.3f));
                Lights(x + bw - 170 * s, ry + bh * 0.5f - 18 * s, 36 * s, Career.Lights(careerTier, e), boss);
                ry += bh + 10 * s;
            }
            if (Career.BossBeaten(careerTier))
                Text(x, ry + 4 * s, bw, 34 * s, "LİDER YENİLDİ  -  " + CarModel.All[tier.boss.car].name + " AÇILDI", 22, new Color(0.4f, 1f, 0.5f));
            if (Button(new Rect(x, ry + 44 * s, 300 * s, 70 * s), "GERİ")) menuScreen = Screen2.Main;
        }

        int FirstUnlocked()
        {
            for (int i = 0; i < CarModel.All.Length; i++) if (Career.CarUnlocked(i)) return i;
            return 6;
        }

        void DrawQuick(float x, float y, float bw, float bh, float gap)
        {
            int n = TrackDef.All.Length;
            quickTrack = Mathf.Clamp(quickTrack, 0, n - 1);
            var td = TrackDef.All[quickTrack];
            if (Button(new Rect(x, y, 80 * s, bh), "<")) { quickTrack = (quickTrack + n - 1) % n; g.LoadTrack(quickTrack, quickReverse); }
            Text(x + 90 * s, y, bw - 180 * s, bh, td.name, 40, Color.white, TextAnchor.MiddleCenter);
            if (Button(new Rect(x + bw - 80 * s, y, 80 * s, bh), ">")) { quickTrack = (quickTrack + 1) % n; g.LoadTrack(quickTrack, quickReverse); }
            Text(x, y + bh + 4 * s, bw, 34 * s, td.sub, 20, new Color(0.75f, 0.85f, 1f));
            Text(x, y + bh + 38 * s, bw, 30 * s, "UZUNLUK " + (g.track.Length / 1000f).ToString("0.0") + " km", 19, new Color(1, 1, 1, 0.6f));
            float yy = y + bh + 84 * s;
            if (Button(new Rect(x, yy, bw, bh), "YÖN: " + (quickReverse ? "TERS" : "NORMAL"))) { quickReverse = !quickReverse; g.LoadTrack(quickTrack, quickReverse); }
            yy += bh + gap;
            if (Button(new Rect(x, yy, 90 * s, bh), "-")) quickLaps = Mathf.Max(1, quickLaps - 1);
            Text(x + 100 * s, yy, bw - 200 * s, bh, quickLaps + " TUR", 32, Color.white, TextAnchor.MiddleCenter);
            if (Button(new Rect(x + bw - 90 * s, yy, 90 * s, bh), "+")) quickLaps = Mathf.Min(9, quickLaps + 1);
            yy += bh + gap;
            if (Button(new Rect(x, yy, bw * 0.48f, bh), "GERİ")) menuScreen = Screen2.Main;
            if (Button(new Rect(x + bw * 0.52f, yy, bw * 0.48f, bh), "ARAÇ SEÇ", true))
            {
                pending = new RaceConfig { track = quickTrack, reverse = quickReverse, laps = quickLaps };
                menuScreen = Screen2.Garage; RefreshPreview();
            }
        }

        void StatBar(float x, float y, float w, string label, float v, string val)
        {
            Text(x, y, w, 26 * s, label, 20, new Color(0.8f, 0.85f, 1f));
            Text(x, y, w, 26 * s, val, 20, new Color(1, 1, 1, 0.7f), TextAnchor.MiddleRight);
            if (rep)
            {
                GBegin();
                Box(x, y + 28 * s, w, 14 * s, new Color(1, 1, 1, 0.1f));
                Box(x, y + 28 * s, w * Mathf.Lerp(0.15f, 1f, v), 14 * s, Color.Lerp(Accent, Accent2, v));
                GEnd();
            }
        }

        void DrawControls(float x, float y)
        {
            string[] lines =
            {
                "KLAVYE",
                "W / Yukarı ok  Gaz        S / Aşağı ok  Fren - Geri vites",
                "A / D  veya  Sol / Sağ ok  Direksiyon     SPACE  El freni / Drift",
                "E / F  Güçlendirme (ileri)     Q / R  Güçlendirme (geri)",
                "TAB / SHIFT  Güçlendirme seç     C  Arkaya bak     ESC  Duraklat",
                "",
                "OYUN KOLU",
                "Sol çubuk  Direksiyon/Gaz     A  Gaz     B  Fren     X  El freni",
                "RB  İleri ateş     LB  Geri ateş     Y  Seç     START  Duraklat",
                "",
                "DOKUNMATİK",
                "Ekrandaki SOL / SAĞ, GAZ, FREN, DRİFT, ATEŞ, GERİ ve SEÇ butonları",
                "",
                "İPUCU: Drift bitince kısa hız artışı kazanırsın. Kombo 5 sn içinde",
                "ardışık başarılı hareketle artar, taraftar kazancını katlar."
            };
            float ly = y;
            foreach (var l in lines)
            {
                bool head = l == "KLAVYE" || l == "OYUN KOLU" || l == "DOKUNMATİK";
                Text(x, ly, 900 * s, 34 * s, l, head ? 26 : 21, head ? Accent : new Color(1, 1, 1, 0.85f));
                ly += 36 * s;
            }
            if (Button(new Rect(x, ly + 10 * s, 300 * s, 72 * s), "GERİ")) menuScreen = Screen2.Main;
        }

        void DrawSettings(float x, float y, float bw, float bh, float gap)
        {
            if (Button(new Rect(x, y, bw, bh), "GRAFİK: " + (g.highQuality ? "YÜKSEK" : "PERFORMANS"))) { g.highQuality = !g.highQuality; g.ApplyQuality(); }
            if (Button(new Rect(x, y + (bh + gap), bw, bh), "HAREKET BULANIKLIĞI: " + (g.blurOn ? "AÇIK" : "KAPALI"))) { g.blurOn = !g.blurOn; g.ApplyQuality(); }
            if (Button(new Rect(x, y + (bh + gap) * 2, bw, bh), "DİKİZ AYNASI: " + (showMirror ? "AÇIK" : "KAPALI"))) showMirror = !showMirror;
            float vy = y + (bh + gap) * 3;
            Text(x, vy, bw, 40 * s, "SES: " + Mathf.RoundToInt(Sfx.master * 100) + "%", 26, Color.white);
            if (Button(new Rect(x, vy + 44 * s, bw * 0.48f, 64 * s), "-")) { Sfx.master = Mathf.Max(0, Sfx.master - 0.1f); PlayerPrefs.SetFloat("vol", Sfx.master); }
            if (Button(new Rect(x + bw * 0.52f, vy + 44 * s, bw * 0.48f, 64 * s), "+")) { Sfx.master = Mathf.Min(1, Sfx.master + 0.1f); PlayerPrefs.SetFloat("vol", Sfx.master); }
            if (Button(new Rect(x, vy + 130 * s, bw, bh), "GERİ")) menuScreen = Screen2.Main;
        }

        // ============================================================ SONUC EKRANI
        void DrawResults()
        {
            var p = g.player;
            var sc = g.score;
            if (rep)
            {
                GBegin();
                Box(0, 0, W, H, new Color(0.01f, 0.02f, 0.05f, 0.82f));
                Box(0, 150 * s, W, 4 * s, Accent2);
                GEnd();
            }
            string title = p.place == 1 ? "ZAFER!" : (p.place <= 3 ? "PODYUM!" : "YARIŞ BİTTİ");
            Text(60 * s, 30 * s, W, 110 * s, title, 84, p.place <= 3 ? new Color(1f, 0.85f, 0.25f) : Color.white);
            Text(W - 560 * s, 40 * s, 500 * s, 90 * s, p.place + ". / " + Game.CarCount, 72, Color.white, TextAnchor.MiddleRight);

            // siralama tablosu
            float tx = 60 * s, ty = 180 * s, rowH = Mathf.Min(38 * s, (H - (g.careerResult != null ? 480 : 330) * s) / 20f);
            float tw = W * 0.52f;
            Text(tx, ty - 6 * s, 80 * s, 30 * s, "SIRA", 18, Accent);
            Text(tx + 80 * s, ty - 6 * s, 300 * s, 30 * s, "SÜRÜCÜ", 18, Accent);
            Text(tx + 380 * s, ty - 6 * s, 260 * s, 30 * s, "ARAÇ", 18, Accent);
            Text(tx, ty - 6 * s, tw - 20 * s, 30 * s, "SÜRE / FARK", 18, Accent, TextAnchor.MiddleRight);
            ty += 28 * s;
            float winner = g.standings.Count > 0 && g.standings[0].finished ? g.standings[0].finishTime : 0;
            for (int i = 0; i < g.standings.Count; i++)
            {
                var c = g.standings[i];
                float ry = ty + i * rowH;
                if (rep)
                {
                    GBegin();
                    Box(tx, ry, tw, rowH - 3 * s, c.isPlayer ? new Color(0.75f, 0.2f, 0.5f, 0.55f) : new Color(1, 1, 1, i % 2 == 0 ? 0.06f : 0.03f));
                    Box(tx + 62 * s, ry + 6 * s, 8 * s, rowH - 15 * s, c.color);
                    GEnd();
                }
                float fs = Mathf.Min(22, rowH / s * 0.6f);
                Text(tx + 12 * s, ry, 60 * s, rowH, (i + 1).ToString(), fs, Color.white);
                Text(tx + 80 * s, ry, 300 * s, rowH, c.driverName, fs, Color.white);
                Text(tx + 380 * s, ry, 260 * s, rowH, c.model.name, fs, new Color(1, 1, 1, 0.7f));
                string t = c.finished ? (i == 0 ? FormatTime(c.finishTime) : "+" + FormatTime(c.finishTime - winner)) : (c.wrecked ? "İMHA" : "YARIŞIYOR  TUR " + Mathf.Clamp(c.lap, 1, Game.TotalLaps));
                Text(tx, ry, tw - 16 * s, rowH, t, fs, c.finished ? Color.white : new Color(1, 1, 1, 0.5f), TextAnchor.MiddleRight);
            }

            // istatistikler
            float sx = tx + tw + 50 * s, sy = 180 * s, sw = W - sx - 60 * s;
            var st = sc.stats;
            string[,] rows =
            {
                { "DERECE", p.place + ". / " + Game.CarCount },
                { "TOPLAM PUAN", sc.points.ToString("N0") },
                { "TARAFTAR", sc.fans.ToString("N0") },
                { "YARIŞ SÜRESİ", FormatTime(p.finishTime) },
                { "EN İYİ TUR", st.bestLap < 9999 ? FormatTime(st.bestLap) : "-" },
                { "EN YÜKSEK HIZ", Mathf.RoundToInt(p.topSpeed) + " km/s" },
                { "SOLLAMA", st.overtakes.ToString() },
                { "İSABET", st.hits.ToString() },
                { "İMHA", st.takedowns.ToString() },
                { "PİSTTEN SAVURMA", st.knockoffs.ToString() },
                { "DRİFT SÜRESİ", st.driftTime.ToString("0.0") + " sn" },
                { "EN UZUN DRİFT", st.bestDrift.ToString("0.0") + " sn" },
                { "ALINAN HASAR", Mathf.RoundToInt(st.damageTaken).ToString() },
                { "KALKAN SAVUNMASI", st.blocks.ToString() },
                { "GÜÇ TOPLANAN / KULLANILAN", st.pickups + " / " + st.powerupsUsed },
                { "İMHA OLMA", st.wrecks.ToString() },
            };
            float rh = Mathf.Min(40 * s, (H - 360 * s) / rows.GetLength(0));
            for (int i = 0; i < rows.GetLength(0); i++)
            {
                float ry = sy + i * rh;
                bool big = i < 3;
                if (rep) { GBegin(); Box(sx, ry, sw, rh - 3 * s, new Color(1, 1, 1, big ? 0.1f : 0.04f)); GEnd(); }
                Text(sx + 14 * s, ry, sw, rh, rows[i, 0], big ? 22 : 19, big ? Accent : new Color(0.8f, 0.85f, 1f));
                Text(sx, ry, sw - 14 * s, rh, rows[i, 1], big ? 26 : 21, i == 2 ? new Color(1f, 0.85f, 0.4f) : Color.white, TextAnchor.MiddleRight);
            }

            float bw = 400 * s, bh = 78 * s;
            float by = H - bh - 36 * s;
            var cr = g.careerResult;
            if (cr != null)
            {
                float cx = 60 * s, cyy = H - 150 * s;
                if (rep) { GBegin(); Box(cx, cyy - 8 * s, W * 0.52f, 120 * s, new Color(0.75f, 0.2f, 0.5f, 0.25f)); GEnd(); }
                var ev = Career.Tiers[g.cfg.tier].events[g.cfg.ev];
                Text(cx + 16 * s, cyy, 600 * s, 40 * s, "KARİYER: " + ev.name, 24, Accent);
                Lights(cx + 16 * s, cyy + 48 * s, 40 * s, cr.newMask, g.cfg.boss != null);
                string msg = "+" + cr.fansEarned.ToString("N0") + " TARAFTAR" + (cr.gained > 0 ? "   +" + cr.gained + " IŞIK" : "");
                if (cr.bossWon) msg += "   LİDER YENİLDİ!";
                if (cr.tierUnlocked) msg += "   YENİ LİG AÇILDI!";
                Text(cx + 190 * s, cyy + 44 * s, W * 0.52f - 200 * s, 40 * s, msg, 22, new Color(1f, 0.85f, 0.4f));
                if (cr.unlockedCars.Length > 0) Text(cx + 190 * s, cyy + 78 * s, W * 0.52f - 200 * s, 30 * s, "YENİ ARAÇ: " + cr.unlockedCars, 19, new Color(0.4f, 1f, 0.5f));
            }
            if (Button(new Rect(W - bw * 2 - 80 * s, by, bw, bh), "TEKRAR YARIŞ", true)) g.StartRace(g.cfg);
            if (g.cfg.Career)
            {
                if (Button(new Rect(W - bw - 60 * s, by, bw, bh), "KARİYER")) { g.ToMenu(); menuScreen = Screen2.Career; careerTier = Mathf.Min(Career.unlockedTier, Career.Tiers.Length - 1); RefreshPreview(); }
            }
            else if (Button(new Rect(W - bw - 60 * s, by, bw, bh), "ANA MENÜ")) { g.ToMenu(); menuScreen = Screen2.Main; RefreshPreview(); }
        }

        public static string FormatTime(float t)
        {
            if (t < 0 || t > 99999) return "--:--.--";
            int m = (int)(t / 60f);
            float sec = t - m * 60;
            return m.ToString("0") + ":" + sec.ToString("00.00");
        }
    }
}
