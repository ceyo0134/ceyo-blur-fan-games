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
        float suspRest, wheelR, springK, damperC, preload, gripK, steerDeg;
        float steerIn, rearK = 1f, driftAng, dExit, dSwitch, dIn;
        int dDir;
        bool arcadeDrift;
        float airTime, upsideTimer, jamTimer, stuckT; Vector3 stuckRef;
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
        public readonly List<int> charges = new List<int>();   // yuva basina kalan atis (Simsek 3: her basista bir tane)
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
        public float GripAcc { get { return 9.81f * gripK; } }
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

            rb.centerOfMass = new Vector3(0, Mathf.Min(0.45f, bottom * 0.9f), 0);
            rb.angularDrag = 0.5f;
            // Ceyo City (Kirvana) suspansiyonu: on yuklu yay + sonumleyici
            suspRest = 0.22f;
            for (int i = 0; i < 4; i++)
            {
                Vector3 c = parts.wheelLocal[i];
                attach[i] = new Vector3(c.x, c.y + suspRest, c.z);
            }
            springK = rb.mass * 32f;
            damperC = 2f * Mathf.Sqrt(springK * rb.mass * 0.25f) * 0.38f;
            preload = rb.mass * 9.81f * 0.25f;
            // arac ozellikleri -> Ceyo City birimleri (her aracin hissi farkli)
            gripK = Mathf.Lerp(1.8f, 2.25f, Mathf.InverseLerp(6.2f, 9.2f, model.grip));
            steerDeg = Mathf.Lerp(30f, 38f, Mathf.InverseLerp(1.85f, 2.4f, model.steer));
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
            if (Game.I == null || Game.I.adminSpeed == 0) Time.fixedDeltaTime = 1f / 60f;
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
            for (int i = 0; i < 4; i++) prevComp[i] = suspRest;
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
            bool nowDrift = control && Mathf.Abs(vf) > 12f && (isPlayer ? (slip > 8f || (handbrake && slip > 4f)) : (handbrake && slip > 4f));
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
            // Blur gibi: devrilince / bariyere sikisip kalinca cok gecikmeden piste geri koy
            bool flipped = transform.up.y < 0.5f;
            if (flipped && Speed < 15f) upsideTimer += dt; else upsideTimer = 0;
            if (upsideTimer > 0.6f) { upsideTimer = 0; jamTimer = 0; ResetOnTrack(Mathf.Clamp(lat, -8f, 8f), 14f); }
            // gaz basili ama ilerleyemiyor (bariyer / duvar / cisim): kisa sure sonra piste al
            if (!wrecked && throttle > 0.3f && Speed < 3.5f && Game.I.state == Game.State.Race) jamTimer += dt; else jamTimer = Mathf.Max(0f, jamTimer - dt * 2f);
            if (jamTimer > 1.1f) { jamTimer = 0; ResetOnTrack(Mathf.Clamp(lat, -8f, 8f), 14f); }
            // yerinde sayma: duvara yapisip surunerek / titreyerek ilerleyemiyorsa (hizi olsa bile) piste al
            if (wrecked || Game.I.state != Game.State.Race || (p - stuckRef).sqrMagnitude > 16f) { stuckRef = p; stuckT = 0; }
            else
            {
                stuckT += dt;
                if (stuckT > Tune.V(Tune.StuckT) && (throttle > 0.3f || flipped)) { stuckT = 0; stuckRef = p; ResetOnTrack(Mathf.Clamp(lat, -8f, 8f), 14f); }
                else if (stuckT > 3.5f) { stuckT = 0; stuckRef = p; ResetOnTrack(Mathf.Clamp(lat, -8f, 8f), 14f); }
            }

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
            FX.Energy(transform.position + Vector3.up * 0.6f, new Color(0.4f, 0.85f, 1f), 22, 9f);   // isinlanma izi
            FX.Energy(p + Vector3.up * 0.6f, new Color(0.4f, 0.85f, 1f), 22, 9f);
            Teleport(p, Quaternion.LookRotation(tr.F[i], Vector3.up), tr.F[i] * speed);
            idx = i;
            invulnTimer = Mathf.Max(invulnTimer, 1.2f);
            gameObject.layer = GhostLayer;
            for (int k = 0; k < 2; k++) trails[k].Clear();
        }

        // ---------------------------------------------------------------- FIZIK ADIMI
        // Ceyo City (Kirvana) arac fizigi: on yuklu suspansiyon, kayma acisina gore dusen tutus,
        // denge kontrolu, anti-roll ve NFS tarzi arcade drift (sadece EL FRENI + direksiyonla girer).
        void FixedUpdate()
        {
            if (rb == null || parts == null) return;
            float dt = Time.fixedDeltaTime;
            Transform t = transform;
            Vector3 up = t.up, fwd = t.forward;
            Vector3 v = rb.GetPointVelocity(rb.worldCenterOfMass);
            float vf = Vector3.Dot(v, fwd);
            float speedAbs = Mathf.Abs(vf);
            float mass = rb.mass;

            bool alive = !wrecked;
            bool active = raceActiveNow && alive;
            float th = active ? throttle : 0f;
            float hbIn = active && handbrake ? 1f : 0f;
            bool spinning = spinTimer > 0;
            // yuksek hizda yere basma: 25 m/s'den sonra tutus artar (aero), 65 m/s'de tam
            float stab = Mathf.Clamp01((speedAbs - 25f) / 40f);
            float aeroK = Tune.V(Tune.AeroGrip);

            // azami hiz ve ivme (guclendirmeler dahil)
            float maxS = model.maxSpeed;
            if (offroad) maxS *= Tune.V(Tune.GrassSlow);   // Blur: cimde yavaslamaz
            if (slowTimer > 0) maxS *= 0.45f;
            if (nitroTimer > 0) maxS *= 1f + (Mods.On(this, Mods.Mod.NitroPlus) ? 0.7f : 0.55f) * Mathf.Clamp01(nitroTimer / 1.6f);   // firlatma sonrasi hiz yavasca normale doner
            else if (driftBoostTimer > 0) maxS *= 1.06f;
            if (Health01 < 0.3f) maxS *= 0.94f;
            float accel = model.accel * 0.82f * (nitroTimer > 0 ? 1.15f : (driftBoostTimer > 0 ? 1.35f : 1f));

            // direksiyon: hiz arttikca aci azalir; oyuncu girdisi yumusatilir
            // pist icin: yuksek hizda da viraj alinabilsin (sehir oyununa gore daha az azalir)
            // 33 m/s'ye kadar eskisi gibi; daha yuksek hizda direksiyon cok azalmasin (hizliyken de donebilsin)
            float uS = speedAbs / 33f;
            float maxSteer = Mathf.Max(8f, steerDeg / (uS < 1f ? 1f + uS * uS : 2f + (uS - 1f) * 0.9f));
            if (!isPlayer) maxSteer = Mathf.Lerp(steerDeg, steerDeg * 0.3f, Mathf.Clamp01(speedAbs / 50f));
            float want = alive ? Mathf.Clamp(steer, -1f, 1f) : 0f;
            if (isPlayer)
            {
                float rate = Mathf.Lerp(5f, 2.6f, Mathf.Clamp01(speedAbs / 30f));
                steerIn = Mathf.MoveTowards(steerIn, want, dt * (Mathf.Abs(want) < Mathf.Abs(steerIn) || want * steerIn < 0f ? 7f : rate));
            }
            else steerIn = want;

            // govde kayma acisi
            float beta = 0f;
            if (vf > 3f)
            {
                Vector3 fv0 = Vector3.ProjectOnPlane(v, up);
                if (fv0.sqrMagnitude > 9f) beta = Vector3.SignedAngle(fwd, fv0, up);
            }
            float ab = Mathf.Abs(beta);
            float steerTarget = steerIn * maxSteer;
            if (isPlayer && ab > 6f)
            {
                float w = Mathf.SmoothStep(0f, 1f, (ab - 6f) / 20f) * (0.45f + 0.25f * stab);   // hafif kendiliginden kontra (direksiyon donus momenti)
                steerTarget = Mathf.Lerp(steerTarget, Mathf.Clamp(beta, -maxSteer, maxSteer), w);
            }
            if (arcadeDrift) EndDrift();   // eski 50 derecelik arcade drift kaldirildi
            steerAngle = Mathf.MoveTowards(steerAngle, steerTarget, 150f * dt);
            if (isPlayer)
            {
                // el freni: arka tutus duser -> kontrollu kayma; birakinca hizla geri gelir
                float rt = (hbIn > 0.5f && speedAbs > 12f) ? 0.6f : 1f;
                rearK = Mathf.MoveTowards(rearK, rt, dt * (rt < rearK ? 4f : 4f));
            }
            else rearK = 1f;

            // motor
            float engine = 0f, brake = 0f;
            if (alive)
            {
                if (th > 0.01f)
                {
                    if (vf < -1f) brake = th;
                    else
                    {
                        float ratio = Mathf.Clamp01(vf / maxS);
                        engine = accel * mass * th * (1f - ratio * ratio);
                        if (vf > maxS + 0.5f) engine = -mass * Mathf.Min((vf - maxS) * 2f, 12f);
                    }
                }
                else if (th < -0.01f)
                {
                    if (vf > 0.8f) brake = -th;
                    else engine = vf > -15f ? accel * mass * 0.55f * th : 0f;
                }
            }
            if (!raceActiveNow && alive) { brake = 1f; engine = 0f; }   // geri sayimda dur

            int g = 0;
            float tireMul = 1f;
            if (offroad) tireMul *= 0.9f;
            if (spinning) tireMul *= 0.2f;
            if (!alive) tireMul *= 0.5f;
            for (int i = 0; i < 4; i++)
            {
                bool front = i < 2;
                Vector3 anchor = t.TransformPoint(attach[i]);
                float maxLen = suspRest + wheelR + 0.14f;
                RaycastHit hit;
                if (!Physics.Raycast(anchor, -up, out hit, maxLen, worldMask, QueryTriggerInteraction.Ignore))
                {
                    prevComp[i] = Mathf.MoveTowards(prevComp[i], suspRest + 0.12f, dt * 2f);
                    parts.wheelPivots[i].localPosition = parts.wheelLocal[i] + Vector3.up * (suspRest - prevComp[i]);
                    continue;
                }
                g++;
                float sl = hit.distance - wheelR;
                prevComp[i] = sl;
                float vUp = Vector3.Dot(rb.GetPointVelocity(anchor), up);
                float load = preload + springK * (suspRest - sl) - damperC * vUp;
                load = Mathf.Clamp(load, 0f, mass * 9.81f * 2.2f);
                rb.AddForceAtPosition(up * load, anchor);
                parts.wheelPivots[i].localPosition = parts.wheelLocal[i] + Vector3.up * (suspRest - sl);

                Quaternion sr = Quaternion.AngleAxis(front ? steerAngle : 0f, up);
                Vector3 wf = Vector3.ProjectOnPlane(sr * fwd, hit.normal).normalized;
                Vector3 wr = Vector3.ProjectOnPlane(sr * t.right, hit.normal).normalized;
                Vector3 cv = rb.GetPointVelocity(hit.point);
                float vLat = Vector3.Dot(cv, wr), vLong = Vector3.Dot(cv, wf);
                float grip = gripK * tireMul * (front ? 1f : (isPlayer ? rearK : (hbIn > 0.5f ? 0.38f : 1f)));
                grip *= 1f + stab * aeroK;                  // hizlandikca yere daha cok yapisir (gercek arabada oldugu gibi kaymaz)
                if (!front) grip *= 1f + stab * 0.1f;      // arka biraz daha tutar: hizlida savrulma yerine dengeli gider
                // gercek lastik: yanal kuvvet kayma acisindan gelir (Pacejka 'sihirli formul' benzeri).
                // ~7 derecede en yuksek tutus, daha fazla kayinca tutus %75'e duser -> araba rayda degil, lastikte gider
                float slipDeg = Mathf.Atan2(vLat, Mathf.Max(Mathf.Abs(vLong), 5f)) * Mathf.Rad2Deg;
                float curve = Mathf.Sin(1.3f * Mathf.Atan(0.235f * slipDeg));   // tepe ~11 derece; sonrasi %89'a duser (eskiden %76): daha affedici
                float fLat = -curve * load * grip;
                // cok dusuk hizda (park, kalkis) titremesin diye yumusak sonumleme
                float lowK = Mathf.Clamp01((Mathf.Abs(vLong) - 2f) / 4f);
                fLat = Mathf.Lerp(-vLat * mass * 0.25f * 12f, fLat, lowK);
                float fLong = engine * 0.25f;   // dort ceker gibi esit dagilim (yaris ayari)
                float brk = brake;
                if (!front && hbIn > 0.5f) brk = Mathf.Max(brk, 0.8f);
                if (brk > 0f)
                {
                    float bf = 13f * mass * 0.25f * brk;
                    fLong -= Mathf.Sign(vLong) * Mathf.Min(bf, Mathf.Abs(vLong) * mass * 0.25f / dt);
                }
                fLong -= vLong * mass * 0.006f;
                if (arcadeDrift) { fLat *= 0.1f; fLong = 0f; }
                float maxF = load * grip;   // surtunme dairesi: gaz/fren ve viraj ayni tutusu paylasir
                Vector2 f = new Vector2(fLat, fLong);
                if (f.sqrMagnitude > maxF * maxF) f = f.normalized * maxF;
                rb.AddForceAtPosition(wr * f.x, hit.point + up * 0.3f);
                rb.AddForceAtPosition(wf * f.y, hit.point + up * 0.05f);
            }
            groundedWheels = g;

            if (arcadeDrift) DriftTick(dt, g, th, brake);
            else if (isPlayer && alive && !spinning && g >= 3 && hbIn < 0.5f && speedAbs > 8f && ab > 8f)
            {
                // denge kontrolu: istemeden kaymayi sonumle (duz gidebilsin)
                float yaw = Vector3.Dot(rb.angularVelocity, up);
                float k2 = Mathf.SmoothStep(0f, 1f, (ab - 8f) / 14f);
                if (yaw * -Mathf.Sign(beta) > 0f) rb.AddTorque(-up * yaw * mass * (0.6f + 1.0f * stab) * k2);
            }
            // el freni kaymasi: sadece asiri donmeyi sinirla (kendi etrafinda donmesin); gerisi lastik fizigi
            if (isPlayer && alive && !spinning && g >= 3 && hbIn > 0.5f && speedAbs > 12f)
            {
                float yawNow = Vector3.Dot(rb.angularVelocity, up);
                if (Mathf.Abs(yawNow) > 2.3f) rb.AddTorque(-up * (yawNow - Mathf.Sign(yawNow) * 2.3f) * 4f, ForceMode.Acceleration);
            }
            // nitro: gaza basmasan da duz ileri itis, yana kayma ve donme bastirilir
            if (nitroTimer > 0 && alive && g >= 2 && vf > -1f)
            {
                float nk = Mods.On(this, Mods.Mod.NitroPlus) ? 1.2f : 1f;
                float yawN = Vector3.Dot(rb.angularVelocity, up);
                float lim = 1.8f;
                if (Mathf.Abs(yawN) > lim) rb.AddTorque(-up * (yawN - Mathf.Sign(yawN) * lim) * 6f, ForceMode.Acceleration);
            }
            if (g >= 2 && !spinning && alive && ab > 35f)
            {
                float yaw = Vector3.Dot(rb.angularVelocity, up);
                rb.AddTorque(-up * yaw * mass * Mathf.SmoothStep(0f, 1f, (ab - 35f) / 35f));
            }
            if (g > 0)
            {
                airTime = 0; airY = 0;
                rb.AddForce(-up * speedAbs * mass * 0.03f);           // yere basma
                // anti-roll
                float roll = Vector3.Dot(rb.angularVelocity, fwd);
                rb.AddTorque(-fwd * roll * mass * 0.45f);
            }
            else
            {
                airTime += dt;
                // Blur: havada yere bastirir (rampadan sonra suzulmez), inisi hizlandirir
                if (airTime > 0.12f && alive) rb.AddForce(Vector3.down * 9.81f * mass * Tune.V(Tune.AirGravity));
                RaycastHit gh;
                airY = Physics.Raycast(rb.position + Vector3.up * 0.5f, Vector3.down, out gh, 50f, worldMask, QueryTriggerInteraction.Ignore) ? Mathf.Max(0, gh.distance - 0.5f) : 0f;
                if (alive && Time.time - lastKnockTime > 1.2f && airTime > 0.35f)
                {
                    Vector3 corr = Vector3.Cross(up, Vector3.up);
                    rb.AddTorque(corr * 6f - rb.angularVelocity * 1.2f, ForceMode.Acceleration);
                }
            }
            // hava direnci
            rb.AddForce(-v * v.magnitude * mass * 0.00025f);
        }

        // ---------------------------------------------------------------- ARCADE DRIFT (Ceyo City)
        void DriftEnter(float vf, float beta)
        {
            if (arcadeDrift) return;
            float st = Mathf.Clamp(steer, -1f, 1f);
            if (vf < 13f || groundedWheels < 3 || Mathf.Abs(st) < 0.3f || !handbrake) return;
            arcadeDrift = true;
            dDir = st > 0f ? 1 : -1;
            dExit = 0f; dSwitch = 0f; dIn = 0f;
            driftAng = Mathf.Clamp(Mathf.Abs(beta), 3f, 15f);
        }

        void EndDrift()
        {
            if (!arcadeDrift) return;
            arcadeDrift = false;
            rearK = 0.85f;
        }

        void DriftTick(float dt, int g, float th, float brake)
        {
            Vector3 v = rb.GetPointVelocity(rb.worldCenterOfMass);
            Vector3 vfl = new Vector3(v.x, 0f, v.z);
            float s = vfl.magnitude;
            if (s < 10f || airTime > 0.6f || wrecked) { EndDrift(); return; }
            dIn += dt;
            if (g < 2) return;
            float st = Mathf.Clamp(steer, -1f, 1f);
            Vector3 vd = vfl / s;
            float same = st * dDir;
            if (same < -0.5f) { dSwitch += dt; if (dSwitch > 0.18f) { dDir = -dDir; dSwitch = 0f; same = -same; } }
            else dSwitch = 0f;
            float tgt;
            if (Mathf.Abs(st) < 0.15f) { dExit += dt; tgt = 10f; }
            else { dExit = 0f; tgt = Mathf.Lerp(20f, 40f, Mathf.Clamp01(same)); }
            if (brake > 0.4f) tgt = Mathf.Min(tgt + 8f, 48f);
            driftAng = Mathf.MoveTowards(driftAng, tgt, dt * Mathf.Lerp(28f, 55f, Mathf.Clamp01(dIn / 0.8f)));
            float turn = (Mathf.Abs(st) < 0.15f ? 0.15f : 0.38f + 0.55f * Mathf.Clamp01(same)) * Mathf.Clamp(s / 25f, 0.55f, 1.1f);
            vd = Quaternion.AngleAxis(dDir * turn * Mathf.Rad2Deg * dt, Vector3.up) * vd;
            float acc = th > 0.1f ? model.accel * 0.5f * th * Mathf.Max(0f, 1f - s / Mathf.Max(10f, model.maxSpeed)) : -1.5f;
            if (nitroTimer > 0) acc += model.accel * 0.45f;
            acc -= s * 0.02f * (driftAng / 50f);
            if (brake > 0.4f) acc -= 6f;
            s = Mathf.Max(0f, s + acc * dt);
            Vector3 newV = vd * s + Vector3.up * v.y;
            rb.AddForce(newV - v, ForceMode.VelocityChange);
            Vector3 wantDir = Quaternion.AngleAxis(dDir * driftAng, Vector3.up) * vd;
            Vector3 ff = transform.forward; ff.y = 0f;
            if (ff.sqrMagnitude < 0.01f) { EndDrift(); return; }
            ff.Normalize();
            float err = Vector3.SignedAngle(ff, wantDir, Vector3.up);
            float yawRate = dDir * turn + Mathf.Clamp(err * 0.07f, -2f, 2f);
            Vector3 av = rb.angularVelocity; av.y = yawRate; rb.angularVelocity = av;
            if (dExit > 0.25f && Mathf.Abs(err) < 10f && driftAng < 14f) EndDrift();
            if (!handbrake && Mathf.Abs(st) < 0.15f && dExit > 0.6f) EndDrift();   // birakinca kesin biter
        }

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
            if (enter && arcadeDrift && impact > 2.5f && Mathf.Abs(n.y) < 0.65f) EndDrift();   // duvara/arabaya carpinca drift biter
            if (other != null)
            {
                if (!enter) return;
                // ustune inis (Blur): ustteki zipla(ma)z, alttaki arac yere bastirilir (kisa yavaslama + hafif hasar)
                float dy = transform.position.y - other.transform.position.y;
                if (dy > 0.55f && rb.velocity.y < -1.5f)
                {
                    Vector3 vv0 = rb.velocity; vv0.y = Mathf.Min(vv0.y, 0f); rb.velocity = vv0;
                    other.rb.AddForce(Vector3.down * Mathf.Clamp(-rb.velocity.y + 5f, 4f, 10f), ForceMode.VelocityChange);
                    other.slowTimer = Mathf.Max(other.slowTimer, 0.6f);
                    FX.Sparks(point, Vector3.up, 16);
                    Sfx.Play(Sfx.Crash, point, 0.6f, 0.7f);
                    other.TakeDamage(Mathf.Clamp(impact, 4f, 14f), this, point, DamageKind.Collision);
                    if (other.isPlayer) Game.I.cam.Shake(0.4f);
                    return;
                }
                if (dy < -0.55f && other.rb.velocity.y < -1.5f) return;   // ustumuze biri indi: ziplatma / ek hasar yok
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
                    // arac arasi carpismada asiri donme / firlama olmasin
                    Vector3 av2 = rb.angularVelocity;
                    av2.y = Mathf.Clamp(av2.y, -2.5f, 2.5f); av2.x = Mathf.Clamp(av2.x, -1.5f, 1.5f); av2.z = Mathf.Clamp(av2.z, -1.5f, 1.5f);
                    rb.angularVelocity = av2;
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
                // duvara takilmasin: duvara dogru hizi sil, boyunca kaydir, savrulmayi sonumle
                Vector3 nh = new Vector3(n.x, 0, n.z).normalized;
                Vector3 vv = rb.velocity;
                float into = Vector3.Dot(vv, nh);
                if (into < 0f) rb.velocity = vv - nh * into * 1.15f;
                Vector3 av = rb.angularVelocity; av.y *= 0.85f; av.x *= 0.8f; av.z *= 0.8f; rb.angularVelocity = av;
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
            if (!weapon && ShieldActive)
            {
                // kalkan varken duvara / arabaya carpmak hasar vermez (Blur gibi)
                shieldHit = Mathf.Max(shieldHit, 0.6f);
                Vector3 loc = transform.InverseTransformPoint(point) - new Vector3(0, 0.7f, 0);
                shieldMat.SetVector("_HitDir", loc.sqrMagnitude > 0.001f ? loc.normalized : Vector3.forward);
                FX.Energy(point, new Color(0.3f, 0.7f, 1f), 8, 6f);
                return true;
            }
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
            // Blur kurali: gucler araci asla patlatmaz (sadece yavaslatir / savurur / firlatir)
            if (weapon) health = Mathf.Max(health - dmg, Mathf.Min(health, maxHealth * 0.12f));
            else health -= dmg;
            if (source != null && source != this) { lastHitBy = source; lastHitTime = Time.time; }
            if (weapon && source != null && source != this) { lastAttackedBy = source; lastAttackTime = Time.time; }
            Dent(point, Mathf.Clamp(amount / 30f, 0.15f, 1.2f));
            if (rack != null) rack.Jolt(Mathf.Clamp01(amount / 30f) + 0.1f);
            if (isPlayer)
            {
                Game.I.score.stats.damageTaken += dmg;
                Game.I.demands.OnPlayerDamaged(source, weapon);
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

        // fuze: havaya kaldirip kendi ekseninde bir tam tur (360) dondurur
        public void AirRoll(float lift, Car source)
        {
            if (wrecked || rb == null) return;
            lastKnockTime = Time.time;
            rb.AddForce(Vector3.up * lift, ForceMode.VelocityChange);
            float air = 2f * lift / 9.81f;                       // havada kalma suresi
            float roll = (2f * Mathf.PI) / Mathf.Max(0.6f, air * 0.9f);
            rb.angularVelocity = transform.forward * roll * (Random.value < 0.5f ? -1f : 1f) + Vector3.up * Random.Range(-1.2f, 1.2f);
            spinTimer = Mathf.Max(spinTimer, air + 0.3f);
            drifting = false; EndDrift();
            if (rack != null) rack.Jolt(1f);
            if (source != null && source != this) { knockedBy = source; knockTime = Time.time; }
        }

        public void Wreck(Car killer)
        {
            if (wrecked) return;
            wrecked = true;
            wrecks++;
            health = 0;
            respawnTimer = Tune.V(Tune.RespawnT);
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
            FX.Energy(tr.P[i] + tr.R[i] * lat + Vector3.up * 0.8f, new Color(0.4f, 0.85f, 1f), 28, 11f);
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
        // Nitro: seni ok gibi firlatir (Blur): ani hiz darbesi + guclu itis.
        public void NitroKick()
        {
            if (rb == null || wrecked) return;
            float dv = Tune.V(Tune.NitroKick) * (Mods.On(this, Mods.Mod.NitroPlus) ? 1.25f : 1f);
            Vector3 f = transform.forward; f.y = 0; f.Normalize();
            // burnun baktigi yone firlat: yana kayma hizinin cogu silinir (drift'ten cikarir), sonra ani darbe
            Vector3 v = rb.velocity; Vector3 vh = new Vector3(v.x, 0f, v.z);
            Vector3 along = f * Mathf.Max(0f, Vector3.Dot(vh, f));
            Vector3 side = vh - along;
            vh = along + side * 0.25f;
            rb.velocity = new Vector3(vh.x, v.y, vh.z);
            rb.AddForce(f * dv, ForceMode.VelocityChange);
            if (isPlayer) { Game.I.cam.Shake(0.45f); FX.Energy(transform.position - f * 1.5f + Vector3.up * 0.5f, new Color(0.5f, 0.8f, 1f), 26, 14f); }
        }

        public bool GiveItem(PowerType t)
        {
            if (items.Count >= 3) return false;
            items.Add(t); charges.Add(t == PowerType.Bolt ? 3 : 1);
            if (items.Count == 1) slot = 0;
            if (OnItemGained != null) OnItemGained(items.Count - 1, t);
            return true;
        }

        public bool SelectSlot(int i)
        {
            if (i < 0 || i >= items.Count || i == slot) return false;
            slot = i; return true;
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
            while (charges.Count < items.Count) charges.Add(1);
            if (charges[slot] > 1)
            {   // cok atisli guc: her basista tek atis, yuva dolu kalir
                int fired = (t == PowerType.Bolt ? 3 : 1) - charges[slot];
                charges[slot]--;
                Game.I.combat.Use(this, t, rear, fired);
                return true;
            }
            int lastShot = t == PowerType.Bolt ? 2 : 0;
            if (OnItemUsed != null) OnItemUsed(slot, t);
            items.RemoveAt(slot); charges.RemoveAt(slot);
            if (slot >= items.Count) slot = Mathf.Max(0, items.Count - 1);
            Game.I.combat.Use(this, t, rear, lastShot);
            return true;
        }

        // gucu kullanmadan yuvadan at (yola birakir, etkisi yok)
        public bool DropItem()
        {
            if (items.Count == 0 || wrecked) return false;
            slot = Mathf.Clamp(slot, 0, items.Count - 1);
            var t = items[slot];
            if (OnItemUsed != null) OnItemUsed(slot, t);
            items.RemoveAt(slot); if (slot < charges.Count) charges.RemoveAt(slot);
            if (slot >= items.Count) slot = Mathf.Max(0, items.Count - 1);
            return true;
        }

        public int ChargesAt(int i) { return i >= 0 && i < charges.Count ? charges[i] : 1; }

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
