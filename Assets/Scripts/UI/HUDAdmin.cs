using UnityEngine;

namespace CeyoRush
{
    // YONETICI PANELI (sifreli): sinematik kamera, otopilot (kendi aracini NPC gibi surdur),
    // HUD gizleme, yavas cekim, kamera hedefi secimi. Reklam / video cekimi icin.
    // Acma: Ayarlar veya Duraklat menusundeki YONETICI butonu, yarista sol ust koseye 3 kez dokunma, ya da F1.
    public partial class HUD
    {
        const string AdminPass = "1210enver";
        public bool adminOpen, adminAsk, hudHidden;
        string adminInput = "";
        TouchScreenKeyboard adminKb;

        // telefon klavyesi buyuk harf / bosluk / Turkce karakter ekleyebilir: hepsini yok say
        static string NormPass(string t)
        {
            if (t == null) return "";
            var sb = new System.Text.StringBuilder();
            foreach (char ch in t)
            {
                if (char.IsWhiteSpace(ch)) continue;
                char c = ch;
                if (c == 'İ' || c == 'I' || c == 'ı') c = 'i';
                sb.Append(char.ToLowerInvariant(c));
            }
            return sb.ToString();
        }

        void TryAdminPass()
        {
            if (NormPass(adminInput) == AdminPass)
            {
                PlayerPrefs.SetInt("adm", 1);
                adminAsk = false; adminOpen = true;
                if (adminKb != null) { adminKb.active = false; adminKb = null; }
                Sfx.Play2D(Sfx.Fanfare, 0.5f, 1.3f);
            }
            else { adminWrongT = 2f; adminInput = ""; if (adminKb != null) adminKb.text = ""; Sfx.Play2D(Sfx.Warning, 0.5f, 1f); }
        }
        float adminWrongT;
        int cornerTaps; float cornerTapT;

        public bool AdminUnlocked { get { return PlayerPrefs.GetInt("adm", 0) == 1; } }

        public void OpenAdmin()
        {
            if (AdminUnlocked) { adminOpen = true; adminAsk = false; }
            else { adminAsk = true; adminInput = ""; }
        }

        // yarista gizli giris: sol ust koseye 1 sn icinde 3 dokunma / F1
        void AdminHotkeys()
        {
            if (Input.GetKeyDown(KeyCode.F1)) { if (adminOpen) adminOpen = false; else OpenAdmin(); }
            if (Input.GetKeyDown(KeyCode.F2) && AdminUnlocked) hudHidden = !hudHidden;
            cornerTapT -= Time.unscaledDeltaTime;
            if (cornerTapT <= 0) cornerTaps = 0;
            bool tap = false; Vector2 p = Vector2.zero;
            for (int i = 0; i < Input.touchCount; i++)
            {
                var t = Input.GetTouch(i);
                if (t.phase == TouchPhase.Began) { tap = true; p = new Vector2(t.position.x, Screen.height - t.position.y); }
            }
            if (Input.touchCount == 0 && Input.GetMouseButtonDown(0)) { tap = true; p = new Vector2(Input.mousePosition.x, Screen.height - Input.mousePosition.y); }
            if (tap && g.state != Game.State.Menu && p.x < Screen.height * 0.12f && p.y < Screen.height * 0.12f)
            {
                cornerTaps++; cornerTapT = 1f;
                if (cornerTaps >= 3) { cornerTaps = 0; if (adminOpen) adminOpen = false; else OpenAdmin(); }
            }
        }

