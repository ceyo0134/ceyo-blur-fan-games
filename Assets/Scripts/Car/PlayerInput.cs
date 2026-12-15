using UnityEngine;

namespace CeyoRush
{
    // Klavye + oyun kolu + dokunmatik kontroller.
    public class PlayerInput
    {
        public float steer, throttle;
        public bool handbrake, fireFwd, fireBack, cycle, pause, lookBack;
        public bool touchActive;
        float steerSmooth;

        // dokunmatik butonlar (HUD cizer, burasi okur)
        public Rect rLeft, rRight, rGas, rBrake, rDrift, rFire, rBack, rCycle, rPause;
        bool prevFire, prevBack, prevCycle, prevPause;

        public void LayoutTouch()
        {
            float s = Mathf.Min(Screen.width, Screen.height) / 1080f * 1.15f;
            float b = 190 * s, m = 34 * s;
            float H = Screen.height, W = Screen.width;
            rLeft = new Rect(m, H - b - m, b, b);
            rRight = new Rect(m * 2 + b, H - b - m, b, b);
            rGas = new Rect(W - b - m, H - b * 1.25f - m, b, b * 1.25f);
            rBrake = new Rect(W - b * 2 - m * 2, H - b * 0.8f - m, b, b * 0.8f);
            rDrift = new Rect(W - b * 2 - m * 2, H - b * 1.65f - m * 2, b, b * 0.75f);
            rFire = new Rect(W - b - m, H - b * 2.25f - m * 2, b, b * 0.9f);
            rBack = new Rect(W - b * 2 - m * 2, H - b * 2.5f - m * 3, b * 0.9f, b * 0.7f);
            rCycle = new Rect(W * 0.5f - 340 * s, H - 150 * s, 110 * s, 110 * s);
            rPause = new Rect(W * 0.5f - 45 * s, 205 * s, 90 * s, 60 * s);
        }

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
            if (touchActive)
            {
                LayoutTouch();
                for (int i = 0; i < Input.touchCount; i++)
                {
                    var t = Input.GetTouch(i);
                    if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled) continue;
                    Vector2 p = new Vector2(t.position.x, Screen.height - t.position.y);
                    if (rLeft.Contains(p)) kSteer = -1;
                    else if (rRight.Contains(p)) kSteer = 1;
                    else if (rGas.Contains(p)) kThr = 1;
                    else if (rBrake.Contains(p)) kThr = -1;
                    else if (rDrift.Contains(p)) { kHb = true; if (kThr == 0) kThr = 1; }
                    else if (rFire.Contains(p)) kFire = true;
                    else if (rBack.Contains(p)) kBack = true;
                    else if (rCycle.Contains(p)) kCycle = true;
                    else if (rPause.Contains(p)) kPause = true;
                }
            }

            // direksiyon yumusatma (klavye icin)
            float rate = Mathf.Abs(kSteer) > Mathf.Abs(steerSmooth) ? 6f : 9f;
            steerSmooth = Mathf.MoveTowards(steerSmooth, kSteer, rate * dt);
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
