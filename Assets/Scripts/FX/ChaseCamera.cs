using UnityEngine;

namespace CeyoRush
{
    // Ucuncu sahis takip kamerasi: hiz ile FOV, sarsinti, drift gecikmesi, menu/bitis yorungesi + dikiz aynasi.
    public class ChaseCamera : MonoBehaviour
    {
        public Camera cam;
        public Camera mirror;
        public RenderTexture mirrorRT;
        public Car target;
        public Transform showcase;
        // garaj vitrini: oyuncu parmakla / fareyle kamerayi aracin etrafinda dondurur
        public float orbitYaw = 35f, orbitPitch = 12f, orbitDist = 8.2f;
        public bool lookBack;
        public enum Mode { Chase, Orbit, Flyby }
        // yonetici paneli kamera cekimleri
        public enum Cine { Normal, Auto, Drone, Trackside, Bumper, Side, Spin, Hood }
        public Cine cine = Cine.Normal;
        float shotT; int autoShot; Vector3 sidePoint; bool sideSet; Vector3 cineFwd = Vector3.forward;
        public void ResetCine() { shotT = 0; sideSet = false; }
        public Mode mode = Mode.Flyby;
        float shake, kick;
        Vector3 smoothDir = Vector3.forward;
        Vector3 vel;
        float fov = 62f;
        float flyT;
        int mirrorFrame;
        public int mirrorEvery = 1;

        public void Init()
        {
            cam = gameObject.AddComponent<Camera>();
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 1800f;
            cam.fieldOfView = 62f;
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.allowHDR = false;
            gameObject.AddComponent<AudioListener>();
            gameObject.tag = "MainCamera";

            var mgo = new GameObject("DikizAynasi");
            mgo.transform.SetParent(transform.parent, false);
            mirror = mgo.AddComponent<Camera>();
            mirror.enabled = false;
            mirror.fieldOfView = 38f;
            mirror.nearClipPlane = 0.5f;
            mirror.farClipPlane = 320f;
            mirror.clearFlags = CameraClearFlags.Skybox;
            SetMirrorQuality(true);
        }