        void DrawAdminPassword()
        {
            float w = 640 * s, h = 330 * s, x = (W - w) * 0.5f, y = (H - h) * 0.5f;
            Color c = new Color(1f, 0.3f, 0.35f);
            if (rep)
            {
                GBegin();
                Box(0, 0, W, H, new Color(0, 0, 0, 0.6f));
                Box(x, y, w, h, new Color(0.02f, 0.03f, 0.07f, 0.96f));
                Box(x, y, w, 6 * s, c);
                GEnd();
            }
            Italic(true);
            Text(x + 30 * s, y + 24 * s, w, 50 * s, "YÖNETİCİ PANELİ", 34, c);
            Italic(false);
            Text(x + 30 * s, y + 78 * s, w, 30 * s, "Şifreyi gir", 18, new Color(1, 1, 1, 0.7f));
            Rect fr = new Rect(x + 30 * s, y + 120 * s, w - 60 * s, 70 * s);
            if (Application.isMobilePlatform)
            {
                // telefon: sistem klavyesini kendimiz acip metni her karede okuyoruz
                if (adminKb == null)
                    adminKb = TouchScreenKeyboard.Open(adminInput, TouchScreenKeyboardType.Default, false, false, false, false, "Şifre");
                if (adminKb != null)
                {
                    adminInput = adminKb.text ?? "";
                    if (adminKb.status == TouchScreenKeyboard.Status.Done && rep) { TryAdminPass(); adminKb = null; }
                }
                if (rep) { GBegin(); Box(fr.x, fr.y, fr.width, fr.height, new Color(1, 1, 1, 0.08f)); GEnd(); }
                Text(fr.x + 16 * s, fr.y, fr.width, fr.height, new string('*', adminInput.Length) + (Mathf.Repeat(Time.unscaledTime, 1f) < 0.5f ? "|" : ""), 30, Color.white);
                if (GUI.Button(fr, GUIContent.none, GUIStyle.none)) adminKb = TouchScreenKeyboard.Open(adminInput, TouchScreenKeyboardType.Default, false, false, false, false, "Şifre");
            }
            else
            {
                var fs = new GUIStyle(GUI.skin.textField) { fontSize = Mathf.RoundToInt(30 * s), alignment = TextAnchor.MiddleLeft };
                GUI.SetNextControlName("admpw");
                adminInput = GUI.PasswordField(fr, adminInput, '*', 32, fs);
                GUI.FocusControl("admpw");
            }
            Text(x + 30 * s, y + 226 * s, w - 60 * s, 26 * s, adminInput.Length + " karakter", 15, new Color(1, 1, 1, 0.45f));
            if (adminWrongT > 0)
            {
                adminWrongT -= Time.unscaledDeltaTime;
                Text(x + 30 * s, y + 194 * s, w, 30 * s, "Yanlış şifre", 18, new Color(1f, 0.35f, 0.3f));
            }
            bool enter = Event.current.type == EventType.KeyDown && (Event.current.keyCode == KeyCode.Return || Event.current.keyCode == KeyCode.KeypadEnter);
            if (Button(new Rect(x + 30 * s, y + h - 96 * s, (w - 80 * s) * 0.45f, 70 * s), "İPTAL"))
            {
                adminAsk = false;
                if (adminKb != null) { adminKb.active = false; adminKb = null; }
            }
            if (Button(new Rect(x + w - 30 * s - (w - 80 * s) * 0.55f, y + h - 96 * s, (w - 80 * s) * 0.55f, 70 * s), "GİR", true) || enter)
            {
                TryAdminPass();
            }
        }

        static readonly string[] CamNames = { "NORMAL", "SİNEMATİK (OTOMATİK)", "DRON", "YOL KENARI", "ÖN TAMPON", "YANDAN TAKİP", "DÖNEN", "ARAÇ İÇİ (KAPUT)" };
        static readonly float[] SpeedSteps = { 1f, 0.5f, 0.25f, 0.1f };
        static readonly string[] SpeedNames = { "NORMAL", "YAVAŞ x0.5", "YAVAŞ x0.25", "ÇOK YAVAŞ x0.1" };

        int adminPage;

