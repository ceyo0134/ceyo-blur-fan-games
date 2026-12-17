using UnityEngine;

namespace CeyoRush
{
    // Klavye + oyun kolu + dokunmatik kontroller.
    public class PlayerInput
    {
        public float steer, throttle;
        public bool handbrake, fireFwd, fireBack, cycle, drop, pause, lookBack;
        public bool touchActive;
        public int selectSlot = -1;   // guc secme: 0..2 (1/2/3 tuslari, ok yukari/asagi d-pad, HUD yuvalarina dokunma)
        public static Rect[] slotRects = new Rect[3];   // HUD her karede doldurur (ekran koordinati, ust-sol)
        public static int slotRectCount;
        public static Rect[] rackRects = new Rect[3];   // arabanin arkasindaki 3D raf yuvalari (PowerRack doldurur)
        public static int rackRectCount;

        static int SlotAt(Vector2 p)
        {
            for (int i = 0; i < rackRectCount; i++) if (rackRects[i].width > 0 && rackRects[i].Contains(p)) return i;
            for (int i = 0; i < slotRectCount; i++) if (slotRects[i].Contains(p)) return i;
            return -1;
        }
        float steerSmooth;

        // dokunmatik: TouchLayout tuslari (HUD cizer, burasi okur) + istege bagli kaydirmali direksiyon
        public readonly bool[] pressed = new bool[TouchLayout.Count];
        public int slideFinger = -1; public Vector2 slideOrigin, slideCur;
        bool prevFire, prevBack, prevCycle, prevPause, prevDrop;

        // ---- oyun kolu: Xbox ve PlayStation ayni yerlesim (Blur'daki gibi) ----
        // Xbox: A=guc kullan, X=guc sec, B=el freni, Y=gucu at | PlayStation: Capraz, Kare, Yuvarlak, Ucgen
        // Capraz/A basiliyken geri (cubuk ya da yon tusu asagi) = arkaya at. Sol cubuk / yon tuslari = direksiyon, R2/L2 = gaz/fren.
        static string[] padNames = new string[0]; static float padNamesT = -10f;
        static bool padIsPS; static bool padAny;
        static readonly float[] axRest = new float[12]; static readonly bool[] axInit = new bool[12];

        static void PollPads()
        {
            if (Time.unscaledTime - padNamesT < 2f) return;
            padNamesT = Time.unscaledTime;
            try { padNames = Input.GetJoystickNames(); } catch { padNames = new string[0]; }
            padAny = false; padIsPS = false;
            foreach (var n0 in padNames)
            {
                if (string.IsNullOrEmpty(n0)) continue;
                padAny = true;
                string n = n0.ToLowerInvariant();
                if (n.Contains("wireless controller") || n.Contains("dualshock") || n.Contains("dualsense") || n.Contains("playstation") || n.Contains("ps4") || n.Contains("ps5") || n.Contains("sony")) padIsPS = true;
            }
        }

        static float Ax(int k)   // "CA<k>" = oyun kolu k. ekseni (editor betigi tanimlar)
        {
            try { return Input.GetAxisRaw("CA" + k); } catch { return 0f; }
        }

        // tetik: dinlenme degerine gore 0..1
        static float Trig(int k)
        {
            if (k < 1 || k > 11) return 0f;
            float v = Ax(k);
            if (!axInit[k]) { axInit[k] = true; axRest[k] = v < -0.6f ? -1f : 0f; }
            float n = axRest[k] < -0.5f ? (v + 1f) * 0.5f : Mathf.Clamp01(v);
            return n > 0.12f ? n : 0f;
        }

        static bool PadBtn(int ps, int xb)
        {
            // PlayStation (Windows/Linux/macOS): Kare0 Capraz1 Yuvarlak2 Ucgen3; Android ve Xbox: A0 B1 X2 Y3
            bool psLayout = padIsPS && Application.platform != RuntimePlatform.Android;
            int b = psLayout ? ps : xb;
            return Input.GetKey((KeyCode)((int)KeyCode.JoystickButton0 + b));
        }

        public void LayoutTouch() { TouchLayout.Load(); }