        // yuksek grafikte HDR: neon/far/patlama gercek parlaklikta, bloom ve ACES ton eslemesi ile
        void CineTick(float dt, Track tr)
        {
            var t = target;
            Cine shot = cine;
            shotT += dt;
            if (cine == Cine.Auto)
            {
                Cine[] seq = { Cine.Trackside, Cine.Drone, Cine.Side, Cine.Bumper, Cine.Spin, Cine.Trackside, Cine.Hood };
                float len = seq[autoShot % seq.Length] == Cine.Trackside ? 6f : 4.5f;
                if (shotT > len) { shotT = 0; autoShot++; sideSet = false; }
                shot = seq[autoShot % seq.Length];
            }
            if (t.Speed > 2f) cineFwd = Vector3.Slerp(cineFwd, t.vel.normalized, 1f - Mathf.Exp(-2.5f * dt));
            Vector3 fw = cineFwd; fw.y = 0; if (fw.sqrMagnitude < 0.01f) fw = t.Forward; fw.Normalize();
            Vector3 rt = Vector3.Cross(Vector3.up, fw);
            Vector3 car = t.WorldPos + Vector3.up * 0.8f;
            bool snap = shotT < dt * 1.5f;
            float follow = snap ? 1f : 1f - Mathf.Exp(-5f * dt);
            float fovT = 55f;
            switch (shot)
            {
                case Cine.Drone:
                {
                    Vector3 p = car - fw * 16f + Vector3.up * 10f + rt * Mathf.Sin(Time.time * 0.3f) * 4f;
                    transform.position = Vector3.Lerp(transform.position, p, follow);
                    transform.rotation = Quaternion.LookRotation(car - transform.position);
                    fovT = 50f; break;
                }
                case Cine.Trackside:
                {
                    if (!sideSet || Vector3.Dot(sidePoint - t.pos, fw) < -30f)
                    {
                        int ahead = Mathf.RoundToInt(Mathf.Max(40f, t.Speed * 3f) / Track.Spacing);
                        int i = tr.Wrap(t.idx + ahead);
                        float side = (autoShot % 2 == 0) ? 1f : -1f;
                        sidePoint = tr.P[i] + tr.R[i] * side * (Track.HalfWidth + 3.5f) + Vector3.up * 1.1f;
                        sideSet = true; transform.position = sidePoint;
                    }
                    transform.position = sidePoint;
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(car - transform.position), snap ? 1f : 1f - Mathf.Exp(-10f * dt));
                    float dist = Vector3.Distance(transform.position, car);
                    fovT = Mathf.Clamp(2f * Mathf.Atan(5.5f / Mathf.Max(dist, 1f)) * Mathf.Rad2Deg, 9f, 60f);
                    cam.fieldOfView = fovT; return;
                }
                case Cine.Bumper:
                {
                    var ct = t.transform;
                    transform.position = ct.position + ct.forward * 2.6f + ct.up * 0.55f;
                    transform.rotation = Quaternion.LookRotation(ct.forward, ct.up);
                    fovT = 78f; break;
                }
                case Cine.Hood:
                {
                    var ct = t.transform;
                    transform.position = ct.position + ct.forward * 0.4f + ct.up * 1.45f;
                    transform.rotation = Quaternion.LookRotation(ct.forward + ct.up * -0.05f, ct.up);
                    fovT = 72f; break;
                }
                case Cine.Side:
                {
                    Vector3 p = car + rt * 6.5f + fw * 1.5f + Vector3.up * 0.6f;
                    transform.position = Vector3.Lerp(transform.position, p, snap ? 1f : 1f - Mathf.Exp(-9f * dt));
                    transform.rotation = Quaternion.LookRotation(car - transform.position);
                    fovT = 48f; break;
                }
                default: // Spin
                {
                    float a = Time.time * 0.45f;
                    Vector3 p = car + new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * 8.5f + Vector3.up * 1.6f;
                    transform.position = Vector3.Lerp(transform.position, p, follow);
                    transform.rotation = Quaternion.LookRotation(car - transform.position);
                    fovT = 52f; break;
                }
            }
            cam.fieldOfView = snap ? fovT : Mathf.Lerp(cam.fieldOfView, fovT, 1f - Mathf.Exp(-4f * dt));
        }

        public void CamFar(float f) { if (cam != null) cam.farClipPlane = f; }

        public void SetHDR(bool on)
        {
            if (cam == null) return;
            cam.allowHDR = on;
            cam.allowMSAA = true;
            var pf = GetComponent<PostFX>();
            if (pf != null) pf.hdr = on;
        }

        // ---- duzlemsel yansima (islak yol): zemin (y=0.03) uzerinden aynalanmis ikinci kamera ----
        Camera refl; RenderTexture reflRT; int reflLevel;
        const float ReflH = 0.03f;

