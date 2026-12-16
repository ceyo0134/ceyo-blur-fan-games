using System.Collections.Generic;
using UnityEngine;

namespace CeyoRush
{
    public enum DamageKind { Collision, Wall, Missile, Bolt, Mine, Shock, Wave }

    // Arcade arac: kendi kinematik fizigi (hizlanma, fren, geri, el freni, drift), hasar, gorsel durum.
    public class Car : MonoBehaviour
    {
        public int id;
        public string driverName;
        public bool isPlayer;
        public CarModel model;
        public Color color;
        public Personality personality;
        public AIDriver ai;

        // girdiler
        public float throttle, steer;
        public bool handbrake;

        // fizik durumu (Unity Rigidbody + isin tekerlek suspansiyonu)
        public Rigidbody rb;
        public float slip;
        public bool drifting;
        public float driftTime;
        public bool offroad;
        public float airY;
        public int groundedWheels;
        bool raceActiveNow;
        float steerAngle;
        readonly float[] prevComp = new float[4];
        readonly Vector3[] attach = new Vector3[4];
        // CeyoRushVehicle fizigi (oyuncunun verdigi paket): yay/amortisor, kayma egrili lastik, Ackermann, 6 vites
        float suspRest, suspTravel, wheelR, springK, damperC, maxSusp, mountH, gripK, steerLow, steerHigh;
        float wheelbase, trackW, finalDrive, maxTorque, smoothSteer;
        int gear = 1; float shiftTimer, nitroStab; bool reverseGear;
        public float engineRpm = 950f; public int Gear { get { return reverseGear ? -1 : gear; } }
        readonly float[] wheelSteer = new float[4];
        static readonly float[] Ratios = { 3.20f, 2.15f, 1.58f, 1.22f, 0.98f, 0.82f };
        const float IdleRpm = 950f, Redline = 7200f;
        bool slipDrift;
        float airTime, upsideTimer;
        float lastKnockTime = -10f;
        public const int CarLayer = 8, GhostLayer = 9;
        static int worldMask = 1;
        public PowerRack rack;
        public event System.Action<int, PowerType> OnItemGained;
        public event System.Action<int, PowerType> OnItemUsed;
        public float spinTimer;

        // durum etkileri
        public float health, maxHealth;
        public float shieldTimer, nitroTimer, slowTimer, invulnTimer, driftBoostTimer;
        public bool wrecked;
        public float respawnTimer;

        // yaris
        public int idx;
        public int lap;
        public bool passedHalf;
        public float progress;
        public bool finished;
        public float finishTime;
        public int place;
        public float lapStartTime;
        public float bestLap = float.MaxValue;
        public float lastLapTime;
        public float stuckTimer;

        // guclendirmeler (en fazla 3)
        public readonly List<PowerType> items = new List<PowerType>();
        public int slot;

        public Car lastHitBy;
        public float lastHitTime;
        Car knockedBy;
        float knockTime;
        public Car lastAttackedBy;
        public float lastAttackTime;

        // istatistikler
        public float topSpeed;
        public int wrecks;

        // gorsel
        public CarBuilder.Parts parts;
        Vector3[] baseVerts, curVerts;
        Mesh bodyMesh;
        bool meshDirty;
        float repairGlow;
        TrailRenderer[] trails = new TrailRenderer[2];
        GameObject shieldGo;
        Material shieldMat;
        float shieldHit;
        float bodyRoll, bodyPitch, steerVis, prevVf;
        float smokeTick;
        Light headLight;
        static Mesh shieldMesh;
        Color baseColor;

        // konum / hiz: fizik govdesinden okunur, yazilinca fizige uygulanir
        public Vector3 pos
        {
            get { return rb != null ? rb.position : transform.position; }
            set { if (rb != null) rb.position = value; transform.position = value; }
        }
        public Vector3 vel
        {
            get { return rb != null ? rb.GetPointVelocity(rb.worldCenterOfMass) : Vector3.zero; }
            set { if (rb != null) rb.AddForce(value - vel, ForceMode.VelocityChange); }
        }
        public float yaw { get { Vector3 f = transform.forward; return Mathf.Atan2(f.x, f.z); } }
        public float yawRate { get { return rb != null ? rb.angularVelocity.y : 0f; } }
        public Vector3 Forward { get { float y = yaw; return new Vector3(Mathf.Sin(y), 0, Mathf.Cos(y)); } }
        public Vector3 Right { get { float y = yaw; return new Vector3(Mathf.Cos(y), 0, -Mathf.Sin(y)); } }
        public float Speed { get { Vector3 v = vel; return new Vector2(v.x, v.z).magnitude; } }
        public float ForwardSpeed { get { return Vector3.Dot(vel, transform.forward); } }
        public float Kmh { get { return Speed * 3.6f; } }
        public float GripAcc { get { return 9.81f * gripK * 0.58f; } }
        public bool HasControl { get { return !wrecked && spinTimer <= 0 && groundedWheels >= 2; } }
        public float Health01 { get { return Mathf.Clamp01(health / maxHealth); } }
        public Vector3 WorldPos { get { return pos; } }
        public PowerType? CurrentItem { get { return items.Count > 0 ? items[Mathf.Clamp(slot, 0, items.Count - 1)] : (PowerType?)null; } }