        void DrawAdminPanel()
        {
            Color c = new Color(1f, 0.3f, 0.35f);
            float w = 640 * s, rh = 64 * s, gap = 8 * s;
            float x = W - w - 30 * s, y = 30 * s;
            int rows = adminPage == 0 ? 9 : Tune.All.Length + 1;
            float h = 70 * s + rows * (rh + gap) + 90 * s;
            if (rep)
            {
                GBegin();
                Box(x - 16 * s, y - 10 * s, w + 32 * s, h, new Color(0.01f, 0.015f, 0.04f, 0.88f));
                Box(x - 16 * s, y - 10 * s, w + 32 * s, 5 * s, c);
                GEnd();
            }
            Italic(true);
            Text(x, y, w, 50 * s, "YÖNETİCİ PANELİ", 28, c);
            Italic(false);
            float ry = y + 60 * s;
            bool racing = g.state != Game.State.Menu && g.player != null;

            int pd = OptionRow(new Rect(x, ry, w, rh), "SAYFA", adminPage == 0 ? "SAHNE / KAMERA" : "FİZİK AYARI", c);
            if (pd != 0) adminPage = 1 - adminPage;
            ry += rh + gap;
            if (adminPage == 1)
            {
                foreach (var it in Tune.All)
                {
                    int td = OptionRow(new Rect(x, ry, w, rh), it.label, Tune.V(it).ToString("0.##"), c);
                    if (td != 0) Tune.Set(it, it.v + td * it.step);
                    ry += rh + gap;
                }
                if (Button(new Rect(x, ry + 6 * s, w * 0.48f, 70 * s), "KAPAT", true)) adminOpen = false;
                if (Button(new Rect(x + w * 0.52f, ry + 6 * s, w * 0.48f, 70 * s), "VARSAYILAN")) Tune.Reset();
                Text(x, y + h - 30 * s, w, 24 * s, "Değerler anında geçerli ve telefona kaydedilir", 14, new Color(1, 1, 1, 0.5f));
                return;
            }

            int d = OptionRow(new Rect(x, ry, w, rh), "OTOPİLOT", g.autopilot ? "AÇIK (NPC SÜRÜYOR)" : "KAPALI", c);
            if (d != 0) g.SetAutopilot(!g.autopilot);
            ry += rh + gap;
            d = OptionRow(new Rect(x, ry, w, rh), "KAMERA", CamNames[(int)g.cam.cine], c);
            if (d != 0) { int n = CamNames.Length; g.cam.cine = (ChaseCamera.Cine)(((int)g.cam.cine + d + n) % n); g.cam.ResetCine(); }
            ry += rh + gap;
            string tgt = g.cam.target != null ? g.cam.target.driverName : "-";
            d = OptionRow(new Rect(x, ry, w, rh), "HEDEF ARAÇ", tgt, c);
            if (d != 0 && racing && g.cars.Count > 0)
            {
                int i = Mathf.Max(0, g.cars.IndexOf(g.cam.target));
                i = (i + d + g.cars.Count) % g.cars.Count;
                g.cam.target = g.cars[i];
            }
            ry += rh + gap;
            d = OptionRow(new Rect(x, ry, w, rh), "HUD / TUŞLAR", hudHidden ? "GİZLİ" : "GÖRÜNÜR", c);
            if (d != 0) hudHidden = !hudHidden;
            ry += rh + gap;
            d = OptionRow(new Rect(x, ry, w, rh), "ZAMAN AKIŞI", SpeedNames[g.adminSpeed], c);
            if (d != 0) { g.adminSpeed = (g.adminSpeed + d + SpeedSteps.Length) % SpeedSteps.Length; g.ApplyTimeScale(); }
            ry += rh + gap;
            d = OptionRow(new Rect(x, ry, w, rh), "GÜNEŞ / GECE", Theme.TimeNames[g.timeMode], c);
            if (d != 0 && !racing) { g.timeMode = (g.timeMode + d + 3) % 3; g.LoadTrack(quickTrack, quickReverse); }
            ry += rh + gap;
            d = OptionRow(new Rect(x, ry, w, rh), "RAKİPLER", g.aiFrozen ? "DURDURULDU" : "YARIŞIYOR", c);
            if (d != 0) g.aiFrozen = !g.aiFrozen;
            ry += rh + gap;
            if (Button(new Rect(x, ry, w, rh), "HER ŞEYİ AÇ  (LİGLER, ETAPLAR, ARAÇLAR)")) { Career.UnlockAll(); Warn("HER ŞEY AÇILDI", new Color(0.4f, 1f, 0.5f), 2f); }
            ry += rh + gap;
            if (Button(new Rect(x, ry + 6 * s, w * 0.48f, 70 * s), "KAPAT", true)) adminOpen = false;
            if (Button(new Rect(x + w * 0.52f, ry + 6 * s, w * 0.48f, 70 * s), "SIFIRLA"))
            {
                g.SetAutopilot(false); g.cam.cine = ChaseCamera.Cine.Normal; hudHidden = false; g.adminSpeed = 0; g.aiFrozen = false;
                g.ApplyTimeScale(); if (g.player != null) g.cam.target = g.player;
            }
            if (!racing) Text(x, y + h - 30 * s, w, 24 * s, "Kamera, otopilot ve HUD seçenekleri yarışta çalışır", 14, new Color(1, 1, 1, 0.5f));
            else Text(x, y + h - 30 * s, w, 24 * s, "Gizli giriş: sol üst köşeye 3 kez dokun  •  F1 panel  •  F2 HUD", 14, new Color(1, 1, 1, 0.5f));
        }
    }
}