        public void SetReflQuality(int q)
        {
            reflLevel = q;
            if (q < 2)
            {
                Shader.SetGlobalFloat("_CeyoReflOn", 0f);
                if (reflRT != null) { reflRT.Release(); Destroy(reflRT); reflRT = null; }
                return;
            }
            float f = q >= 3 ? 0.6f : 0.4f;
            int w = Mathf.Max(256, Mathf.RoundToInt(Screen.width * f)), h = Mathf.Max(144, Mathf.RoundToInt(Screen.height * f));
            if (reflRT != null) { reflRT.Release(); Destroy(reflRT); }
            reflRT = new RenderTexture(w, h, 16, SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.DefaultHDR) ? RenderTextureFormat.DefaultHDR : RenderTextureFormat.Default);
            reflRT.name = "YolYansimasi";
            reflRT.Create();
            if (refl == null)
            {
                var rgo = new GameObject("YolYansimaKamerasi");
                rgo.transform.SetParent(transform.parent, false);
                refl = rgo.AddComponent<Camera>();
                refl.enabled = false;
            }
            Shader.SetGlobalTexture("_CeyoRefl", reflRT);
        }

        static Matrix4x4 ReflectionMatrix(Vector4 p)
        {
            Matrix4x4 m = Matrix4x4.identity;
            m.m00 = 1f - 2f * p.x * p.x; m.m01 = -2f * p.x * p.y; m.m02 = -2f * p.x * p.z; m.m03 = -2f * p.w * p.x;
            m.m10 = -2f * p.y * p.x; m.m11 = 1f - 2f * p.y * p.y; m.m12 = -2f * p.y * p.z; m.m13 = -2f * p.w * p.y;
            m.m20 = -2f * p.z * p.x; m.m21 = -2f * p.z * p.y; m.m22 = 1f - 2f * p.z * p.z; m.m23 = -2f * p.w * p.z;
            return m;
        }

        void RenderReflection()
        {
            bool wet = Game.I != null && Game.I.track != null && Game.I.track.def != null && Game.I.track.def.theme != null && Game.I.track.def.theme.wet >= 0.25f;
            if (reflLevel < 2 || refl == null || reflRT == null || !wet || cam.transform.position.y < ReflH + 0.3f || Game.I.state == Game.State.Menu)
            {
                Shader.SetGlobalFloat("_CeyoReflOn", 0f);
                return;
            }
            refl.CopyFrom(cam);
            refl.enabled = false;
            refl.targetTexture = reflRT;
            refl.farClipPlane = 520f;
            refl.allowHDR = cam.allowHDR;
            refl.allowMSAA = false;
            Vector4 plane = new Vector4(0f, 1f, 0f, -ReflH);
            refl.worldToCameraMatrix = cam.worldToCameraMatrix * ReflectionMatrix(plane);
            Matrix4x4 vm = refl.worldToCameraMatrix;
            Vector3 cpos = vm.MultiplyPoint(new Vector3(0, ReflH + 0.07f, 0));
            Vector3 cn = vm.MultiplyVector(Vector3.up).normalized;
            Vector4 cp = new Vector4(cn.x, cn.y, cn.z, -Vector3.Dot(cpos, cn));
            refl.projectionMatrix = cam.CalculateObliqueMatrix(cp);
            GL.invertCulling = true;
            refl.Render();
            GL.invertCulling = false;
            Shader.SetGlobalTexture("_CeyoRefl", reflRT);
            Shader.SetGlobalFloat("_CeyoReflOn", 1f);
        }

        public void SetMirrorQuality(bool high)
        {
            if (mirrorRT != null) { mirror.targetTexture = null; mirrorRT.Release(); Destroy(mirrorRT); }
            mirrorRT = high ? new RenderTexture(640, 170, 16) : new RenderTexture(384, 102, 16);
            mirrorRT.Create();
            mirror.targetTexture = mirrorRT;
            mirrorEvery = high ? 1 : 2;
        }

        public void Shake(float amount) { shake = Mathf.Min(1.2f, shake + amount); if (Game.I != null && Game.I.hud != null) Game.I.hud.Jolt(amount); }
        public void Kick(float amount) { kick = Mathf.Max(kick, amount); }

        public void Snap()
        {
            if (target == null) return;
            smoothDir = target.Forward;
            Vector3 p = target.pos - smoothDir * 7f + Vector3.up * 2.6f;
            transform.position = p;
            transform.rotation = Quaternion.LookRotation(target.pos + smoothDir * 6f + Vector3.up * 1.2f - p);
            vel = Vector3.zero;
        }

        public void Tick(float dt)
        {
            if (dt <= 0) dt = 0.0001f;
            var tr = Game.I.track;
            shake = Mathf.MoveTowards(shake, 0, dt * 1.8f);
            kick = Mathf.MoveTowards(kick, 0, dt * 0.8f);
            Vector3 shakeOff = Vector3.zero;
            if (shake > 0)
            {
                float t = Time.time * 28f;
                shakeOff = new Vector3(Mathf.PerlinNoise(t, 0) - 0.5f, Mathf.PerlinNoise(0, t) - 0.5f, 0) * shake * 0.7f;
            }

            if (mode == Mode.Flyby && showcase != null)
            {
                Vector3 c = showcase.position + Vector3.up * 0.6f;
                Quaternion oq = showcase.rotation * Quaternion.Euler(orbitPitch, 180f + orbitYaw, 0);
                Vector3 sp = c + oq * new Vector3(0, 0, -orbitDist);
                Vector3 right = oq * Vector3.right;
                // arac ekranin sagina yakin dursun (solda bilgi paneli var)
                Vector3 orbLook = c - right * (orbitDist * 0.22f);
                transform.position = Vector3.Lerp(transform.position, sp - right * (orbitDist * 0.22f), 1f - Mathf.Exp(-6f * dt));
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(orbLook - transform.position), 1f - Mathf.Exp(-8f * dt));
                cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, 50f, dt * 2f);
                return;
            }
            if (mode == Mode.Flyby || target == null)
            {
                flyT += dt * 9f;
                float d = Mathf.Repeat(flyT, tr.Length);
                int i = tr.Wrap(Mathf.RoundToInt(d / Track.Spacing));
                int j = tr.Wrap(i + 30);
                Vector3 p = tr.P[i] + tr.R[i] * 8f + Vector3.up * 6f;
                transform.position = Vector3.Lerp(transform.position, p, 1f - Mathf.Exp(-2f * dt));
                Quaternion q = Quaternion.LookRotation(tr.P[j] + Vector3.up * 2f - transform.position);
                transform.rotation = Quaternion.Slerp(transform.rotation, q, 1f - Mathf.Exp(-2f * dt));
                cam.fieldOfView = 60f;
                return;
            }

            if (mode == Mode.Orbit)
            {
                float a = Time.time * 0.35f;
                Vector3 p = target.WorldPos + new Vector3(Mathf.Sin(a) * 9f, 3.2f, Mathf.Cos(a) * 9f);
                transform.position = Vector3.Lerp(transform.position, p, 1f - Mathf.Exp(-3f * dt));
                transform.rotation = Quaternion.LookRotation(target.WorldPos + Vector3.up * 0.8f - transform.position);
                cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, 55f, dt * 2f);
                return;
            }

            if (cine != Cine.Normal && mode == Mode.Chase) { CineTick(dt, tr); return; }

            // takip
            Vector3 dir = target.Forward;
            if (target.Speed > 3f && target.HasControl)
            {
                Vector3 vd = target.vel.normalized;
                if (Vector3.Dot(vd, dir) < -0.2f) vd = dir; // geri giderken
                dir = Vector3.Slerp(dir, vd, 0.35f);
            }
            float lag = target.drifting ? 3.2f : 6.5f;
            smoothDir = Vector3.Slerp(smoothDir, dir, 1f - Mathf.Exp(-lag * dt)).normalized;
            Vector3 look = lookBack ? -smoothDir : smoothDir;
            float speed01 = Mathf.Clamp01(target.Speed / 70f);
            float dist = Mathf.Lerp(6.0f, 7.4f, speed01) + kick * 2.2f;
            float height = Mathf.Lerp(2.15f, 1.85f, speed01);
            Vector3 targetPos = target.pos + Vector3.up * height - look * dist;
            transform.position = Vector3.SmoothDamp(transform.position, targetPos, ref vel, 0.06f, Mathf.Infinity, dt);
            // kamerayi bariyer icinde tut
            int ci = tr.Nearest(transform.position, target.idx, 30);
            float lat = tr.Lateral(transform.position, ci);
            float lim = Track.WallDist + 6f;
            if (Mathf.Abs(lat) > lim) transform.position -= tr.R[ci] * (lat - Mathf.Sign(lat) * lim);

            Vector3 lookAt = target.WorldPos + Vector3.up * 1.15f + look * 5f;
            transform.rotation = Quaternion.LookRotation(lookAt - transform.position) * Quaternion.Euler(shakeOff.y * 6f, shakeOff.x * 6f, shakeOff.x * 3f);
            transform.position += transform.right * shakeOff.x * 0.4f + transform.up * shakeOff.y * 0.4f;

            float targetFov = 60f + speed01 * 26f + (target.nitroTimer > 0 ? 14f : 0f) + (target.driftBoostTimer > 0 ? 6f : 0f) + kick * 16f;
            fov = Mathf.Lerp(fov, targetFov, 1f - Mathf.Exp(-3f * dt));
            cam.fieldOfView = fov;

            RenderReflection();

            // dikiz aynasi
            if (mirror != null)
            {
                Vector3 mp = target.WorldPos + Vector3.up * 1.7f + target.Forward * 0.5f;
                mirror.transform.position = mp;
                mirror.transform.rotation = Quaternion.LookRotation(-target.Forward + Vector3.down * 0.06f);
                mirrorFrame++;
                if (mirrorFrame % mirrorEvery == 0 && Game.I.hud.showMirror) mirror.Render();
            }

            // hiz cizgileri
            float lines = Mathf.Clamp01((target.Speed - 28f) / 26f) * 1.3f + (target.nitroTimer > 0 ? 1.0f : 0f);
            FX.SpeedLines(cam, target.vel, Mathf.Clamp01(lines));
            // yuksek hizda hafif titreme: yola yakin, hizli his
            if (target.Speed > 40f) transform.position += (transform.right * (Random.value - 0.5f) + transform.up * (Random.value - 0.5f)) * 0.012f * Mathf.Clamp01((target.Speed - 40f) / 40f);
        }
    }

    // Hiz bulaniklastirma (radyal motion blur), bloom, renk derecelendirme, vinyet.
    public class PostFX : MonoBehaviour
    {
        public Material mat;
        public float radial;
        public float flash;
        public Color flashColor = Color.red;
        public bool bloom = true;
        public bool enabledFX = true;
        public float chroma;
        public float bloomInt = 0.9f;
        public bool hdr;
        public Color tint = new Color(1f, 1f, 1.02f);

        void Awake()
        {
            if (Res.PostSh != null && Res.PostSh.isSupported) mat = new Material(Res.PostSh);
        }

        void OnRenderImage(RenderTexture src, RenderTexture dst)
        {
            if (mat == null || !enabledFX) { Graphics.Blit(src, dst); return; }
            RenderTexture bloomRT = null;
            if (bloom)
            {
                int w = src.width / 4, h = src.height / 4;
                var a = RenderTexture.GetTemporary(w, h, 0, src.format);
                var b = RenderTexture.GetTemporary(w, h, 0, src.format);
                mat.SetFloat("_Threshold", hdr ? 0.95f : 0.72f);
                Graphics.Blit(src, a, mat, 0);
                mat.SetVector("_BlurDir", new Vector4(1f / w, 0, 0, 0));
                Graphics.Blit(a, b, mat, 1);
                mat.SetVector("_BlurDir", new Vector4(0, 1f / h, 0, 0));
                Graphics.Blit(b, a, mat, 1);
                mat.SetVector("_BlurDir", new Vector4(2f / w, 0, 0, 0));
                Graphics.Blit(a, b, mat, 1);
                mat.SetVector("_BlurDir", new Vector4(0, 2f / h, 0, 0));
                Graphics.Blit(b, a, mat, 1);
                RenderTexture.ReleaseTemporary(b);
                bloomRT = a;
                mat.SetTexture("_BloomTex", a);
                mat.SetFloat("_BloomInt", bloomInt);
            }
            else
            {
                mat.SetTexture("_BloomTex", Texture2D.blackTexture);
                mat.SetFloat("_BloomInt", 0f);
            }
            mat.SetFloat("_Radial", radial);
            mat.SetVector("_Center", new Vector4(0.5f, 0.56f, 0, 0));
            mat.SetFloat("_Vignette", 0.55f);
            mat.SetFloat("_Chroma", chroma);
            mat.SetVector("_Tint", new Vector4(tint.r, tint.g, tint.b, 1f));
            mat.SetFloat("_Tonemap", hdr ? 1f : 0f);
            mat.SetFloat("_Flash", flash);
            mat.SetColor("_FlashColor", flashColor);
            Graphics.Blit(src, dst, mat, 2);
            if (bloomRT != null) RenderTexture.ReleaseTemporary(bloomRT);
        }
    }
}
