using UnityEngine;

namespace CeyoRush
{
    // Klavye + oyun kolu + dokunmatik kontroller.
    public class PlayerInput
    {
        public float steer, throttle;
        public bool handbrake, fireFwd, fireBack, cycle, pause, lookBack;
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
        bool prevFire, prevBack, prevCycle, prevPause;
        public void LayoutTouch() { TouchLayout.Load(); }

        public void Read(float dt)
        {
            float kSteer = 0, kThr = 0;
            bool kHb = false, kFire = false, kBack = false, kCycle = false, kPause = false;

            // klavye
            if (Input.GetKey(KeyCode.LeftArrow) || Input.GetKey(KeyCode.A)) kSteer -= 1;
            if (Input.GetKey(KeyCode.RightArrow) || Input.GetKey(KeyCode.D)) kSteer += 1;
            if (Input.GetKey(KeyCode.UpArrow) || Input.GetKey(KeyCode.W)) kThr += 1;
            if (Input.GetKey(KeyCode.DownArrow) || Input.GetKey(KeyCode.S)) kThr -= 1;
            kHb = Input.GetKey(KeyCode.Space);
            kFire = Input.GetKey(KeyCode.E) || Input.GetKey(KeyCode.F) || Input.GetKey(KeyCode.Return) || Input.GetKey(KeyCode.LeftControl);
            kBack = Input.GetKey(KeyCode.Q) || Input.GetKey(KeyCode.R);
            kCycle = Input.GetKey(KeyCode.Tab) || Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.X);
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
            float jx = 0, jy = 0;
            try { jx = Input.GetAxis("Horizontal"); jy = Input.GetAxis("Vertical"); } catch { }
            if (Mathf.Abs(jx) > Mathf.Abs(kSteer)) kSteer = jx;
            if (Mathf.Abs(jy) > 0.3f && Mathf.Abs(kThr) < 0.01f) kThr = jy;
            if (Input.GetKey(KeyCode.JoystickButton0)) kThr = 1;           // A
            if (Input.GetKey(KeyCode.JoystickButton1)) kThr = -1;          // B
            if (Input.GetKey(KeyCode.JoystickButton2)) kHb = true;         // X
            if (Input.GetKey(KeyCode.JoystickButton3)) kCycle = true;      // Y
            if (Input.GetKey(KeyCode.JoystickButton5)) kFire = true;       // RB
            if (Input.GetKey(KeyCode.JoystickButton4)) kBack = true;       // LB
            if (Input.GetKey(KeyCode.JoystickButton7) || Input.GetKey(KeyCode.JoystickButton9)) kPause = true; // Start
            if (Input.GetKey(KeyCode.JoystickButton8)) lookBack = true;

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
            pause = kPause && !prevPause;
            prevFire = kFire; prevBack = kBack; prevCycle = kCycle; prevPause = kPause;
        }
    }
}
