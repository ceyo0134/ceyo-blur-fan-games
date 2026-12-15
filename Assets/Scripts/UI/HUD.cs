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

        enum Screen2 { Main, Garage, Controls, Settings }
        Screen2 menuScreen = Screen2.Main;

        GUIStyle lbl, btn, btnSel;
        Texture2D texBtn, texBtnHover, texBtnActive, texBtnSel;
        Vector2[] mapPts;
        GameObject preview;

        static readonly Color Panel = new Color(0.02f, 0.05f, 0.1f, 0.72f);
        static readonly Color PanelDark = new Color(0.01f, 0.02f, 0.05f, 0.85f);
        static readonly Color Accent = new Color(0.25f, 0.62f, 1f, 1f);
        static readonly Color Accent2 = new Color(1f, 0.32f, 0.62f, 1f);

        void Start()
        {
            g = Game.I;
            var tr = g.track;
            var pts = new List<Vector2>();
            for (int i = 0; i < tr.N; i += 3) pts.Add(new Vector2(tr.P[i].x, tr.P[i].z));
            mapPts = pts.ToArray();
            texBtn = Solid(new Color(0.04f, 0.09f, 0.18f, 0.88f));
            texBtnHover = Solid(new Color(0.1f, 0.28f, 0.55f, 0.95f));
            texBtnActive = Solid(new Color(0.2f, 0.5f, 0.95f, 1f));
            texBtnSel = Solid(new Color(0.75f, 0.2f, 0.5f, 0.95f));
            RefreshPreview();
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
            bigT += dt; itemUsedT += dt; itemGainT += dt; comboLostT += dt;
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
        void V(float x, float y) { GL.Vertex3(x, H - y, 0); }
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
            if (shadow)
            {
                lbl.normal.textColor = new Color(0, 0, 0, c.a * 0.7f);
                GUI.Label(new Rect(x + 2 * s, y + 2 * s, w, h), t, lbl);
            }
            lbl.normal.textColor = c;
            GUI.Label(new Rect(x, y, w, h), t, lbl);
        }

        bool Button(Rect r, string t, bool selected = false)
        {
            bool b = GUI.Button(r, t, selected ? btnSel : btn);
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
            DrawPosition(p);
            DrawMirror(p);
            DrawMinimap(p);
            DrawScore();
            DrawItems(p);
            DrawWarnings();
            DrawBigText();
        }

        void DrawPosition(Car p)
        {
            float x = 28 * s, y = 26 * s, w = 330 * s, h = 150 * s;
            if (rep)
            {
                GBegin();
                Para(x, y, w, h, 18 * s, Panel);
                Para(x, y, w, 5 * s, 1 * s, Accent);
                Para(x, y + h - 3 * s, w * 0.55f, 3 * s, 0, new Color(Accent.r, Accent.g, Accent.b, 0.5f));
                GEnd();
            }
            Text(x + 28 * s, y + 8 * s, w, 40 * s, "POSITION", 30, Accent);
            string pl = p.place.ToString();
            Text(x + 40 * s, y + 38 * s, 200 * s, 110 * s, pl, 96, Color.white);
            Text(x + 40 * s + (pl.Length * 50f + 8f) * s, y + 78 * s, 120 * s, 60 * s, "/" + Game.CarCount, 44, new Color(0.85f, 0.9f, 1f));
            // tur sureleri
            float lapT = g.state == Game.State.Race ? g.raceTime - p.lapStartTime : 0;
            Text(x + 22 * s, y + h + 4 * s, w, 34 * s, "TUR  " + FormatTime(lapT), 22, new Color(0.85f, 0.9f, 1f, 0.9f));
            if (p.bestLap < 9999f) Text(x + 22 * s, y + h + 30 * s, w, 34 * s, "EN İYİ  " + FormatTime(p.bestLap), 22, new Color(0.6f, 1f, 0.6f, 0.9f));
            Text(x + 22 * s, y + h + 56 * s, w, 34 * s, "SÜRE  " + FormatTime(g.raceTime), 22, new Color(0.85f, 0.9f, 1f, 0.7f));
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

        void DrawMinimap(Car p)
        {
            float R = 112 * s;
            float cx = W - R - 44 * s, cy = R + 40 * s;
            float range = 300f;
            if (rep)
            {
                GBegin();
                // panel
                Para(cx - R - 20 * s, cy - R - 22 * s, R * 2 + 48 * s, R * 2 + 44 * s, 14 * s, Panel);
                Circle(cx, cy, R, new Color(0.02f, 0.06f, 0.14f, 0.85f), 48);
                // pist
                float sn = Mathf.Sin(p.yaw), cs = Mathf.Cos(p.yaw);
                Vector2 prev = Vector2.zero; bool prevIn = false;
                for (int i = 0; i <= mapPts.Length; i++)
                {
                    Vector2 wp = mapPts[i % mapPts.Length];
                    float dx = wp.x - p.pos.x, dz = wp.y - p.pos.z;
                    float rx = dx * cs - dz * sn, ry = dx * sn + dz * cs;
                    Vector2 sp = new Vector2(cx + rx / range * R, cy - ry / range * R);
                    bool inside = (rx * rx + ry * ry) < range * range * 0.92f;
                    if (i > 0 && inside && prevIn) Line(prev.x, prev.y, sp.x, sp.y, 7 * s, new Color(0.85f, 0.92f, 1f, 0.85f));
                    prev = sp; prevIn = inside;
                }
                // baslangic cizgisi
                {
                    var t0 = g.track.P[0];
                    Vector2 sp = MapPos(p, t0, cx, cy, R, range);
                    if ((sp - new Vector2(cx, cy)).magnitude < R) Box(sp.x - 5 * s, sp.y - 5 * s, 10 * s, 10 * s, Color.white);
                }
                // toplama noktalari
                foreach (var pk in g.combat.pickups)
                {
                    if (!pk.active) continue;
                    Vector2 sp = MapPos(p, pk.pos, cx, cy, R, range);
                    if ((sp - new Vector2(cx, cy)).magnitude < R - 4 * s) Box(sp.x - 2 * s, sp.y - 2 * s, 4 * s, 4 * s, PowerInfo.Col(pk.type));
                }
                // fuzeler ve mayinlar
                foreach (var m in g.combat.missiles)
                {
                    Vector2 sp = MapPos(p, m.pos, cx, cy, R, range);
                    if ((sp - new Vector2(cx, cy)).magnitude < R) Circle(sp.x, sp.y, 4 * s, new Color(1f, 0.2f, 0.1f), 8);
                }
                foreach (var m in g.combat.mines)
                {
                    Vector2 sp = MapPos(p, m.pos, cx, cy, R, range);
                    if ((sp - new Vector2(cx, cy)).magnitude < R) Circle(sp.x, sp.y, 3.5f * s, new Color(1f, 0.6f, 0.1f), 8);
                }
                // rakipler
                foreach (var c in g.cars)
                {
                    if (c == p) continue;
                    Vector2 sp = MapPos(p, c.pos, cx, cy, R, range);
                    Vector2 d = sp - new Vector2(cx, cy);
                    if (d.magnitude > R - 6 * s) sp = new Vector2(cx, cy) + d.normalized * (R - 6 * s);
                    Color col = c.wrecked ? new Color(0.4f, 0.4f, 0.4f) : (c.place < p.place ? new Color(1f, 0.35f, 0.2f) : new Color(1f, 0.7f, 0.2f));
                    Circle(sp.x, sp.y, 6 * s, new Color(0, 0, 0, 0.6f), 10);
                    Circle(sp.x, sp.y, 4.5f * s, col, 10);
                }
                // oyuncu oku
                Tri(cx, cy - 13 * s, cx + 9 * s, cy + 9 * s, cx - 9 * s, cy + 9 * s, new Color(0, 0, 0, 0.6f));
                Tri(cx, cy - 11 * s, cx + 7 * s, cy + 7 * s, cx - 7 * s, cy + 7 * s, Color.white);
                Ring(cx, cy, R, R + 5 * s, Accent, 64);
                // hiz yayi
                float sp01 = Mathf.Clamp01(p.Kmh / 300f);
                Ring(cx, cy, R + 8 * s, R + 13 * s, new Color(1, 1, 1, 0.12f), 48, 0.55f, 0.95f);
                Ring(cx, cy, R + 8 * s, R + 13 * s, p.nitroTimer > 0 ? new Color(0.5f, 0.85f, 1f) : Accent2, 48, 0.55f, 0.55f + 0.4f * sp01);
                // hiz kutusu
                Para(cx - 10 * s, cy + R + 30 * s, R + 50 * s, 70 * s, 12 * s, Panel);
                GEnd();
            }
            int lap = Mathf.Clamp(p.lap, 1, Game.TotalLaps);
            Text(cx + R - 110 * s, cy - R - 20 * s, 130 * s, 34 * s, "LAPS", 26, Accent, TextAnchor.MiddleRight);
            Text(cx + R - 110 * s, cy - R + 8 * s, 130 * s, 40 * s, lap + "/" + Game.TotalLaps, 36, Color.white, TextAnchor.MiddleRight);
            Text(cx + R - 110 * s, cy + R - 60 * s, 130 * s, 28 * s, "KM/H", 20, Accent, TextAnchor.MiddleRight);
            Text(cx + R - 110 * s, cy + R - 38 * s, 130 * s, 40 * s, Mathf.RoundToInt(p.Kmh).ToString(), 34, Color.white, TextAnchor.MiddleRight);
            Text(cx - 10 * s, cy + R + 30 * s, R + 40 * s, 70 * s, Mathf.RoundToInt(p.Kmh).ToString(), 54, Color.white, TextAnchor.MiddleRight);
        }

        Vector2 MapPos(Car p, Vector3 w, float cx, float cy, float R, float range)
        {
            float sn = Mathf.Sin(p.yaw), cs = Mathf.Cos(p.yaw);
            float dx = w.x - p.pos.x, dz = w.z - p.pos.z;
            float rx = dx * cs - dz * sn, ry = dx * sn + dz * cs;
            return new Vector2(cx + rx / range * R, cy - ry / range * R);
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

            for (int i = 0; i < 3; i++)
            {
                float x = x0 + i * (size + gap);
                bool has = i < p.items.Count;
                bool sel = has && i == p.slot;
                float sc = sel ? 1.08f : 0.92f;
                if (sel && itemGainT < 0.3f) sc += (0.3f - itemGainT) * 0.6f;
                float bs = size * sc;
                float bx = x + (size - bs) * 0.5f, by = y + (size - bs) * 0.5f;
                Color col = has ? PowerInfo.Col(p.items[i]) : new Color(0.4f, 0.45f, 0.5f);
                if (rep)
                {
                    GBegin();
                    Box(bx, by, bs, bs, sel ? new Color(0.03f, 0.08f, 0.16f, 0.9f) : Panel);
                    Frame(bx, by, bs, bs, (sel ? 4 : 2) * s, sel ? col : new Color(col.r, col.g, col.b, 0.5f));
                    if (has)
                    {
                        Circle(bx + bs * 0.5f, by + bs * 0.45f, bs * 0.34f, new Color(col.r, col.g, col.b, 0.18f), 24);
                        DrawIcon(p.items[i], bx + bs * 0.5f, by + bs * 0.45f, bs * 0.55f, col);
                    }
                    GEnd();
                }
                if (has) Text(bx, by + bs * 0.72f, bs, bs * 0.28f, PowerInfo.Short(p.items[i]), 18, Color.white, TextAnchor.MiddleCenter);
            }
            // kullanim animasyonu
            if (itemUsedT < 0.6f)
            {
                float k = itemUsedT / 0.6f;
                Color c = PowerInfo.Col(itemUsedType);
                float cx = W * 0.5f, cy = y - 90 * s - k * 60 * s;
                if (rep)
                {
                    GBegin();
                    Ring(cx, y + size * 0.5f, size * (0.5f + k), size * (0.55f + k), new Color(c.r, c.g, c.b, 1f - k), 40);
                    DrawIcon(itemUsedType, cx, cy, size * 0.6f * (1f + k * 0.3f), new Color(c.r, c.g, c.b, 1f - k));
                    GEnd();
                }
                Text(0, cy + 40 * s, W, 40 * s, PowerInfo.Name(itemUsedType), 30, new Color(c.r, c.g, c.b, 1f - k), TextAnchor.MiddleCenter);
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
            float y = (showMirror ? 230 : 40) * s;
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
            Text(i.rFire.x, i.rFire.y, i.rFire.width, i.rFire.height, "ATEŞ", 26, Color.white, TextAnchor.MiddleCenter);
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
            if (Button(new Rect(x, y + bh + 16 * s, bw, bh), "YENİDEN BAŞLAT")) g.StartRace();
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
                GradBox(0, 0, W * 0.5f, H, new Color(0.01f, 0.02f, 0.05f, 0.88f), new Color(0.01f, 0.03f, 0.08f, 0.75f));
                Quad(W * 0.5f, 0, W * 0.5f + 160 * s, 0, W * 0.5f, H, W * 0.5f, H, new Color(0.01f, 0.025f, 0.065f, 0.8f));
                Box(60 * s, 230 * s, 440 * s, 6 * s, Accent2);
                GEnd();
            }
            Text(60 * s, 60 * s, 900 * s, 130 * s, "CEYO RUSH", 112, Color.white);
            Text(66 * s, 170 * s, 900 * s, 50 * s, "3D ARAÇ SAVAŞI YARIŞI  |  20 ARAÇ  |  3 TUR  |  8 GÜÇ", 26, Accent);

            float x = 60 * s, y = 290 * s, bw = 520 * s, bh = 82 * s, gap = 18 * s;
            switch (menuScreen)
            {
                case Screen2.Main:
                    if (Button(new Rect(x, y, bw, bh), "YARIŞA BAŞLA")) { g.StartRace(); }
                    if (Button(new Rect(x, y + (bh + gap), bw, bh), "GARAJ / ARAÇ SEÇ")) menuScreen = Screen2.Garage;
                    if (Button(new Rect(x, y + (bh + gap) * 2, bw, bh), "KONTROLLER")) menuScreen = Screen2.Controls;
                    if (Button(new Rect(x, y + (bh + gap) * 3, bw, bh), "AYARLAR")) menuScreen = Screen2.Settings;
                    var m = CarModel.All[g.selectedModel];
                    Text(x, y + (bh + gap) * 4 + 20 * s, bw, 40 * s, "SEÇİLİ ARAÇ:  " + m.name + "  (" + Game.PlayerColorNames[g.selectedColor] + ")", 24, new Color(1, 1, 1, 0.8f));
                    Text(x, H - 70 * s, W, 40 * s, "Pistteki parlayan küreleri topla, rakiplerini alt et, taraftar kazan!", 22, new Color(1, 1, 1, 0.6f));
                    break;
                case Screen2.Garage: DrawGarage(x, y, bw); break;
                case Screen2.Controls: DrawControls(x, y); break;
                case Screen2.Settings: DrawSettings(x, y, bw, bh, gap); break;
            }
        }

        void DrawGarage(float x, float y, float bw)
        {
            var m = CarModel.All[g.selectedModel];
            float bh = 72 * s;
            if (Button(new Rect(x, y, 90 * s, bh), "<")) { g.selectedModel = (g.selectedModel + CarModel.All.Length - 1) % CarModel.All.Length; RefreshPreview(); }
            Text(x + 100 * s, y, bw - 200 * s, bh, m.name, 44, Color.white, TextAnchor.MiddleCenter);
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
            if (Button(new Rect(x, cy + 150 * s, bw * 0.48f, 76 * s), "GERİ")) menuScreen = Screen2.Main;
            if (Button(new Rect(x + bw * 0.52f, cy + 150 * s, bw * 0.48f, 76 * s), "YARIŞ!", true)) g.StartRace();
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
            float tx = 60 * s, ty = 180 * s, rowH = Mathf.Min(38 * s, (H - 330 * s) / 20f);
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
                string t = c.finished ? (i == 0 ? FormatTime(c.finishTime) : "+" + FormatTime(c.finishTime - winner)) : (c.wrecked ? "İMHA" : "YARIŞIYOR  TUR " + Mathf.Clamp(c.lap, 1, 3));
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
            if (Button(new Rect(W - bw * 2 - 80 * s, by, bw, bh), "TEKRAR YARIŞ", true)) g.StartRace();
            if (Button(new Rect(W - bw - 60 * s, by, bw, bh), "ANA MENÜ")) { g.ToMenu(); menuScreen = Screen2.Main; RefreshPreview(); }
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