        public void Setup(int id, string name, CarModel m, Color c, bool player, Personality pers)
        {
            this.id = id; driverName = name; model = m; color = c; isPlayer = player; personality = pers;
            baseColor = Color.white;
            maxHealth = m.durability; health = maxHealth;
            parts = CarBuilder.Build(gameObject, m, c, player, id);
            baseColor = parts.paintBase;
            SetupPhysics();
            bodyMesh = parts.bodyFilter.sharedMesh;
            baseVerts = bodyMesh.vertices;
            curVerts = (Vector3[])baseVerts.Clone();

            var trailMat = Res.Cached("trailRed", () => Res.Add(new Color(1f, 0.1f, 0.15f, 0.9f), Res.Streak));
            for (int i = 0; i < 2; i++)
            {
                var tr = parts.tailPoints[i].gameObject.AddComponent<TrailRenderer>();
                tr.sharedMaterial = trailMat;
                tr.time = player ? 0.22f : 0.14f;
                tr.startWidth = 0.22f; tr.endWidth = 0.0f;
                tr.minVertexDistance = 0.6f;
                tr.startColor = new Color(1, 0.15f, 0.2f, 0.9f);
                tr.endColor = new Color(1, 0, 0.1f, 0f);
                tr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                tr.receiveShadows = false;
                tr.emitting = false;
                trails[i] = tr;
            }

            if (shieldMesh == null)
            {
                var mb = new MeshBuilder();
                mb.Sphere(Matrix4x4.identity, 1f, 24, 16);
                shieldMesh = mb.ToMesh("Kalkan");
            }
            shieldMat = new Material(Res.ShieldSh);
            shieldMat.SetColor("_Color", new Color(0.25f, 0.65f, 1f, 0.9f));
            shieldGo = MeshBuilder.Make("Kalkan", shieldMesh, shieldMat, transform, false, false);
            shieldGo.transform.localPosition = new Vector3(0, 0.7f, 0);
            shieldGo.transform.localScale = new Vector3(parts.width * 0.85f, Mathf.Max(1.2f, parts.height * 0.9f), parts.length * 0.68f);
            shieldGo.SetActive(false);

            if (player) rack = PowerRack.Attach(this);

            var gm = Game.I;
            if (gm != null && gm.track != null && gm.track.def != null && gm.track.def.theme.night) AddNightGlow(player);

            if (player)
            {
                var lg = new GameObject("Far");
                lg.transform.SetParent(parts.body, false);
                lg.transform.localPosition = new Vector3(0, 0.8f, m.length * 0.5f);
                lg.transform.localRotation = Quaternion.Euler(8, 0, 0);
                headLight = lg.AddComponent<Light>();
                headLight.type = LightType.Spot;
                headLight.range = 70;
                headLight.spotAngle = 70;
                headLight.intensity = 2.2f;
                headLight.color = new Color(1f, 0.95f, 0.85f);
                headLight.shadows = LightShadows.None;
            }
        }

        // Gece: far ve stop isiklari icin parlayan yuzeyler + onde yol aydinlatmasi (isik kaynagi olmadan ucuz).
        static Mesh glowQuad, glowFlat;
        void AddNightGlow(bool player)
        {
            if (glowQuad == null)
            {
                var mb = new MeshBuilder();
                mb.Quad(new Vector3(-0.5f, -0.5f, 0), new Vector3(-0.5f, 0.5f, 0), new Vector3(0.5f, 0.5f, 0), new Vector3(0.5f, -0.5f, 0),
                    new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0));
                glowQuad = mb.ToMesh("Parilti", false); mb.Clear();
                mb.Quad(new Vector3(-0.5f, 0, 0), new Vector3(-0.5f, 0, 1), new Vector3(0.5f, 0, 1), new Vector3(0.5f, 0, 0),
                    new Vector2(0, 0.5f), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0.5f));
                glowFlat = mb.ToMesh("FarHavuzu", false);
            }
            var head = Res.Cached("glowHead", () => Res.Add(new Color(1f, 0.95f, 0.82f, 0.85f), Res.Glow));
            var tail = Res.Cached("glowTail", () => Res.Add(new Color(1f, 0.08f, 0.1f, 0.8f), Res.Glow));
            var beam = Res.Cached("glowBeam", () => Res.Add(new Color(1f, 0.92f, 0.75f, 0.22f), Res.Glow));
            float L = parts.length, Wd = parts.width;
            for (int s = -1; s <= 1; s += 2)
            {
                var h = MeshBuilder.Make("FarParilti", glowQuad, head, parts.body, false, false);
                h.transform.localPosition = new Vector3(s * Wd * 0.33f, 0.68f, L * 0.5f + 0.08f);
                h.transform.localScale = Vector3.one * 1.5f;
                var t = MeshBuilder.Make("StopParilti", glowQuad, tail, parts.body, false, false);
                t.transform.localPosition = new Vector3(s * Wd * 0.34f, 0.8f, -L * 0.5f - 0.08f);
                t.transform.localScale = new Vector3(1.3f, 0.8f, 1f);
            }
            if (!player)
            {
                var b = MeshBuilder.Make("FarHavuzu", glowFlat, beam, parts.body, false, false);
                b.transform.localPosition = new Vector3(0, 0.06f, L * 0.5f);
                b.transform.localScale = new Vector3(5.5f, 1f, 16f);
            }
        }

        void SetupPhysics()
        {
            gameObject.layer = CarLayer;
            foreach (var t in GetComponentsInChildren<Transform>(true)) t.gameObject.layer = CarLayer;
            rb = gameObject.AddComponent<Rigidbody>();
            rb.mass = 1250f * model.mass;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            rb.maxAngularVelocity = 14f;

            float L = parts.length, W = parts.width, H = parts.height;
            wheelR = Mathf.Max(0.3f, parts.wheelRadius);
            // govde carpisma kutusu: tekerleklerin ustunden baslar (zemine suspansiyon tasir)
            var box = gameObject.AddComponent<BoxCollider>();
            float bottom = wheelR * 0.75f;
            box.center = new Vector3(0, bottom + (H - bottom) * 0.5f, 0);
            box.size = new Vector3(W * 0.96f, Mathf.Max(0.4f, H - bottom), L * 0.98f);
            SetSlippery(box);

            rb.centerOfMass = new Vector3(0, Mathf.Max(0.25f, wheelR * 0.8f) - 0.22f + 0.2f, 0);
            rb.angularDrag = 0.05f;
            rb.maxAngularVelocity = 35f;
            // suspansiyon: paket degerleri (1500 kg icin 32000 N/m), kutleye gore olceklenir
            suspRest = 0.36f; suspTravel = 0.22f;
            float mk = rb.mass / 1500f;
            springK = 32000f * mk; damperC = 4200f * mk; maxSusp = 40000f * mk;
            // denge yay boyu: tekerlek gorsel olarak modeldeki yerinde dursun
            mountH = suspRest - rb.mass * 9.81f * 0.25f / springK;
            for (int i = 0; i < 4; i++)
            {
                Vector3 c = parts.wheelLocal[i];
                attach[i] = new Vector3(c.x, c.y + mountH, c.z);
                prevComp[i] = mountH;
            }
            wheelbase = Mathf.Max(1.8f, Mathf.Abs(parts.wheelLocal[0].z - parts.wheelLocal[2].z));
            trackW = Mathf.Max(1.2f, Mathf.Abs(parts.wheelLocal[0].x - parts.wheelLocal[1].x));
            // her aracin ozellikleri: tutus, direksiyon, azami hiz (6. vites kirmizi cizgi), ivme (tork)
            // paketin yanal egrisi tepe yanal kuvveti ~0.58 x limit verir; yaris pistleri icin taban tutus yukseltildi
            gripK = Mathf.Lerp(1.65f, 1.95f, Mathf.InverseLerp(6.2f, 9.2f, model.grip));
            steerLow = Mathf.Lerp(30f, 36f, Mathf.InverseLerp(1.85f, 2.4f, model.steer));
            steerHigh = Mathf.Lerp(8.5f, 10.5f, Mathf.InverseLerp(1.85f, 2.4f, model.steer));
            finalDrive = Redline * 2f * Mathf.PI * wheelR / 60f / (model.maxSpeed * Ratios[5]);
            maxTorque = model.accel * 0.62f * rb.mass * wheelR / (Ratios[0] * finalDrive * 0.88f);
        }

        // dusuk surtunmeli fizik malzemesi (bariyere yapismasin). Unity surumleri arasinda sinif adi
        // degistigi icin (PhysicMaterial -> PhysicsMaterial) yansima ile olusturulur.
        // Kaygan govde malzemesi: araclar bariyere/birbirine yapisip durmasin.
        // (Telefonda IL2CPP kod budamasi yansima ile olusturulan malzemeyi kirdigi icin dogrudan tip kullanilir.)