        public void Read(float dt)
        {
            float kSteer = 0, kThr = 0;
            bool kHb = false, kFire = false, kBack = false, kCycle = false, kPause = false;

            bool kDrop = false;
            // klavye (Blur PC gibi): WASD surus, Space el freni; ok tuslari gucler icin:
            // Yukari = gucu kullan, Asagi = arkaya kullan, Sol = guc sec, Sag = gucu yola at
            if (Input.GetKey(KeyCode.A)) kSteer -= 1;
            if (Input.GetKey(KeyCode.D)) kSteer += 1;
            if (Input.GetKey(KeyCode.W)) kThr += 1;
            if (Input.GetKey(KeyCode.S)) kThr -= 1;
            kHb = Input.GetKey(KeyCode.Space);
            kFire = Input.GetKey(KeyCode.UpArrow) || Input.GetKey(KeyCode.E) || Input.GetKey(KeyCode.F) || Input.GetKey(KeyCode.Return) || Input.GetKey(KeyCode.LeftControl);
            kBack = Input.GetKey(KeyCode.DownArrow) || Input.GetKey(KeyCode.Q) || Input.GetKey(KeyCode.R);
            kCycle = Input.GetKey(KeyCode.LeftArrow) || Input.GetKey(KeyCode.Tab) || Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.X);
            kDrop = Input.GetKey(KeyCode.RightArrow) || Input.GetKey(KeyCode.G);
            kPause = Input.GetKey(KeyCode.Escape) || Input.GetKey(KeyCode.P);
            lookBack = Input.GetKey(KeyCode.C);
            selectSlot = -1;
            if (Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad1)) selectSlot = 0;
            if (Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Keypad2)) selectSlot = 1;
            if (Input.GetKeyDown(KeyCode.Alpha3) || Input.GetKeyDown(KeyCode.Keypad3)) selectSlot = 2;
            if (Input.touchCount == 0 && Input.GetMouseButtonDown(0))
            {
                int ms = SlotAt(new Vector2(Input.mousePosition.x, Screen.height - Input.mousePosition.y));
                if (ms >= 0) selectSlot = ms;
            }

            // oyun kolu (varsayilan Input Manager eksenleri + butonlar)
            PollPads();
            if (padAny)
            {
                // sol cubuk (CA1/CA2) + yon tuslari; eksenler tanimli degilse varsayilan eksenler (klavye bunlara karismasin diye ok/AD basiliyken okunmaz)
                float jx = Ax(1), jy = -Ax(2);
                bool axisOk = true;
                try { Input.GetAxisRaw("CA1"); } catch { axisOk = false; }
                if (!axisOk && !Input.GetKey(KeyCode.A) && !Input.GetKey(KeyCode.D) && !Input.GetKey(KeyCode.LeftArrow) && !Input.GetKey(KeyCode.RightArrow)
                    && !Input.GetKey(KeyCode.W) && !Input.GetKey(KeyCode.S) && !Input.GetKey(KeyCode.UpArrow) && !Input.GetKey(KeyCode.DownArrow))
                { try { jx = Input.GetAxisRaw("Horizontal"); jy = Input.GetAxisRaw("Vertical"); } catch { } }
                float dx = 0, dy = 0;
                if (Application.platform == RuntimePlatform.Android) { dx = Ax(7); dy = -Ax(8); }
                else if (padIsPS) { dx = Ax(7); dy = -Ax(8); }
                else { dx = Ax(6); dy = Ax(7); }
                if (Mathf.Abs(dx) > Mathf.Abs(jx)) jx = dx;
                float deadz = 0.18f;
                if (Mathf.Abs(jx) > deadz && Mathf.Abs(jx) > Mathf.Abs(kSteer)) kSteer = jx;
                // gaz / fren: R2 / L2 (Windows), her platformda sol cubuk ileri / geri
                float rt = 0, lt = 0;
                if (Application.platform != RuntimePlatform.Android)
                { if (padIsPS) { lt = Trig(4); rt = Trig(5); } else { lt = Trig(9); rt = Trig(10); } }
                if (PadBtn(6, 6) && padIsPS) lt = 1f;
                if (PadBtn(7, 7) && padIsPS) rt = 1f;
                float thr = rt - lt;
                if (Mathf.Abs(thr) < 0.01f && Mathf.Abs(jy) > 0.3f) thr = jy;
                if (Mathf.Abs(thr) > 0.01f && Mathf.Abs(kThr) < 0.01f) kThr = Mathf.Clamp(thr, -1f, 1f);
                bool backHeld = dy < -0.5f || jy < -0.5f;
                // Capraz / A: gucu kullan (geri basiliyken arkaya). Kare / X: sec. Yuvarlak / B: el freni. Ucgen / Y: gucu at.
                bool useBtn = PadBtn(1, 0), selBtn = PadBtn(0, 2), hbBtn = PadBtn(2, 1), dropBtn = PadBtn(3, 3);
                if (useBtn) { if (backHeld) kBack = true; else kFire = true; }
                if (selBtn) kCycle = true;
                if (hbBtn) kHb = true;
                if (dropBtn) kDrop = true;
                if (Input.GetKey(KeyCode.JoystickButton5)) kFire = true;       // RB / R1
                if (Input.GetKey(KeyCode.JoystickButton4)) kBack = true;       // LB / L1
                if (Input.GetKey(KeyCode.JoystickButton7) || (!padIsPS && Input.GetKey(KeyCode.JoystickButton9)) || (padIsPS && Input.GetKey(KeyCode.JoystickButton9))) kPause = true; // Start / Options
                if (Input.GetKey(KeyCode.JoystickButton8)) lookBack = true;
            }

            // dokunmatik
            if (Input.touchCount > 0) touchActive = true;
            for (int k = 0; k < pressed.Length; k++) pressed[k] = false;
            float touchSteer = 0f; bool touchSteerSet = false;
            if (touchActive)
            {
                TouchLayout.Load();
                bool slideAlive = false;
                float S = Mathf.Min(Screen.width / 1920f * 1.15f, Screen.height / 1080f);
                for (int i = 0; i < Input.touchCount; i++)
                {
                    var t = Input.GetTouch(i);
                    Vector2 p = new Vector2(t.position.x, Screen.height - t.position.y);
                    if (TouchLayout.slideSteer && t.fingerId == slideFinger)
                    {
                        if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled) continue;
                        slideAlive = true; slideCur = p;
                        touchSteer = Mathf.Clamp((p.x - slideOrigin.x) / (110f * S), -1f, 1f); touchSteerSet = true;
                        continue;
                    }
                    if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled) continue;
                    if (t.phase == TouchPhase.Began)
                    {
                        int si = SlotAt(p);
                        if (si >= 0) { selectSlot = si; continue; }
                    }
                    int h = TouchLayout.Hit(p);
                    if (h < 0)
                    {
                        // kaydirmali direksiyon: ekranin sol yarisinda tustan bagimsiz parmak
                        if (TouchLayout.slideSteer && slideFinger < 0 && t.phase == TouchPhase.Began && p.x < Screen.width * 0.45f && p.y > Screen.height * 0.3f)
                        { slideFinger = t.fingerId; slideOrigin = p; slideCur = p; slideAlive = true; }
                        continue;
                    }
                    pressed[h] = true;
                    switch ((TouchLayout.B)h)
                    {
                        case TouchLayout.B.Left: touchSteer = -1; touchSteerSet = true; break;
                        case TouchLayout.B.Right: touchSteer = 1; touchSteerSet = true; break;
                        case TouchLayout.B.Gas: kThr = 1; break;
                        case TouchLayout.B.Brake: kThr = -1; break;
                        case TouchLayout.B.Drift: kHb = true; break;
                        case TouchLayout.B.Fire: kFire = true; break;
                        case TouchLayout.B.Back: kBack = true; break;
                        case TouchLayout.B.Cycle: kCycle = true; break;
                        case TouchLayout.B.Pause: kPause = true; break;
                    }
                }
                if (!slideAlive) slideFinger = -1;
                if (pressed[(int)TouchLayout.B.Gas] && pressed[(int)TouchLayout.B.Brake]) kThr = -1;
            }
            bool digitalTouch = touchSteerSet && slideFinger < 0;
            if (touchSteerSet) kSteer = touchSteer;
            // dokunmatik tuslarda: hizli giderken tam kilit yok, direksiyon yavasca artar (ince ayar)
            if (digitalTouch && Game.I != null && Game.I.player != null)
                kSteer *= Mathf.Lerp(1f, 0.62f, Mathf.Clamp01(Game.I.player.Speed / 55f));

            // direksiyon yumusatma (klavye / tus icin)
            float rate = Mathf.Abs(kSteer) > Mathf.Abs(steerSmooth) ? (digitalTouch ? 3.2f : 5f) : 9f;
            steerSmooth = slideFinger >= 0 ? kSteer : Mathf.MoveTowards(steerSmooth, kSteer, rate * dt);
            steer = steerSmooth;
            throttle = kThr;
            handbrake = kHb;

            fireFwd = kFire && !prevFire;
            fireBack = kBack && !prevBack;
            cycle = kCycle && !prevCycle;
            drop = kDrop && !prevDrop;
            pause = kPause && !prevPause;
            prevFire = kFire; prevBack = kBack; prevCycle = kCycle; prevPause = kPause; prevDrop = kDrop;
        }
    }
}
