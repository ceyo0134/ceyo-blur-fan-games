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

        // fizik durumu
        public Vector3 pos;
        public float yaw;             // radyan
        public Vector3 vel;
        public float yawRate;
        public float slip;
        public bool drifting;
        public float driftTime;
        public bool offroad;
        public float airY, airVy;
        float flipAngle, flipRate;
        float flipPitch, flipPitchRate;
        public PowerRack rack;
        public event System.Action<int, PowerType> OnItemGained;
        public event System.Action<int, PowerType> OnItemUsed;
        public float spinTimer;
        float spinRate;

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

        public Vector3 Forward { get { return new Vector3(Mathf.Sin(yaw), 0, Mathf.Cos(yaw)); } }
        public Vector3 Right { get { return new Vector3(Mathf.Cos(yaw), 0, -Mathf.Sin(yaw)); } }
        public float Speed { get { return new Vector2(vel.x, vel.z).magnitude; } }
        public float ForwardSpeed { get { return Vector3.Dot(vel, Forward); } }
        public float Kmh { get { return Speed * 3.6f; } }
        public bool HasControl { get { return !wrecked && spinTimer <= 0 && airY <= 0.01f; } }
        public float Health01 { get { return Mathf.Clamp01(health / maxHealth); } }
        public Vector3 WorldPos { get { return pos + Vector3.up * airY; } }
        public PowerType? CurrentItem { get { return items.Count > 0 ? items[Mathf.Clamp(slot, 0, items.Count - 1)] : (PowerType?)null; } }

        public void Setup(int id, string name, CarModel m, Color c, bool player, Personality pers)
        {
            this.id = id; driverName = name; model = m; color = c; isPlayer = player; personality = pers;
            baseColor = c;
            maxHealth = m.durability; health = maxHealth;
            parts = CarBuilder.Build(gameObject, m, c, player, id);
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
            shieldGo.transform.localScale = new Vector3(m.width * 0.85f, 1.2f, m.length * 0.68f);
            shieldGo.SetActive(false);

            if (player) rack = PowerRack.Attach(this);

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

        public void PlaceAt(Vector3 p, float yawRad)
        {
            pos = p; yaw = yawRad; vel = Vector3.zero; yawRate = 0;
            idx = Game.I.track.NearestGlobal(p);
            SyncTransform();
            for (int i = 0; i < 2; i++) trails[i].Clear();
        }

        // ---------------------------------------------------------------- FIZIK
        public void Tick(float dt, bool raceActive)
        {
            var tr = Game.I.track;
            if (invulnTimer > 0) invulnTimer -= dt;
            if (shieldTimer > 0) { shieldTimer -= dt; }
            if (nitroTimer > 0) nitroTimer -= dt;
            if (slowTimer > 0) slowTimer -= dt;
            if (driftBoostTimer > 0) driftBoostTimer -= dt;
            if (shieldHit > 0) shieldHit -= dt * 2f;

            if (wrecked)
            {
                respawnTimer -= dt;
                vel *= Mathf.Exp(-1.2f * dt);
                pos += vel * dt;
                AirStep(dt);
                if (respawnTimer <= 0) Respawn();
                return;
            }

            float th = raceActive ? throttle : 0f;
            float st = steer;
            bool hb = raceActive && handbrake;

            Vector3 fwd = Forward, right = Right;
            float vf = Vector3.Dot(vel, fwd);
            float vl = Vector3.Dot(vel, right);
            bool control = HasControl;

            float maxS = model.maxSpeed;
            if (offroad) maxS *= 0.6f;
            if (slowTimer > 0) maxS *= 0.45f;
            if (nitroTimer > 0) maxS *= 1.32f;
            else if (driftBoostTimer > 0) maxS *= 1.1f;
            if (Health01 < 0.3f) maxS *= 0.93f;
            float acc = model.accel * (nitroTimer > 0 ? 2.1f : (driftBoostTimer > 0 ? 1.6f : 1f));

            if (control)
            {
                if (th > 0.01f)
                {
                    if (vf < maxS) vf += acc * th * (1f - 0.65f * Mathf.Clamp01(vf / maxS)) * dt;
                    if (vf < 0) vf += 18f * th * dt;
                }
                else if (th < -0.01f)
                {
                    if (vf > 0.5f) vf -= 32f * -th * dt;
                    else if (vf > -16f) vf -= model.accel * 0.7f * -th * dt;
                }
                else
                {
                    vf = Mathf.MoveTowards(vf, 0, 2.5f * dt);
                }
                if (vf > maxS) vf = Mathf.MoveTowards(vf, maxS, (slowTimer > 0 ? 40f : 14f) * dt);

                // direksiyon
                float absV = Mathf.Abs(vf);
                float lowSpeed = Mathf.Clamp01(absV / 7f);
                float hiReduce = Mathf.Lerp(1f, 0.5f, Mathf.Clamp01(absV / model.maxSpeed));
                float target = st * model.steer * lowSpeed * hiReduce * Mathf.Sign(vf == 0 ? 1 : vf);
                if (drifting) target *= 1.45f;
                if (hb) target *= 1.3f;
                yawRate = Mathf.Lerp(yawRate, target, 1f - Mathf.Exp(-9f * dt));
                if (hb) vf -= 5f * dt;
            }
            else
            {
                if (spinTimer > 0)
                {
                    spinTimer -= dt;
                    yawRate = spinRate;
                    spinRate = Mathf.MoveTowards(spinRate, 0, Mathf.Abs(spinRate) * 1.2f * dt);
                }
                else yawRate = Mathf.Lerp(yawRate, 0, 1f - Mathf.Exp(-3f * dt));
                vf = Mathf.MoveTowards(vf, 0, 6f * dt);
            }

            // surtunme
            vf -= vf * (0.045f + (offroad ? 0.55f : 0f)) * dt;

            // yanal tutus / drift
            float grip = model.grip;
            if (!control) grip = 1.2f;
            else if (hb) grip *= 0.16f;
            else if (drifting) grip *= 0.32f;
            if (offroad) grip *= 0.75f;
            float newVl = vl * Mathf.Exp(-grip * dt);
            if (control && drifting) vf += Mathf.Abs(vl - newVl) * 0.42f; // kaymayi ileri hiza cevir (arcade)
            vl = newVl;

            vel = fwd * vf + right * vl;
            yaw += yawRate * dt;
            pos += vel * dt;
            pos.y = 0;

            // drift tespiti
            slip = Mathf.Abs(vl);
            bool wantDrift = control && hb && Mathf.Abs(vf) > 12f && Mathf.Abs(st) > 0.2f;
            if (!drifting && control && (wantDrift || (slip > 6.5f && Mathf.Abs(vf) > 15f)))
            {
                drifting = true; driftTime = 0;
                if (hb) yawRate += st * 0.9f;
            }
            if (drifting)
            {
                driftTime += dt;
                if (!control || slip < 2.0f || Mathf.Abs(vf) < 8f)
                {
                    drifting = false;
                    if (control && driftTime > 0.7f)
                    {
                        driftBoostTimer = Mathf.Min(1.4f, driftTime * 0.35f);
                        if (isPlayer) Game.I.score.Drift(driftTime);
                    }
                }
            }

            AirStep(dt);

            // pist sinirlari
            idx = tr.Nearest(pos, idx);
            float lat = tr.Lateral(pos, idx);
            offroad = Mathf.Abs(lat) > Track.OffroadDist;
            float limit = Track.WallDist - 0.3f - model.width * 0.5f;
            if (Mathf.Abs(lat) > limit)
            {
                float s = Mathf.Sign(lat);
                Vector3 n = tr.R[idx] * s;
                pos -= n * (Mathf.Abs(lat) - limit);
                float vn = Vector3.Dot(vel, n);
                if (vn > 0)
                {
                    vel -= n * vn * 1.3f;
                    vel *= Mathf.Lerp(1f, 0.82f, Mathf.Clamp01(vn / 30f));
                    yawRate *= 0.5f;
                    if (vn > 5f)
                    {
                        Vector3 hp = pos + n * model.width * 0.5f + Vector3.up * 0.5f;
                        FX.Sparks(hp, -n + Vector3.up * 0.3f, (int)Mathf.Clamp(vn * 1.5f, 6, 40));
                        Sfx.Play(Sfx.Crash, hp, Mathf.Clamp01(vn / 25f), Random.Range(0.85f, 1.1f));
                        TakeDamage(vn * 0.8f, null, hp, DamageKind.Wall);
                        if (isPlayer) Game.I.cam.Shake(Mathf.Clamp01(vn / 30f) * 0.6f);
                    }
                }
                if (Speed > 10f && Random.value < 0.4f) FX.Sparks(pos + n * model.width * 0.5f + Vector3.up * 0.3f, -Forward + Vector3.up * 0.2f, 1);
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

        void AirStep(float dt)
        {
            if (airY > 0 || airVy > 0)
            {
                airVy -= 28f * dt;
                airY += airVy * dt;
                flipAngle += flipRate * dt;
                flipPitch += flipPitchRate * dt;
                if (airY <= 0)
                {
                    airY = 0;
                    if (airVy < -6f)
                    {
                        FX.Sparks(pos + Vector3.up * 0.2f, Vector3.up, 14);
                        Sfx.Play(Sfx.Crash, pos, 0.6f, 0.8f);
                    }
                    if (rack != null) rack.Jolt(Mathf.Clamp01(-airVy / 14f) + 0.2f);
                    airVy = 0;
                    flipRate = 0; flipPitchRate = 0;
                }
            }
            else
            {
                // yerde: takla acisini en yakin tam tura (ters donmeden) yumusakca tamamla
                flipAngle = Mathf.MoveTowards(flipAngle, Mathf.Round(flipAngle / 360f) * 360f, 900f * dt);
                flipPitch = Mathf.MoveTowards(flipPitch, Mathf.Round(flipPitch / 360f) * 360f, 900f * dt);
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
            if (wrecked) return;
            vel += impulse;
            if (spinTime > 0)
            {
                spinTimer = Mathf.Max(spinTimer, spinTime);
                spinRate = spin;
                drifting = false;
            }
            if (lift > 0)
            {
                airVy = Mathf.Max(airVy, lift);
                if (airY <= 0) airY = 0.01f;
                flipRate = (Random.value < 0.5f ? -1 : 1) * Random.Range(260f, 420f) * Mathf.Clamp01(lift / 8f);
                if (Random.value < 0.35f) flipPitchRate = (Random.value < 0.5f ? -1 : 1) * Random.Range(200f, 360f) * Mathf.Clamp01(lift / 8f);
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
            drifting = false;
            nitroTimer = 0; shieldTimer = 0;
            airVy = 11f; airY = 0.01f;
            flipRate = Random.Range(300f, 500f) * (Random.value < 0.5f ? -1 : 1);
            flipPitchRate = Random.Range(-260f, 260f);
            if (rack != null) rack.Jolt(1f);
            spinRate = Random.Range(-6f, 6f);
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
            pos = tr.P[i] + tr.R[i] * lat;
            yaw = Mathf.Atan2(tr.F[i].x, tr.F[i].z);
            vel = tr.F[i] * 18f;
            yawRate = 0; spinTimer = 0; airY = 0; airVy = 0; flipAngle = 0; flipRate = 0; flipPitch = 0; flipPitchRate = 0;
            idx = i;
            wrecked = false;
            health = maxHealth;
            invulnTimer = 2f;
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
            Vector3 c = new Vector3(0, 0.55f, 0);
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
            float spin = vf / 0.36f * Mathf.Rad2Deg * dt;
            for (int i = 0; i < 4; i++)
            {
                parts.wheels[i].Rotate(spin, 0, 0, Space.Self);
                if (i < 2) parts.wheelPivots[i].localRotation = Quaternion.Euler(0, steerVis * 26f, 0);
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
            if ((drifting || (handbrake && Speed > 8f)) && airY <= 0 && !wrecked)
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
                Vector3 hood = transform.TransformPoint(new Vector3(0, 0.9f, model.length * 0.3f));
                if (Health01 < 0.5f) FX.Smoke(hood, vel * 0.3f, Mathf.Lerp(1.6f, 0.6f, Health01 * 2f));
                if (Health01 < 0.25f) FX.Fire(hood, vel * 0.5f);
            }
            if (wrecked && Random.value < 0.6f) FX.Fire(WorldPos + Vector3.up * 0.8f, Vector3.zero);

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
            transform.position = new Vector3(pos.x, airY, pos.z);
            transform.rotation = Quaternion.Euler(0, yaw * Mathf.Rad2Deg, 0);
            if (parts != null)
                parts.body.localRotation = Quaternion.Euler(bodyPitch + flipPitch, 0, bodyRoll + flipAngle);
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