#if UNITY_6000_0_OR_NEWER
        static PhysicsMaterial slippery;
        static void SetSlippery(Collider col)
        {
            if (slippery == null)
                slippery = new PhysicsMaterial("Kaygan") { dynamicFriction = 0.12f, staticFriction = 0.12f, bounciness = 0.15f,
                    frictionCombine = PhysicsMaterialCombine.Minimum };
            col.sharedMaterial = slippery;
        }
#else
        static PhysicMaterial slippery;
        static void SetSlippery(Collider col)
        {
            if (slippery == null)
                slippery = new PhysicMaterial("Kaygan") { dynamicFriction = 0.12f, staticFriction = 0.12f, bounciness = 0.15f,
                    frictionCombine = PhysicMaterialCombine.Minimum };
            col.sharedMaterial = slippery;
        }
#endif

        public static void InitPhysics()
        {
            Physics.IgnoreLayerCollision(GhostLayer, CarLayer, true);
            Physics.IgnoreLayerCollision(GhostLayer, GhostLayer, true);
            worldMask = 1; // Default katmani: zemin + bariyerler
            Time.fixedDeltaTime = 1f / 60f;
        }

        public void PlaceAt(Vector3 p, float yawRad)
        {
            var rot = Quaternion.Euler(0, yawRad * Mathf.Rad2Deg, 0);
            Teleport(p + Vector3.up * 0.05f, rot, Vector3.zero);
            idx = Game.I.track.NearestGlobal(p);
            for (int i = 0; i < 2; i++) trails[i].Clear();
        }

        void Teleport(Vector3 p, Quaternion rot, Vector3 v)
        {
            transform.SetPositionAndRotation(p, rot);
            if (rb != null)
            {
                rb.position = p; rb.rotation = rot;
                rb.angularVelocity = Vector3.zero;
                rb.AddForce(v - rb.GetPointVelocity(rb.worldCenterOfMass), ForceMode.VelocityChange);
            }
            for (int i = 0; i < 4; i++) prevComp[i] = mountH;
            EndDrift();
        }

        // ---------------------------------------------------------------- KARE MANTIGI (zamanlayicilar, drift, pist)
        public void Tick(float dt, bool raceActive)
        {
            var tr = Game.I.track;
            raceActiveNow = raceActive;
            if (invulnTimer > 0)
            {
                invulnTimer -= dt;
                int want = invulnTimer > 0 ? GhostLayer : CarLayer;
                if (gameObject.layer != want) gameObject.layer = want;
            }
            if (shieldTimer > 0) { shieldTimer -= dt; }
            if (nitroTimer > 0) nitroTimer -= dt;
            if (slowTimer > 0) slowTimer -= dt;
            if (driftBoostTimer > 0) driftBoostTimer -= dt;
            if (shieldHit > 0) shieldHit -= dt * 2f;
            if (spinTimer > 0) spinTimer -= dt;

            if (wrecked)
            {
                respawnTimer -= dt;
                if (respawnTimer <= 0) Respawn();
                return;
            }

            Vector3 v = vel;
            float vf = Vector3.Dot(v, transform.forward);
            slip = Mathf.Abs(Vector3.Dot(v, transform.right));
            bool control = HasControl;

            // drift durumu: oyuncu icin FixedUpdate'teki arcade drift belirler; rakipler el freniyle kayar
            bool nowDrift = control && slipDrift;
            if (nowDrift && !drifting) { drifting = true; driftTime = 0; }
            if (drifting)
            {
                driftTime += dt;
                if (!nowDrift)
                {
                    drifting = false;
                    if (control && driftTime > 0.7f)
                    {
                        driftBoostTimer = Mathf.Min(1.2f, driftTime * 0.3f);
                        if (isPlayer) Game.I.score.Drift(driftTime);
                    }
                }
            }

            // pist
            Vector3 p = pos;
            idx = tr.Nearest(p, idx);
            float lat = tr.Lateral(p, idx);
            offroad = Mathf.Abs(lat) > Track.OffroadDist && groundedWheels > 0;
            // emniyet: bariyerin disina tasarsa (tunel etkisi) geri al
            if (Mathf.Abs(lat) > Track.WallDist + 1.5f || p.y < -5f)
            {
                ResetOnTrack(Mathf.Clamp(lat, -8f, 8f), 15f);
            }

            // ters kalma: birkac saniye sonra piste geri koy
            bool upsideDown = transform.up.y < 0.35f;
            if (upsideDown && Speed < 5f) upsideTimer += dt; else upsideTimer = 0;
            if (upsideTimer > 1.6f) { upsideTimer = 0; ResetOnTrack(Mathf.Clamp(lat, -8f, 8f), 8f); }

            // pistten savurma bonusu
            if (knockedBy != null && Time.time - knockTime < 1.6f && offroad)
            {
                if (knockedBy.isPlayer) Game.I.score.KnockOff(this);
                knockedBy = null;
            }

            float kmh = Kmh;
            if (kmh > topSpeed) topSpeed = kmh;
        }

        void ResetOnTrack(float lat, float speed)
        {
            var tr = Game.I.track;
            int i = tr.Wrap(idx - 2);
            Vector3 p = tr.P[i] + tr.R[i] * lat + Vector3.up * 0.3f;
            Teleport(p, Quaternion.LookRotation(tr.F[i], Vector3.up), tr.F[i] * speed);
            idx = i;
            invulnTimer = Mathf.Max(invulnTimer, 1.2f);
            gameObject.layer = GhostLayer;
            for (int k = 0; k < 2; k++) trails[k].Clear();
        }

        // ---------------------------------------------------------------- FIZIK ADIMI
        // Oyuncunun verdigi CeyoRushVehicle paketinin modeli, oyunun araclarina baglanmis hali:
        // - dort tekerde isin (raycast) yay/amortisor
        // - kayma oranina/acisina gore lastik egrisi + ortak tutus cemberi
        // - hiza bagli direksiyon + Ackermann geometrisi
        // - 6 ileri otomatik vites ve motor tork egrisi
        // - el freninde arka tutus 0.56 (drift), nitro sonrasi yaw dengeleme, hava direnci/yere basma
        // Tekerlek donusu yol hizina kilitlenir (sabit adimda kararli olsun diye ayri tekerlek ataleti cozulmez).
        static float TyreCurve(float x)
        {
            // (0,0) (0.10,0.78) (0.22,1) (0.48,0.86) (1,0.58)
            if (x <= 0.10f) return x / 0.10f * 0.78f;
            if (x <= 0.22f) return Mathf.Lerp(0.78f, 1f, (x - 0.10f) / 0.12f);
            if (x <= 0.48f) return Mathf.Lerp(1f, 0.86f, (x - 0.22f) / 0.26f);
            return Mathf.Lerp(0.86f, 0.58f, Mathf.Clamp01((x - 0.48f) / 0.52f));
        }
        static float TorqueCurve(float x)
        {
            // (0,0.72) (0.22,0.93) (0.55,1) (0.82,0.96) (1,0.78)
            if (x <= 0.22f) return Mathf.Lerp(0.72f, 0.93f, x / 0.22f);
            if (x <= 0.55f) return Mathf.Lerp(0.93f, 1f, (x - 0.22f) / 0.33f);
            if (x <= 0.82f) return Mathf.Lerp(1f, 0.96f, (x - 0.55f) / 0.27f);
            return Mathf.Lerp(0.96f, 0.78f, Mathf.Clamp01((x - 0.82f) / 0.18f));
        }

        void FixedUpdate()
        {
            if (rb == null || parts == null) return;
            float dt = Time.fixedDeltaTime;
            Transform t = transform;
            Vector3 up = t.up, fwd = t.forward;
            Vector3 v = rb.GetPointVelocity(rb.worldCenterOfMass);
            float vf = Vector3.Dot(v, fwd);
            float speed = v.magnitude, kph = speed * 3.6f;
            float mass = rb.mass;

            bool alive = !wrecked;
            bool active = raceActiveNow && alive;
            float th = active ? throttle : 0f;
            bool hb = active && handbrake;
            bool spinning = spinTimer > 0;

            // girdi: ters yon once fren, durunca geri vites
            float throttleIn = 0f, brakeIn = 0f;
            if (th < -0.05f && vf * 3.6f > 4f) brakeIn = -th;
            else if (th > 0.05f && vf * 3.6f < -4f) brakeIn = th;
            else throttleIn = th;
            if (!raceActiveNow && alive) { brakeIn = 1f; throttleIn = 0f; }

            // direksiyon (hiza bagli aci + Ackermann)
            smoothSteer = Mathf.MoveTowards(smoothSteer, alive ? Mathf.Clamp(steer, -1f, 1f) : 0f, 7f * dt);
            float maxAngle = Mathf.Lerp(steerLow, steerHigh, Mathf.Clamp01(kph / 170f));
            float baseAngle = smoothSteer * maxAngle;
            wheelSteer[2] = wheelSteer[3] = 0f;
            if (Mathf.Abs(baseAngle) < 0.01f) wheelSteer[0] = wheelSteer[1] = 0f;
            else
            {
                float sign = Mathf.Sign(baseAngle);
                float radius = wheelbase / Mathf.Tan(Mathf.Abs(baseAngle) * Mathf.Deg2Rad);
                float inner = Mathf.Atan(wheelbase / Mathf.Max(0.25f, radius - trackW * 0.5f)) * Mathf.Rad2Deg;
                float outer = Mathf.Atan(wheelbase / (radius + trackW * 0.5f)) * Mathf.Rad2Deg;
                // wheelLocal[0] sol on, [1] sag on; saga donuste sag teker icteki tekerdir
                wheelSteer[0] = sign * (smoothSteer > 0f ? outer : inner);
                wheelSteer[1] = sign * (smoothSteer > 0f ? inner : outer);
            }
            steerAngle = (wheelSteer[0] + wheelSteer[1]) * 0.5f;

            // vites kutusu (vites tekerlek = yol hizindan)
            shiftTimer = Mathf.Max(0f, shiftTimer - dt);
            float wheelRpm = Mathf.Abs(vf) / wheelR * 60f / (2f * Mathf.PI);
            if (Mathf.Abs(vf) < 1.2f && throttleIn < -0.1f) reverseGear = true;
            else if (throttleIn > 0.1f) reverseGear = false;
            float ratio = reverseGear ? 3.05f : Ratios[Mathf.Clamp(gear - 1, 0, 5)];
            engineRpm = Mathf.Clamp(Mathf.Max(IdleRpm, wheelRpm * ratio * finalDrive), IdleRpm, Redline);
            if (!reverseGear && shiftTimer <= 0f)
            {
                float rf = engineRpm / Redline;
                if (rf > 0.91f && gear < 6 && kph > 20f) { gear++; shiftTimer = 0.16f; }
                else if (rf < 0.39f && gear > 1 && kph > 12f) { gear--; shiftTimer = 0.16f; }
                if (kph < 12f && throttleIn <= 0.1f) gear = 1;
            }

            // motor torku -> tekerlerde surus kuvveti
            float torque = maxTorque * TorqueCurve(engineRpm / Redline) * Mathf.Clamp01(Mathf.Abs(throttleIn));
            if (shiftTimer > 0f) torque *= 0.15f;
            if (engineRpm >= Redline - 1f && !reverseGear) torque = 0f;        // devir kesici (azami hiz)
            float limit = model.maxSpeed * (offroad ? 0.65f : 1f) * (slowTimer > 0 ? 0.45f : 1f) * (Health01 < 0.3f ? 0.94f : 1f);
            if (vf > limit) torque = 0f;
            float driveTotal = alive ? torque * ratio * finalDrive * 0.88f / wheelR * (reverseGear ? -1f : 1f) : 0f;

            // hava direnci, yuvarlanma, yere basma
            if (speed > 0.05f)
            {
                float aero = 0.5f * 1.225f * 0.596f * speed * speed;
                rb.AddForce(-v / speed * (20f + aero));
                float down = mass * 9.81f * 0.51f * 0.015f + speed * speed * 1.45f * mass * 0.00012f;
                rb.AddForce(-up * down);
            }

            float surface = (offroad ? 0.7f : 1f) * (spinning ? 0.2f : 1f) * (alive ? 1f : 0.5f);
            int g = 0;
            for (int i = 0; i < 4; i++)
            {
                bool front = i < 2;
                Vector3 mount = t.TransformPoint(attach[i]);
                float rayLen = suspRest + suspTravel + wheelR;
                RaycastHit hit;
                if (!Physics.Raycast(mount, -up, out hit, rayLen, worldMask, QueryTriggerInteraction.Ignore))
                {
                    prevComp[i] = suspRest + suspTravel;
                    parts.wheelPivots[i].localPosition = parts.wheelLocal[i] + Vector3.up * (mountH - prevComp[i]);
                    continue;
                }
                g++;
                float springLen = Mathf.Clamp(hit.distance - wheelR, Mathf.Max(0.02f, suspRest - suspTravel), suspRest + suspTravel);
                prevComp[i] = springLen;
                float compression = Mathf.Max(0f, suspRest - springLen);
                Vector3 pv = rb.GetPointVelocity(hit.point);
                float susp = Mathf.Clamp(compression * springK - Vector3.Dot(pv, up) * damperC, 0f, maxSusp);
                rb.AddForceAtPosition(up * susp, hit.point);
                parts.wheelPivots[i].localPosition = parts.wheelLocal[i] + Vector3.up * (mountH - springLen);

                // lastik
                Vector3 n = hit.normal;
                Vector3 wf = Vector3.ProjectOnPlane(Quaternion.AngleAxis(wheelSteer[i], up) * fwd, n).normalized;
                if (wf.sqrMagnitude < 0.001f) wf = Vector3.ProjectOnPlane(fwd, n).normalized;
                Vector3 wr = Vector3.Cross(n, wf).normalized;
                float vLong = Vector3.Dot(pv, wf), vLat = Vector3.Dot(pv, wr);
                float axle = front ? 1.05f : 1f;
                if (!front && hb) axle *= 0.56f;                                   // drift: arka tutus azalir
                float tyreLimit = susp * gripK * axle * surface;

                // boyuna: surus (arka ceker gibi arkaya agirlikli dagilim) ve fren
                float drive = driveTotal * (front ? 0.2f : 0.3f);
                float brakeF = 0f;
                float bTorque = brakeIn * 4200f * 0.5f * (front ? 0.62f : 0.38f) * mk2();
                if (hb && !front) bTorque += 6200f * mk2();
                if (bTorque > 0f) brakeF = -Mathf.Sign(vLong) * Mathf.Min(bTorque / wheelR, Mathf.Abs(vLong) * mass * 0.25f / dt);
                float longF = drive + brakeF;
                // kayma orani esdegeri: talep lastigin tepe noktasini asarsa kuvvet egriye gore duser (patinaj/kilitlenme)
                float demand01 = tyreLimit > 1f ? Mathf.Abs(longF) / tyreLimit : 0f;
                if (demand01 > 1f) longF = Mathf.Sign(longF) * tyreLimit * TyreCurve(Mathf.Clamp01(0.22f + (demand01 - 1f) * 0.4f));

                // yanal: kayma acisi egrisi
                float slipAngle = Mathf.Atan2(vLat, Mathf.Abs(vLong) + 1.5f) * Mathf.Rad2Deg;
                float nLat = Mathf.Clamp01(Mathf.Abs(slipAngle) / 8.5f);
                float latF = -Mathf.Sign(vLat) * TyreCurve(nLat) * tyreLimit * nLat;
                // dusuk hizda kucuk kaymayi tam sonumle (durunca kaymasin)
                if (Mathf.Abs(vLong) < 3f) latF = Mathf.Clamp(-vLat * mass * 0.25f / dt * 0.5f, -tyreLimit, tyreLimit);

                // ortak tutus cemberi
                float comb = Mathf.Sqrt(longF * longF + latF * latF);
                if (comb > tyreLimit && comb > 0.001f) { float k = tyreLimit / comb; longF *= k; latF *= k; }
                rb.AddForceAtPosition(wf * longF + wr * latF, hit.point);
            }
            groundedWheels = g;

            // nitro (guclendirme) ve nitro sonrasi yaw dengeleme
            if (nitroTimer > 0 && alive && g > 0)
            {
                rb.AddForce(fwd * mass * 6.5f * (Mods.On(this, Mods.Mod.NitroPlus) ? 1.25f : 1f) * (vf < model.maxSpeed * 1.3f ? 1f : 0f));
                nitroStab = 0.55f;
            }
            else if (driftBoostTimer > 0 && alive && g > 0 && vf < model.maxSpeed * 1.08f) rb.AddForce(fwd * mass * 3f);
            nitroStab = Mathf.Max(0f, nitroStab - dt);
            if (nitroStab > 0f && speed > 5f)
            {
                Vector3 pl = Vector3.ProjectOnPlane(v, up);
                if (pl.sqrMagnitude > 1f)
                {
                    float yawErr = Vector3.SignedAngle(fwd, pl.normalized, up);
                    float yawRate = Vector3.Dot(rb.angularVelocity, up);
                    float stepScale = dt / 0.03333f;
                    rb.AddTorque(up * (yawErr * Mathf.Deg2Rad * 5f * stepScale - yawRate * 10f * stepScale), ForceMode.Acceleration);
                }
            }

            // drift durumu (skor): hiz > 25 km/s ve kayma acisi > 8 derece
            Vector3 plv = Vector3.ProjectOnPlane(v, up);
            float slipA = plv.sqrMagnitude > 4f ? Mathf.Abs(Vector3.SignedAngle(fwd, plv.normalized, up)) : 0f;
            slipDrift = g >= 2 && kph > 25f && slipA > 8f && slipA < 100f;

            if (g > 0) { airTime = 0; airY = 0; }
            else
            {
                airTime += dt;
                RaycastHit gh;
                airY = Physics.Raycast(rb.position + Vector3.up * 0.5f, Vector3.down, out gh, 50f, worldMask, QueryTriggerInteraction.Ignore) ? Mathf.Max(0, gh.distance - 0.5f) : 0f;
                if (alive && Time.time - lastKnockTime > 1.2f && airTime > 0.35f)
                {
                    Vector3 corr = Vector3.Cross(up, Vector3.up);
                    rb.AddTorque(corr * 6f - rb.angularVelocity * 1.2f, ForceMode.Acceleration);
                }
            }
        }

        float mk2() { return rb.mass / 1500f; }
        void EndDrift() { slipDrift = false; }

        // ---------------------------------------------------------------- CARPISMALAR
        void OnCollisionEnter(Collision col) { HandleCollision(col, true); }
        void OnCollisionStay(Collision col) { HandleCollision(col, false); }

        void HandleCollision(Collision col, bool enter)
        {
            if (wrecked || col.contactCount == 0) return;
            var cp = col.GetContact(0);
            Vector3 n = cp.normal;
            Vector3 point = cp.point;
            var other = col.collider.GetComponentInParent<Car>();
            float impact = Mathf.Abs(Vector3.Dot(col.relativeVelocity, n));
            if (other != null)
            {
                if (!enter) return;
                if (invulnTimer > 0 || other.invulnTimer > 0) return;
                if (impact > 3.5f)
                {
                    if (id < other.id)
                    {
                        FX.Sparks(point, Vector3.up + Random.insideUnitSphere, Mathf.Clamp((int)(impact * 2f), 4, 30));
                        Sfx.Play(Sfx.Crash, point, Mathf.Clamp01(impact / 18f), Random.Range(0.8f, 1.15f));
                    }
                    float dmg = impact * 0.55f * (other.rb.mass / rb.mass);
                    TakeDamage(dmg, other, point, DamageKind.Collision);
                    knockedBy = other; knockTime = Time.time;
                    if (rack != null) rack.Jolt(Mathf.Clamp01(impact / 15f));
                    if (isPlayer) Game.I.cam.Shake(Mathf.Clamp01(impact / 25f) * 0.5f);
                }
                return;
            }
            if (Mathf.Abs(n.y) < 0.6f)
            {
                // bariyer
                if (enter && impact > 5f)
                {
                    FX.Sparks(point, n + Vector3.up * 0.3f, (int)Mathf.Clamp(impact * 1.5f, 6, 40));
                    Sfx.Play(Sfx.Crash, point, Mathf.Clamp01(impact / 25f), Random.Range(0.85f, 1.1f));
                    TakeDamage(impact * 0.8f, null, point, DamageKind.Wall);
                    if (isPlayer) Game.I.cam.Shake(Mathf.Clamp01(impact / 30f) * 0.6f);
                    if (rack != null) rack.Jolt(Mathf.Clamp01(impact / 20f));
                }
                else if (!enter && Speed > 10f && Random.value < 0.35f)
                    FX.Sparks(point, -Forward + Vector3.up * 0.2f, 1);
            }
            else if (enter && impact > 6f)
            {
                // sert inis / tavan ustune dusme
                FX.Sparks(point, Vector3.up, 14);
                Sfx.Play(Sfx.Crash, point, 0.6f, 0.8f);
                if (rack != null) rack.Jolt(Mathf.Clamp01(impact / 14f) + 0.2f);
            }
        }

        // ---------------------------------------------------------------- HASAR
        public bool ShieldActive { get { return shieldTimer > 0; } }

        // true: hasar kalkan tarafindan engellendi
        public bool TakeDamage(float amount, Car source, Vector3 point, DamageKind kind)
        {
            if (wrecked) return false;
            bool weapon = kind != DamageKind.Collision && kind != DamageKind.Wall;
            if (weapon && ShieldActive)
            {
                shieldHit = 1f;
                if (rack != null) rack.Jolt(0.3f);
                Vector3 local = transform.InverseTransformPoint(point) - new Vector3(0, 0.7f, 0);
                shieldMat.SetVector("_HitDir", local.sqrMagnitude > 0.001f ? local.normalized : Vector3.forward);
                FX.Energy(point, new Color(0.3f, 0.7f, 1f), 18, 8f);
                Sfx.Play(Sfx.ShieldHit, point, 0.9f, 1f);
                if (isPlayer) Game.I.score.Blocked();
                if (isPlayer) Game.I.hud.Warn("KALKAN SALDIRIYI ENGELLEDİ", new Color(0.4f, 0.8f, 1f), 1.2f);
                return true;
            }
            if (invulnTimer > 0) return false;
            float dmg = amount * (100f / model.durability) * 0.9f;
            if (!weapon) dmg *= 0.6f;
            if (Mods.On(this, Mods.Mod.Zirh)) dmg *= 0.8f;
            health -= dmg;
            if (source != null && source != this) { lastHitBy = source; lastHitTime = Time.time; }
            if (weapon && source != null && source != this) { lastAttackedBy = source; lastAttackTime = Time.time; }
            Dent(point, Mathf.Clamp(amount / 30f, 0.15f, 1.2f));
            if (rack != null) rack.Jolt(Mathf.Clamp01(amount / 30f) + 0.1f);
            if (isPlayer)
            {
                Game.I.score.stats.damageTaken += dmg;
                if (dmg > 4f) Game.I.hud.DamageFlash(Mathf.Clamp01(dmg / 30f));
                if (dmg > 9f && health > 0) Game.I.hud.Warn("HASAR ALDIN!", new Color(1f, 0.35f, 0.25f), 1.0f);
            }
            if (weapon && source != null && source.isPlayer && source != this)
                Game.I.score.Hit(kind, this);
            if (health <= 0)
            {
                Car killer = source != null ? source : (Time.time - lastHitTime < 3f ? lastHitBy : null);
                Wreck(killer);
            }
            return false;
        }

        // savrulma / itme
        public void Knock(Vector3 impulse, float spin, float lift, float spinTime, Car source)
        {
            if (wrecked || rb == null) return;
            lastKnockTime = Time.time;
            rb.AddForce(impulse + Vector3.up * lift, ForceMode.VelocityChange);
            if (spinTime > 0)
            {
                spinTimer = Mathf.Max(spinTimer, spinTime);
                rb.AddTorque(Vector3.up * spin, ForceMode.VelocityChange);
                drifting = false; EndDrift();
            }
            if (lift > 0)
            {
                // takla / yuvarlanma: rastgele eksenler etrafinda donme
                float k = Mathf.Clamp01(lift / 8f);
                Vector3 axis = transform.forward * (Random.value < 0.5f ? -1 : 1) * Random.Range(4f, 7f)
                             + transform.right * (Random.value < 0.35f ? Random.Range(-5f, 5f) : 0f);
                rb.AddTorque(axis * k, ForceMode.VelocityChange);
            }
            if (rack != null) rack.Jolt(Mathf.Clamp01(impulse.magnitude / 15f + spinTime * 0.4f + lift * 0.05f));
            if (source != null && source != this) { knockedBy = source; knockTime = Time.time; }
        }

        public void Wreck(Car killer)
        {
            if (wrecked) return;
            wrecked = true;
            wrecks++;
            health = 0;
            respawnTimer = 2.4f;
            drifting = false; EndDrift();
            nitroTimer = 0; shieldTimer = 0;
            lastKnockTime = Time.time;
            if (rb != null)
            {
                rb.AddForce(Vector3.up * 9f + Random.insideUnitSphere * 2f, ForceMode.VelocityChange);
                rb.AddTorque(transform.forward * Random.Range(-7f, 7f) + transform.right * Random.Range(-4f, 4f) + Vector3.up * Random.Range(-3f, 3f), ForceMode.VelocityChange);
            }
            if (rack != null) rack.Jolt(1f);
            FX.Explosion(WorldPos + Vector3.up * 0.6f, 1.6f);
            Sfx.Play(Sfx.Explosion, pos, 1f, 0.9f);
            parts.paint.SetColor("_Color", Color.Lerp(baseColor, new Color(0.05f, 0.05f, 0.05f), 0.85f));
            if (killer != null && killer.isPlayer && killer != this) Game.I.score.Takedown(this);
            if (isPlayer)
            {
                Game.I.score.PlayerWrecked();
                Game.I.hud.Warn("ARAÇ İMHA OLDU!", new Color(1f, 0.3f, 0.2f), 2f);
            }
            else if (killer != null && !killer.isPlayer)
                Game.I.hud.Feed(killer.driverName + "  >  " + driverName, new Color(1f, 0.6f, 0.3f));
        }

        void Respawn()
        {
            var tr = Game.I.track;
            int i = tr.Wrap(idx - 3);
            float lat = Mathf.Clamp(tr.Lateral(pos, idx), -7f, 7f);
            Teleport(tr.P[i] + tr.R[i] * lat + Vector3.up * 0.3f, Quaternion.LookRotation(tr.F[i], Vector3.up), tr.F[i] * 18f);
            spinTimer = 0;
            idx = i;
            wrecked = false;
            health = maxHealth;
            invulnTimer = 2f;
            gameObject.layer = GhostLayer;
            RestoreMesh(true);
            parts.paint.SetColor("_Color", baseColor);
            for (int k = 0; k < 2; k++) trails[k].Clear();
        }

        public void Repair(float frac)
        {
            health = Mathf.Min(maxHealth, health + maxHealth * frac);
            repairGlow = 1.6f;
        }

        void Dent(Vector3 worldPoint, float strength)
        {
            Vector3 local = parts.body.InverseTransformPoint(worldPoint);
            Vector3 c = new Vector3(0, parts.height * 0.5f, 0);
            local = c + Vector3.ClampMagnitude(local - c, 2.6f);
            bool any = false;
            for (int i = 0; i < curVerts.Length; i++)
            {
                float d = Vector3.Distance(curVerts[i], local);
                if (d > 1.2f) continue;
                float k = 1f - d / 1.2f;
                Vector3 dir = (c - curVerts[i]).normalized;
                Vector3 nv = curVerts[i] + dir * k * k * strength * 0.16f + Random.insideUnitSphere * 0.02f * k;
                Vector3 off = Vector3.ClampMagnitude(nv - baseVerts[i], 0.3f);
                curVerts[i] = baseVerts[i] + off;
                any = true;
            }
            if (any) meshDirty = true;
        }

        void RestoreMesh(bool instant)
        {
            for (int i = 0; i < curVerts.Length; i++)
                curVerts[i] = instant ? baseVerts[i] : Vector3.Lerp(curVerts[i], baseVerts[i], 0.12f);
            meshDirty = true;
        }

        // ---------------------------------------------------------------- GORSEL
        public void UpdateVisuals(float dt)
        {
            float vf = ForwardSpeed;
            float accel = (vf - prevVf) / Mathf.Max(dt, 0.001f);
            prevVf = vf;
            float lateralAcc = yawRate * vf;
            bodyRoll = Mathf.Lerp(bodyRoll, Mathf.Clamp(-lateralAcc * 0.25f, -4f, 4f), 1f - Mathf.Exp(-6f * dt));
            bodyPitch = Mathf.Lerp(bodyPitch, Mathf.Clamp(-accel * 0.12f, -2.5f, 2.5f), 1f - Mathf.Exp(-6f * dt));
            steerVis = Mathf.Lerp(steerVis, HasControl ? steer : 0, 1f - Mathf.Exp(-12f * dt));
            SyncTransform();

            // tekerlekler
            float spin = vf / Mathf.Max(0.2f, wheelR) * Mathf.Rad2Deg * dt;
            for (int i = 0; i < 4; i++)
            {
                parts.wheels[i].Rotate(spin, 0, 0, Space.Self);
                if (i < 2) parts.wheelPivots[i].localRotation = Quaternion.Euler(0, steerAngle, 0);
            }

            // fren lambasi
            bool braking = (throttle < -0.1f && vf > 1f) || handbrake;
            float tailI = braking ? 5.5f : 1.5f;
            parts.tail.SetColor("_EmissionColor", new Color(tailI, tailI * 0.04f, tailI * 0.07f));

            bool trail = Speed > 24f && !wrecked;
            for (int i = 0; i < 2; i++) trails[i].emitting = trail;

            // kalkan
            bool sh = shieldTimer > 0;
            if (shieldGo.activeSelf != sh) shieldGo.SetActive(sh);
            if (sh)
            {
                float fade = Mathf.Clamp01(shieldTimer / 1f);
                float blink = shieldTimer < 1.5f ? (Mathf.Sin(Time.time * 30f) * 0.3f + 0.7f) : 1f;
                shieldMat.SetColor("_Color", new Color(0.25f, 0.65f, 1f, 0.9f * fade * blink));
                shieldMat.SetFloat("_Hit", Mathf.Max(0, shieldHit));
            }

            // nitro alevleri
            if (nitroTimer > 0)
            {
                for (int i = 0; i < 2; i++) FX.NitroFlame(parts.exhaust[i].position, -Forward, vel);
            }
            else if (driftBoostTimer > 0)
            {
                for (int i = 0; i < 2; i++) FX.NitroFlame(parts.exhaust[i].position, -Forward, vel, 0.5f);
            }

            // drift dumani
            if ((drifting || (handbrake && Speed > 8f)) && groundedWheels > 0 && !wrecked)
            {
                for (int i = 2; i < 4; i++) FX.TireSmoke(parts.wheelPivots[i].position - Vector3.up * 0.3f, vel);
                if (isPlayer) Game.I.score.stats.driftTime += dt;
            }
            else if (offroad && Speed > 12f && Random.value < 0.5f)
                FX.Dust(pos - Forward * 1.8f, vel);

            // hasar dumani / ates
            smokeTick -= dt;
            if (smokeTick <= 0 && !wrecked)
            {
                smokeTick = 0.07f;
                Vector3 hood = transform.TransformPoint(new Vector3(0, parts.height * 0.7f, parts.length * 0.3f));
                if (Health01 < 0.5f) FX.Smoke(hood, vel * 0.3f, Mathf.Lerp(1.6f, 0.6f, Health01 * 2f));
                if (Health01 < 0.25f) FX.Fire(hood, vel * 0.5f);
            }
            if (wrecked && Random.value < 0.6f) FX.Fire(transform.TransformPoint(0, parts.height * 0.6f, 0), Vector3.zero);

            // onarim
            if (repairGlow > 0)
            {
                repairGlow -= dt;
                RestoreMesh(false);
                if (Random.value < 0.7f) FX.Repair(transform.position + Vector3.up * 0.6f);
                float k = Mathf.Clamp01(repairGlow);
                parts.paint.SetColor("_EmissionColor", new Color(0.1f, 1.2f, 0.3f) * k * 0.6f);
                if (repairGlow <= 0) parts.paint.SetColor("_EmissionColor", Color.black);
            }

            if (!wrecked)
            {
                float d = 1f - Health01;
                parts.paint.SetColor("_Color", Color.Lerp(baseColor, new Color(0.12f, 0.1f, 0.09f), d * 0.55f));
            }

            // korunma suresi yanip sonme
            bool visible = invulnTimer <= 0 || (Mathf.FloorToInt(Time.time * 14f) % 2 == 0);
            if (parts.body.gameObject.activeSelf != visible) parts.body.gameObject.SetActive(visible);

            if (meshDirty)
            {
                bodyMesh.vertices = curVerts;
                bodyMesh.RecalculateNormals();
                meshDirty = false;
            }

            if (headLight != null) headLight.enabled = !wrecked;
            if (rack != null) rack.Tick(dt);
        }

        void SyncTransform()
        {
            // konum/yon fizik govdesinden gelir; burada sadece gorsel govde yatmasi
            if (parts != null)
                parts.body.localRotation = Quaternion.Euler(bodyPitch, 0, bodyRoll);
        }

        // ---------------------------------------------------------------- GUCLENDIRME
        public bool GiveItem(PowerType t)
        {
            if (items.Count >= 3) return false;
            items.Add(t);
            if (items.Count == 1) slot = 0;
            if (OnItemGained != null) OnItemGained(items.Count - 1, t);
            return true;
        }

        public void CycleSlot()
        {
            if (items.Count > 1) slot = (slot + 1) % items.Count;
        }

        public bool UseItem(bool rear)
        {
            if (items.Count == 0 || wrecked) return false;
            slot = Mathf.Clamp(slot, 0, items.Count - 1);
            var t = items[slot];
            if (OnItemUsed != null) OnItemUsed(slot, t);
            items.RemoveAt(slot);
            if (slot >= items.Count) slot = Mathf.Max(0, items.Count - 1);
            Game.I.combat.Use(this, t, rear);
            return true;
        }

        public int IndexOf(PowerType t) { return items.IndexOf(t); }

        public bool UseType(PowerType t, bool rear)
        {
            int i = items.IndexOf(t);
            if (i < 0) return false;
            slot = i;
            return UseItem(rear);
        }
    }
}
