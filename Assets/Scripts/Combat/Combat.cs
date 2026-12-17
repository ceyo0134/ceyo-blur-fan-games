using System.Collections.Generic;
using UnityEngine;

namespace CeyoRush
{
    // Guclendirme toplama noktalari, mermiler ve tehlike alanlari.
    public class Combat
    {
        // ------------------------------------------------ toplama noktasi
        public class Pickup
        {
            public Vector3 pos;
            public PowerType type;
            public bool active = true;
            public float respawn;
            public GameObject go;
            public Transform icon;
            public MeshFilter iconFilter;
            public Material iconMat, orbMat;
            public float phase;
        }

        public class Missile
        {
            public Car owner, target;
            public Vector3 pos, dir;
            public float speed, life, age;
            public int idx;
            public GameObject go;
            public TrailRenderer trail;
            public bool dead;
        }

        public class Bolt
        {
            public Car owner, target;
            public Vector3 pos, dir;
            public float life;
            public GameObject go;
            public bool dead;
        }

        public class Mine
        {
            public Car owner;
            public Vector3 pos, vel;
            public bool flying;
            public float age, life;
            public GameObject go;
            public Material mat;
            public bool dead;
        }

        public class ShockZone
        {
            public Car owner;
            public Vector3 from, pos;
            public float t, life;
            public bool landed;
            public GameObject orb;
            public LineRenderer[] arcs;
            public float arcTimer;
            public HashSet<Car> hitOnce = new HashSet<Car>();
            public bool dead;
        }

        class Ring
        {
            public GameObject go; public Material mat; public float t, dur, r0, r1; public Color col; public Transform follow;
        }

        public readonly List<Pickup> pickups = new List<Pickup>();
        public readonly List<Missile> missiles = new List<Missile>();
        public readonly List<Bolt> bolts = new List<Bolt>();
        public readonly List<Mine> mines = new List<Mine>();
        public readonly List<ShockZone> zones = new List<ShockZone>();
        readonly List<Ring> rings = new List<Ring>();
        readonly List<KeyValuePair<float, System.Action>> delayed = new List<KeyValuePair<float, System.Action>>();

        Transform root;
        Track track;
        Mesh orbMesh, ringMesh, boltMesh;
        Material missileMat, mineMat, boltMat, arcMat, orbCoreMat;

        public Combat(Track t, Transform parent)
        {
            track = t;
            root = new GameObject("Combat").transform;
            root.SetParent(parent, false);
            var mb = new MeshBuilder();
            mb.Sphere(Matrix4x4.identity, 1f, 18, 12);
            orbMesh = mb.ToMesh("Orb"); mb.Clear();
            mb.FlatRing(Matrix4x4.identity, 0.82f, 1f, 64);
            ringMesh = mb.ToMesh("Halka"); mb.Clear();
            mb.Sphere(Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(0.35f, 0.35f, 1.6f)), 1f, 10, 8);
            boltMesh = mb.ToMesh("Mermi"); mb.Clear();
            missileMat = Res.Emissive(new Color(0.6f, 0.05f, 0.05f), new Color(4f, 0.4f, 0.3f), 0.7f);
            mineMat = Res.Emissive(new Color(0.08f, 0.08f, 0.1f), new Color(3f, 1.2f, 0.1f), 0.8f);
            boltMat = Res.Add(new Color(0.4f, 1f, 0.35f, 1f), Res.Glow);
            arcMat = Res.Add(new Color(0.5f, 0.85f, 1f, 1f));
            orbCoreMat = Res.Add(new Color(0.5f, 0.9f, 1f, 1f), Res.Glow);
            BuildPickups();
        }

        // ------------------------------------------------ toplama noktalari
        void BuildPickups()
        {
            float[] rows = { 0.08f, 0.21f, 0.36f, 0.5f, 0.63f, 0.77f, 0.9f };
            float[] lanes = { -7.5f, -2.5f, 2.5f, 7.5f };
            foreach (float f in rows)
            {
                int i = track.Wrap(Mathf.RoundToInt(f * track.N));
                for (int k = 0; k < 40 && Mathf.Abs(track.Curv[i]) > 0.01f; k++) i = track.Wrap(i + 1);
                foreach (float l in lanes)
                {
                    var p = new Pickup();
                    p.pos = track.P[i] + track.R[i] * l + Vector3.up * 1.1f;
                    p.type = PowerInfo.Random();
                    p.phase = Random.value * 6f;
                    p.go = new GameObject("Toplama");
                    p.go.transform.SetParent(root, false);
                    p.go.transform.position = p.pos;
                    p.orbMat = Res.Add(Color.white, Res.Glow);
                    var orb = MeshBuilder.Make("Kure", orbMesh, p.orbMat, p.go.transform, false, false);
                    orb.transform.localScale = Vector3.one * 0.9f;
                    // zemin isigi
                    var glow = MeshBuilder.Make("ZeminIsik", ringMesh, Res.Cached("pickupGround", () => Res.Add(new Color(1, 1, 1, 0.5f))), p.go.transform, false, false);
                    glow.transform.localPosition = new Vector3(0, -1.05f, 0);
                    glow.transform.localScale = Vector3.one * 1.3f;
                    glow.GetComponent<MeshRenderer>().sharedMaterial = p.orbMat;
                    // yoldaki guc: oyuncunun tasarladigi kart (kameraya donuk, suzulen)
                    p.iconMat = Res.Alpha(Color.white, PowerInfo.Tex(p.type));
                    var icon = MeshBuilder.Make("Ikon", PowerInfo.CardMesh(), p.iconMat, p.go.transform, false, false);
                    icon.transform.localScale = Vector3.one * 2.4f;
                    p.icon = icon.transform;
                    p.iconFilter = icon.GetComponent<MeshFilter>();
                    ApplyPickupLook(p);
                    pickups.Add(p);
                }
            }
        }

        void ApplyPickupLook(Pickup p)
        {
            Color c = PowerInfo.Col(p.type);
            p.iconMat.mainTexture = PowerInfo.Tex(p.type);
            p.orbMat.SetColor("_Color", new Color(c.r, c.g, c.b, 0.35f));
        }

        // Hardcore: gucler kapali, yolda toplanacak guc yok.
        public void SetHardcore(bool on)
        {
            foreach (var p in pickups) { p.active = !on; p.go.SetActive(!on); p.respawn = on ? 1e9f : 0f; }
        }

        public void ResetAll()
        {
            foreach (var m in missiles) Object.Destroy(m.go);
            foreach (var b in bolts) Object.Destroy(b.go);
            foreach (var m in mines) Object.Destroy(m.go);
            foreach (var z in zones) { Object.Destroy(z.orb); foreach (var a in z.arcs) Object.Destroy(a.gameObject); }
            foreach (var r in rings) Object.Destroy(r.go);
            missiles.Clear(); bolts.Clear(); mines.Clear(); zones.Clear(); rings.Clear(); delayed.Clear();
            foreach (var p in pickups)
            {
                p.active = true; p.type = PowerInfo.Random(); p.go.SetActive(true); ApplyPickupLook(p);
            }
        }

        // ------------------------------------------------ hedefleme
        public Car FindAhead(Car c, float maxDist, float maxAngle, Car prefer = null)
        {
            Car best = null; float bestScore = float.MaxValue;
            Vector3 f = c.Forward;
            foreach (var o in Game.I.cars)
            {
                if (o == c || o.wrecked || o.finished) continue;
                Vector3 d = o.pos - c.pos;
                float dist = d.magnitude;
                if (dist > maxDist || dist < 1f) continue;
                float ang = Vector3.Angle(f, d);
                if (ang > maxAngle) continue;
                float score = dist * (1f + ang / 30f);
                if (o == prefer) score *= 0.4f;
                if (score < bestScore) { bestScore = score; best = o; }
            }
            return best;
        }

        // Blur gibi: fuze, onundeki araclardan RASTGELE birine kilitlenir (mesafe fark etmez).
        // Onunde kimse yoksa (birincisin) hedefsiz gider ve duvara carpar. Hedef sabit kalir (ayni fuze icin).
        public Car PickAhead(Car c, Car prefer = null)
        {
            var list = new List<Car>();
            foreach (var o in Game.I.cars)
            {
                if (o == c || o.wrecked || o.finished) continue;
                if (o.progress <= c.progress) continue;
                list.Add(o);
            }
            if (list.Count == 0) return null;
            if (prefer != null && list.Contains(prefer) && Random.value < 0.45f) return prefer;
            return list[Random.Range(0, list.Count)];
        }

        public Car FindBehind(Car c, float maxDist)
        {
            Car best = null; float bestD = float.MaxValue;
            Vector3 f = -c.Forward;
            foreach (var o in Game.I.cars)
            {
                if (o == c || o.wrecked || o.finished) continue;
                Vector3 d = o.pos - c.pos;
                float dist = d.magnitude;
                if (dist > maxDist || dist < 1f) continue;
                if (Vector3.Angle(f, d) > 60f) continue;
                if (dist < bestD) { bestD = dist; best = o; }
            }
            return best;
        }

        public bool MissileIncoming(Car c, float within)
        {
            foreach (var m in missiles)
                if (!m.dead && m.target == c && (m.pos - c.WorldPos).sqrMagnitude < within * within) return true;
            return false;
        }

        public Missile NearestIncoming(Car c)
        {
            Missile best = null; float bd = float.MaxValue;
            foreach (var m in missiles)
            {
                if (m.dead || m.target != c) continue;
                float d = (m.pos - c.WorldPos).sqrMagnitude;
                if (d < bd) { bd = d; best = m; }
            }
            return best;
        }

        public Mine MineAhead(Car c, float within)
        {
            foreach (var m in mines)
            {
                if (m.dead || m.flying) continue;
                Vector3 d = m.pos - c.pos; d.y = 0;
                float dist = d.magnitude;
                if (dist > within) continue;
                if (Vector3.Dot(d, c.Forward) < 0) continue;
                if (Mathf.Abs(Vector3.Dot(d, c.Right)) > 4.5f) continue;
                return m;
            }
            return null;
        }

        public ShockZone ZoneAhead(Car c, float within)
        {
            foreach (var z in zones)
            {
                if (z.dead || !z.landed || z.owner == c) continue;
                Vector3 d = z.pos - c.pos; d.y = 0;
                if (d.magnitude > within || Vector3.Dot(d, c.Forward) < 0) continue;
                if (Mathf.Abs(Vector3.Dot(d, c.Right)) > 8f) continue;
                return z;
            }
            return null;
        }

        // ------------------------------------------------ kullanim
        public void Use(Car c, PowerType t, bool rear)
        {
            if (c.isPlayer) { Game.I.score.stats.powerupsUsed++; Game.I.hud.ItemUsed(t); }
            switch (t)
            {
                case PowerType.Missile: FireMissile(c, rear); break;
                case PowerType.Wave: FireWave(c); break;
                case PowerType.Mine: DropMine(c, !rear); break;
                case PowerType.Shock: FireShock(c, rear); break;
                case PowerType.Bolt:
                    for (int k = 0; k < 3; k++)
                    {
                        int kk = k;
                        Delay(k * 0.13f, () => FireBolt(c, rear, kk));
                    }
                    break;
                case PowerType.Nitro:
                    c.nitroTimer = Mods.On(c, Mods.Mod.NitroPlus) ? 3.0f : 2.3f;   // kisa ama sert: ok gibi firlatir
                    c.NitroKick();
                    FX.Energy(c.WorldPos + Vector3.up * 0.6f - c.Forward * 2f, new Color(0.6f, 0.85f, 1f), 30, 10f);
                    Sfx.Play(Sfx.Nitro, c.pos, 1f, 1f);
                    if (c.isPlayer) Game.I.cam.Kick(0.8f);
                    break;
                case PowerType.Shield:
                    c.shieldTimer = Mods.On(c, Mods.Mod.UzunKalkan) ? 11f : 8f;
                    FX.Energy(c.WorldPos + Vector3.up * 0.7f, new Color(0.3f, 0.6f, 1f), 30, 6f);
                    AddRing(c.WorldPos + Vector3.up * 0.4f, 0.5f, 4f, 0.4f, new Color(0.3f, 0.6f, 1f), c.transform);
                    Sfx.Play(Sfx.Shield, c.pos, 1f, 1f);
                    if (c.isPlayer) Game.I.hud.Warn("KALKAN AKTİF", new Color(0.4f, 0.75f, 1f), 1.5f);
                    break;
                case PowerType.Repair:
                    c.Repair(0.65f);
                    AddRing(c.WorldPos + Vector3.up * 0.2f, 0.5f, 3.5f, 0.6f, new Color(0.5f, 1f, 0.3f), c.transform);
                    AddRing(c.WorldPos + Vector3.up * 1.2f, 3.5f, 0.5f, 0.8f, new Color(0.5f, 1f, 0.3f), c.transform);
                    Sfx.Play(Sfx.Repair, c.pos, 1f, 1f);
                    if (c.isPlayer) Game.I.hud.Warn("ARAÇ ONARILDI", new Color(0.6f, 1f, 0.3f), 1.5f);
                    break;
            }
        }

        void Delay(float t, System.Action a) { delayed.Add(new KeyValuePair<float, System.Action>(Time.time + t, a)); }

        void FireMissile(Car c, bool rear)
        {
            Car prefer = (c.ai != null && c.personality == Personality.Agresif) ? Game.I.player : null;
            Car target = rear ? FindBehind(c, 150f) : PickAhead(c, prefer);
            var m = new Missile();
            m.owner = c; m.target = target;
            Vector3 d = rear ? -c.Forward : c.Forward;
            m.dir = d;
            m.pos = c.WorldPos + Vector3.up * 0.9f + d * (c.model.length * 0.5f + 1.2f);
            m.speed = rear ? 34f : Mathf.Max(c.Speed + 12f, 38f);   // arabadan biraz hizli: kacmaya / duvara vurdurmaya zaman var
            m.life = 9f;
            m.idx = c.idx;
            m.go = MeshBuilder.Make("Fuze", PowerInfo.Icon(PowerType.Missile), missileMat, root, true, false);
            m.go.transform.localScale = Vector3.one * 1.4f;
            m.trail = m.go.AddComponent<TrailRenderer>();
            m.trail.sharedMaterial = Res.Cached("missileTrail", () => Res.Add(new Color(1f, 0.35f, 0.2f, 1f), Res.Streak));
            m.trail.time = 0.45f; m.trail.startWidth = 0.6f; m.trail.endWidth = 0.05f;
            m.trail.startColor = new Color(1f, 0.5f, 0.25f, 1f); m.trail.endColor = new Color(1f, 0.1f, 0.05f, 0f);
            m.trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            missiles.Add(m);
            Sfx.Play(Sfx.MissileLaunch, m.pos, 1f, Random.Range(0.95f, 1.05f));
            FX.Smoke(m.pos - d, -d * 4f, 1.2f);
            if (target != null && target.isPlayer)
                Game.I.hud.Warn("FÜZE KİLİTLENDİ!", new Color(1f, 0.25f, 0.2f), 1.2f);
        }

        void FireBolt(Car c, bool rear, int k)
        {
            if (c == null || c.wrecked) return;
            Car prefer = (c.ai != null && c.personality == Personality.Agresif) ? Game.I.player : null;
            Car target = rear ? FindBehind(c, 90f) : FindAhead(c, 120f, 14f, prefer);
            var b = new Bolt();
            b.owner = c; b.target = target;
            Vector3 d = rear ? -c.Forward : c.Forward;
            b.dir = d;
            b.pos = c.WorldPos + Vector3.up * 0.8f + d * (c.model.length * 0.5f + 0.8f) + c.Right * (k - 1) * 0.5f;
            b.life = 1.4f;
            b.go = MeshBuilder.Make("Lazer", boltMesh, boltMat, root, false, false);
            b.go.transform.localScale = Vector3.one * 0.55f;
            var tr = b.go.AddComponent<TrailRenderer>();
            tr.sharedMaterial = Res.Cached("boltTrail", () => Res.Add(new Color(0.4f, 1f, 0.35f, 1f), Res.Streak));
            tr.time = 0.12f; tr.startWidth = 0.35f; tr.endWidth = 0f;
            tr.startColor = new Color(0.5f, 1f, 0.4f, 1f); tr.endColor = new Color(0.2f, 1f, 0.2f, 0f);
            tr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            bolts.Add(b);
            Sfx.Play(Sfx.Bolt, b.pos, 0.8f, 1f + k * 0.08f);
            FX.Energy(b.pos, new Color(0.4f, 1f, 0.35f), 6, 3f);
        }

        void DropMine(Car c, bool forward)
        {
            int own = 0;
            foreach (var mm in mines) if (mm.owner == c && !mm.dead) own++;
            if (own >= 3)
            {
                foreach (var mm in mines) if (mm.owner == c && !mm.dead) { Explode(mm.pos, null, 0.7f); mm.dead = true; break; }
            }
            var m = new Mine();
            m.owner = c;
            if (forward)
            {
                m.pos = c.WorldPos + Vector3.up * 1.2f + c.Forward * (c.model.length * 0.5f + 1f);
                m.vel = c.vel + c.Forward * 16f + Vector3.up * 9f;
                m.flying = true;
            }
            else
            {
                m.pos = c.WorldPos + Vector3.up * 0.4f - c.Forward * (c.model.length * 0.5f + 1.5f);
                m.vel = c.vel * 0.2f;
                m.flying = true;
            }
            m.life = 45f;
            m.mat = new Material(mineMat);
            m.go = MeshBuilder.Make("Mayin", PowerInfo.Icon(PowerType.Mine), m.mat, root, true, false);
            m.go.transform.localScale = Vector3.one * 1.5f;
            mines.Add(m);
            Sfx.Play(Sfx.MineDrop, m.pos, 0.8f, 1f);
        }

        void FireShock(Car c, bool rear)
        {
            // lider degilse liderin onune, lider ise kendi arkasina
            Car leader = null;
            foreach (var o in Game.I.cars) if (o.place == 1) leader = o;
            bool behind = rear || leader == null || leader == c;
            Car anchor = behind ? c : leader;
            float[] offs = behind ? new[] { -26f, -46f, -66f } : new[] { 45f, 75f, 105f };
            float[] lats = { -6f, 0f, 6f };
            for (int k = 0; k < 3; k++)
            {
                int i = track.Wrap(anchor.idx + Mathf.RoundToInt(offs[k] / Track.Spacing));
                var z = new ShockZone();
                z.owner = c;
                z.from = c.WorldPos + Vector3.up * 1.5f;
                z.pos = track.P[i] + track.R[i] * (lats[k] + Random.Range(-2f, 2f)) + Vector3.up * 0.8f;
                z.life = 7f;
                z.orb = MeshBuilder.Make("SimsekKuresi", orbMesh, orbCoreMat, root, false, false);
                z.orb.transform.localScale = Vector3.one * 1.4f;
                z.orb.transform.position = z.from;
                z.arcs = new LineRenderer[3];
                for (int a = 0; a < 3; a++)
                {
                    var lgo = new GameObject("Ark");
                    lgo.transform.SetParent(root, false);
                    var lr = lgo.AddComponent<LineRenderer>();
                    lr.sharedMaterial = arcMat;
                    lr.positionCount = 8;
                    lr.startWidth = 0.22f; lr.endWidth = 0.08f;
                    lr.startColor = new Color(0.6f, 0.9f, 1f, 1f); lr.endColor = new Color(0.4f, 0.6f, 1f, 0.6f);
                    lr.useWorldSpace = true;
                    lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    lr.enabled = false;
                    z.arcs[a] = lr;
                }
                zones.Add(z);
            }
            Sfx.Play(Sfx.Zap, c.pos, 1f, 1.2f);
            if (!behind && leader != null && leader.isPlayer)
                Game.I.hud.Warn("ŞİMŞEK ÖNÜNDE!", new Color(0.4f, 0.85f, 1f), 1.5f);
        }

        void FireWave(Car c)
        {
            Vector3 center = c.WorldPos;
            float radius = 21f;
            AddRing(center + Vector3.up * 0.5f, 1f, radius, 0.5f, new Color(0.6f, 0.35f, 1f), null);
            AddRing(center + Vector3.up * 1.0f, 0.5f, radius * 0.8f, 0.4f, new Color(0.3f, 0.5f, 1f), null);
            FX.Energy(center + Vector3.up, new Color(0.6f, 0.35f, 1f), 60, 22f);
            Sfx.Play(Sfx.Wave, center, 1f, 1f);
            if (c.isPlayer) Game.I.cam.Shake(0.4f);
            int hits = 0;
            foreach (var o in Game.I.cars)
            {
                if (o == c || o.wrecked) continue;
                Vector3 d = o.pos - c.pos; d.y = 0;
                float dist = d.magnitude;
                if (dist > radius) continue;
                Vector3 n = dist > 0.1f ? d / dist : c.Right;
                float k = 1f - dist / radius;
                bool blocked = o.TakeDamage(10f + 10f * k, c, o.WorldPos + Vector3.up * 0.5f - n, DamageKind.Wave);
                if (!blocked)
                {
                    o.Knock(n * Mathf.Lerp(9f, 22f, k), Random.Range(-2f, 2f) * k, 0f, 0.35f * k + 0.15f, c);   // kenara firlatir
                    hits++;
                }
                if (o.isPlayer) Game.I.cam.Shake(0.5f);
            }
            // mermileri ve mayinlari yok et
            foreach (var m in missiles) if (!m.dead && (m.pos - center).sqrMagnitude < radius * radius && m.owner != c) { m.dead = true; Explode(m.pos, null, 0.7f); }
            foreach (var m in mines) if (!m.dead && (m.pos - center).sqrMagnitude < radius * radius * 0.6f && m.owner != c) { m.dead = true; Explode(m.pos, null, 0.7f); }
            foreach (var b in bolts) if (!b.dead && (b.pos - center).sqrMagnitude < radius * radius && b.owner != c) b.dead = true;
        }

        void AddRing(Vector3 pos, float r0, float r1, float dur, Color col, Transform follow)
        {
            var r = new Ring();
            r.mat = Res.Add(col, Res.Glow);
            r.go = MeshBuilder.Make("Dalga", ringMesh, r.mat, root, false, false);
            r.go.transform.position = pos;
            r.t = 0; r.dur = dur; r.r0 = r0; r.r1 = r1; r.col = col; r.follow = follow;
            rings.Add(r);
        }

        public void Explode(Vector3 pos, Car source, float scale)
        {
            FX.Explosion(pos, scale * 1.35f);
            if (scale >= 0.9f) FX.Energy(pos + Vector3.up * 0.8f, new Color(1f, 0.55f, 0.15f), 50, 26f);
            Sfx.Play(Sfx.Explosion, pos, Mathf.Clamp01(0.6f + scale * 0.3f), Random.Range(0.9f, 1.15f));
            var pl = Game.I.player;
            if (pl != null)
            {
                float d = Vector3.Distance(pl.pos, pos);
                if (d < 60f) { Game.I.cam.Shake((1f - d / 60f) * 1.1f * scale); Game.I.cam.Kick((1f - d / 60f) * 0.6f * scale); }
            }
        }

        // ------------------------------------------------ guncelleme
        public void Update(float dt, bool raceActive)
        {
            float now = Time.time;
            for (int i = delayed.Count - 1; i >= 0; i--)
                if (delayed[i].Key <= now) { var a = delayed[i].Value; delayed.RemoveAt(i); a(); }

            UpdatePickups(dt, raceActive);
            UpdateMissiles(dt);
            UpdateBolts(dt);
            UpdateMines(dt);
            UpdateZones(dt);
            UpdateRings(dt);
        }

        void UpdatePickups(float dt, bool raceActive)
        {
            float t = Time.time;
            foreach (var p in pickups)
            {
                if (!p.active)
                {
                    p.respawn -= dt;
                    if (p.respawn <= 0)
                    {
                        p.active = true; p.type = PowerInfo.Random(); ApplyPickupLook(p); p.go.SetActive(true);
                        FX.Energy(p.pos, PowerInfo.Col(p.type), 10, 3f);
                    }
                    continue;
                }
                {
                    var cam = Camera.main;
                    Vector3 dir = cam != null ? p.pos - cam.transform.position : Vector3.forward;
                    dir.y = 0;
                    if (dir.sqrMagnitude < 0.01f) dir = Vector3.forward;
                    p.icon.rotation = Quaternion.LookRotation(dir) * Quaternion.Euler(0, Mathf.Sin(t * 1.7f + p.phase) * 18f, Mathf.Sin(t * 1.3f + p.phase) * 5f);
                }
                p.icon.localPosition = new Vector3(0, Mathf.Sin(t * 2.4f + p.phase) * 0.15f, 0);
                if (!raceActive) continue;
                foreach (var c in Game.I.cars)
                {
                    if (c.wrecked || c.items.Count >= 3) continue;
                    Vector3 d = c.pos - p.pos; d.y = 0;
                    float pr = Mods.On(c, Mods.Mod.Miknatis) ? 5.6f : 3.6f;
                    if (d.sqrMagnitude < pr * pr)
                    {
                        c.GiveItem(p.type);
                        p.active = false; p.respawn = 6f; p.go.SetActive(false);
                        FX.Energy(p.pos, PowerInfo.Col(p.type), 22, 6f);
                        if (c.isPlayer)
                        {
                            Sfx.Play2D(Sfx.Pickup, 0.9f, 1f);
                            Game.I.hud.ItemGained(p.type);
                            Game.I.score.stats.pickups++;
                            Game.I.demands.OnPickup();
                        }
                        break;
                    }
                }
            }
        }

        void UpdateMissiles(float dt)
        {
            for (int i = missiles.Count - 1; i >= 0; i--)
            {
                var m = missiles[i];
                if (!m.dead)
                {
                    m.age += dt; m.life -= dt;
                    Vector3 desired;
                    if (m.target != null && !m.target.wrecked && !m.target.finished)
                    {
                        Vector3 tp = m.target.WorldPos + Vector3.up * 0.6f + m.target.vel * 0.05f;
                        desired = (tp - m.pos).normalized;
                        float turn = (m.age < 0.3f ? 1.2f : 2.5f) * dt;
                        m.dir = Vector3.RotateTowards(m.dir, desired, turn, 0f);
                        m.speed = Mathf.MoveTowards(m.speed, Mathf.Max(m.target.Speed + 8.5f, 34f), 24f * dt);
                    }
                    else
                    {
                        // hedefsiz: duz gider (virajda duvara carpar); yolun uzerinde birine yaklasirsa takilir
                        m.speed = Mathf.MoveTowards(m.speed, 52f, 20f * dt);
                        if (m.age > 0.4f)
                        {
                            foreach (var o in Game.I.cars)
                            {
                                if (o == m.owner || o.wrecked) continue;
                                Vector3 d = o.WorldPos - m.pos;
                                if (d.magnitude < 60f && Vector3.Angle(m.dir, d) < 35f) { m.target = o; break; }
                            }
                        }
                    }
                    m.speed = Mathf.Min(m.speed, 95f);
                    Vector3 np = m.pos + m.dir * m.speed * dt;
                    np.y = Mathf.Lerp(np.y, 0.9f + (m.target != null ? m.target.airY : 0f), 1f - Mathf.Exp(-4f * dt));
                    m.pos = np;
                    m.go.transform.position = m.pos;
                    m.go.transform.rotation = Quaternion.LookRotation(m.dir);
                    if (Random.value < 0.6f) FX.Fire(m.pos - m.dir * 0.8f, -m.dir * 6f, 0.6f);

                    // savunma: fuze, baska bir fuzeye ya da mayina carparsa araca degmeden havada patlar
                    for (int j = 0; j < missiles.Count && !m.dead; j++)
                    {
                        var o2 = missiles[j];
                        if (o2 == m || o2.dead || o2.owner == m.owner) continue;
                        if ((o2.pos - m.pos).sqrMagnitude < 3.2f * 3.2f)
                        {
                            m.dead = true; o2.dead = true;
                            Explode((m.pos + o2.pos) * 0.5f, null, 1f);
                            Blocked(m, o2.owner);
                        }
                    }
                    for (int j = 0; j < mines.Count && !m.dead; j++)
                    {
                        var mn = mines[j];
                        if (mn.dead || mn.owner == m.owner) continue;
                        if ((mn.pos - m.pos).sqrMagnitude < 3.4f * 3.4f)
                        {
                            m.dead = true; mn.dead = true;
                            Explode(mn.pos + Vector3.up * 0.6f, null, 1.1f);
                            Blocked(m, mn.owner);
                        }
                    }
                    // carpisma
                    if (!m.dead) foreach (var o in Game.I.cars)
                    {
                        if (o.wrecked) continue;
                        if (o == m.owner && m.age < 1.5f) continue;
                        if ((o.WorldPos + Vector3.up * 0.6f - m.pos).sqrMagnitude < 2.5f * 2.5f)
                        {
                            HitMissile(m, o);
                            break;
                        }
                    }
                    if (!m.dead)
                    {
                        m.idx = track.Nearest(m.pos, m.idx);
                        if (Mathf.Abs(track.Lateral(m.pos, m.idx)) > Track.WallDist || m.life <= 0)
                        {
                            m.dead = true;
                            Explode(m.pos, m.owner, 0.9f);
                        }
                    }
                }
                if (m.dead)
                {
                    if (m.trail != null) { m.trail.transform.SetParent(root, true); m.trail.emitting = false; }
                    Object.Destroy(m.go, 0.5f);
                    m.go.GetComponent<MeshRenderer>().enabled = false;
                    missiles.RemoveAt(i);
                }
            }
        }

        // gelen fuze engellendi: engelleyen oyuncuysa bildirim ve taraftar
        void Blocked(Missile m, Car by)
        {
            Sfx.Play(Sfx.MissileLaunch, m.pos, 0.6f, 0.6f);
            if (by != null && by.isPlayer)
            {
                Game.I.hud.Warn("FÜZE ENGELLENDİ!", new Color(0.4f, 1f, 0.5f), 1.2f);
                Game.I.score.Blocked();
            }
        }

        void HitMissile(Missile m, Car o)
        {
            m.dead = true;
            Explode(m.pos, m.owner, 1.2f);
            bool blocked = o.TakeDamage(36f, m.owner, m.pos, DamageKind.Missile);
            if (!blocked)
            {
                o.vel *= 0.5f;                                   // yavaslatir
                o.Knock(m.dir * 2.5f, 0f, 0f, 0f, m.owner);       // hafif savurur
                o.AirRoll(6.5f, m.owner);                         // havada 360 doner
            }
        }

        void UpdateBolts(float dt)
        {
            for (int i = bolts.Count - 1; i >= 0; i--)
            {
                var b = bolts[i];
                if (!b.dead)
                {
                    b.life -= dt;
                    if (b.target != null && !b.target.wrecked)
                    {
                        Vector3 desired = (b.target.WorldPos + Vector3.up * 0.6f - b.pos).normalized;
                        if (Vector3.Angle(b.dir, desired) < 20f) b.dir = Vector3.RotateTowards(b.dir, desired, 1.2f * dt, 0);
                    }
                    Vector3 prev = b.pos;
                    b.pos += b.dir * 135f * dt;
                    b.go.transform.position = b.pos;
                    b.go.transform.rotation = Quaternion.LookRotation(b.dir);
                    // isin seklinde carpisma (hizli mermi)
                    foreach (var o in Game.I.cars)
                    {
                        if (o == b.owner || o.wrecked) continue;
                        Vector3 c = o.WorldPos + Vector3.up * 0.6f;
                        Vector3 seg = b.pos - prev;
                        float t = Mathf.Clamp01(Vector3.Dot(c - prev, seg) / Mathf.Max(seg.sqrMagnitude, 1e-4f));
                        Vector3 closest = prev + seg * t;
                        if ((closest - c).sqrMagnitude < 2.0f * 2.0f)
                        {
                            b.dead = true;
                            FX.Energy(closest, new Color(0.4f, 1f, 0.35f), 25, 9f);
                            FX.Sparks(closest, -b.dir, 12);
                            Sfx.Play(Sfx.BoltHit, closest, 0.9f, Random.Range(0.9f, 1.1f));
                            bool blocked = o.TakeDamage(13f, b.owner, closest, DamageKind.Bolt);
                            if (!blocked)
                            {
                                o.vel *= 0.93f;
                                o.Knock(b.dir * 1.2f, (Random.value < 0.5f ? -1 : 1) * 1.6f, 0f, 0.25f, b.owner);   // burnu hafif kayar
                            }
                            break;
                        }
                    }
                    if (b.life <= 0) b.dead = true;
                }
                if (b.dead)
                {
                    Object.Destroy(b.go);
                    bolts.RemoveAt(i);
                }
            }
        }

        void UpdateMines(float dt)
        {
            float pulse = Mathf.Sin(Time.time * 8f) * 0.5f + 0.5f;
            for (int i = mines.Count - 1; i >= 0; i--)
            {
                var m = mines[i];
                if (!m.dead)
                {
                    m.age += dt; m.life -= dt;
                    if (m.flying)
                    {
                        m.vel.y -= 26f * dt;
                        m.pos += m.vel * dt;
                        m.vel.x *= Mathf.Exp(-0.6f * dt); m.vel.z *= Mathf.Exp(-0.6f * dt);
                        if (m.pos.y <= 0.45f)
                        {
                            m.pos.y = 0.45f; m.flying = false; m.vel = Vector3.zero;
                            FX.Sparks(m.pos, Vector3.up, 6);
                        }
                    }
                    m.go.transform.position = m.pos;
                    m.go.transform.rotation = Quaternion.Euler(0, Time.time * 90f, 0);
                    float armed = m.age > 0.6f ? 1f : 0.2f;
                    m.mat.SetColor("_EmissionColor", new Color(4f, 1.2f, 0.1f) * (0.3f + pulse * armed * 1.2f));
                    if (m.age > 0.6f)
                    {
                        foreach (var o in Game.I.cars)
                        {
                            if (o.wrecked) continue;
                            if (o == m.owner && m.age < 2.5f) continue;
                            Vector3 d = o.WorldPos - m.pos; d.y = 0;
                            if (d.sqrMagnitude < 2.8f * 2.8f && o.airY < 1.5f)
                            {
                                m.dead = true;
                                Explode(m.pos + Vector3.up * 0.5f, m.owner, 1.2f);
                                bool blocked = o.TakeDamage(32f, m.owner, m.pos + Vector3.up * 0.3f, DamageKind.Mine);
                                if (!blocked)
                                {
                                    o.vel *= 0.75f;                              // hafif yavaslatir
                                    Vector3 side = o.Right * (Vector3.Dot(o.pos - m.pos, o.Right) >= 0 ? 1f : -1f);
                                    o.Knock(side * 10f, (Random.value < 0.5f ? -1 : 1) * 2f, 1.5f, 0.45f, m.owner);   // kenara atar
                                }
                                break;
                            }
                        }
                    }
                    if (m.life <= 0) { m.dead = true; Explode(m.pos, null, 0.6f); }
                }
                if (m.dead)
                {
                    Object.Destroy(m.go);
                    mines.RemoveAt(i);
                }
            }
        }

        void UpdateZones(float dt)
        {
            for (int i = zones.Count - 1; i >= 0; i--)
            {
                var z = zones[i];
                if (!z.dead)
                {
                    if (!z.landed)
                    {
                        z.t += dt / 1.0f;
                        float k = Mathf.Clamp01(z.t);
                        Vector3 p = Vector3.Lerp(z.from, z.pos, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 14f;
                        z.orb.transform.position = p;
                        if (Random.value < 0.8f) FX.Electric(p, 2);
                        if (k >= 1f)
                        {
                            z.landed = true;
                            FX.Electric(z.pos, 30);
                            Sfx.Play(Sfx.Zap, z.pos, 0.9f, 0.9f);
                            foreach (var a in z.arcs) a.enabled = true;
                        }
                    }
                    else
                    {
                        z.life -= dt;
                        float r = 6.5f;
                        z.orb.transform.position = z.pos + Vector3.up * (0.6f + Mathf.Sin(Time.time * 6f) * 0.2f);
                        z.orb.transform.localScale = Vector3.one * (1.2f + Mathf.Sin(Time.time * 23f) * 0.25f);
                        z.arcTimer -= dt;
                        if (z.arcTimer <= 0)
                        {
                            z.arcTimer = 0.05f;
                            foreach (var a in z.arcs)
                            {
                                Vector3 end = z.pos + new Vector3(Random.Range(-r, r), -0.7f, Random.Range(-r, r));
                                Vector3 start = z.orb.transform.position;
                                for (int k = 0; k < 8; k++)
                                {
                                    float tt = k / 7f;
                                    Vector3 pp = Vector3.Lerp(start, end, tt);
                                    if (k > 0 && k < 7) pp += Random.insideUnitSphere * 0.8f;
                                    a.SetPosition(k, pp);
                                }
                            }
                            if (Random.value < 0.5f) FX.Electric(z.pos + new Vector3(Random.Range(-r, r), 0, Random.Range(-r, r)) * 0.8f, 2);
                        }
                        foreach (var o in Game.I.cars)
                        {
                            if (o.wrecked || o == z.owner) continue;
                            Vector3 d = o.pos - z.pos; d.y = 0;
                            if (d.sqrMagnitude < r * r && o.airY < 2f)
                            {
                                if (o.ShieldActive)
                                {
                                    if (!z.hitOnce.Contains(o)) { z.hitOnce.Add(o); o.TakeDamage(1f, z.owner, o.WorldPos + Vector3.up * 0.6f, DamageKind.Shock); }
                                    continue;
                                }
                                o.slowTimer = 0.6f;
                                if (!z.hitOnce.Contains(o))
                                {
                                    z.hitOnce.Add(o);
                                    o.TakeDamage(12f, z.owner, o.WorldPos + Vector3.up * 0.6f, DamageKind.Shock);
                                    o.slowTimer = 1.6f;   // sadece yavaslatir
                                    o.vel *= 0.8f;
                                    Sfx.Play(Sfx.Zap, o.pos, 1f, 1.1f);
                                    if (o.isPlayer) Game.I.cam.Shake(0.4f);
                                }
                                else
                                {
                                    o.health = Mathf.Max(1f, o.health - 4f * dt);
                                }
                                if (Random.value < 0.7f) FX.Electric(o.WorldPos + Vector3.up * 0.8f, 2);
                            }
                        }
                        if (z.life <= 0) z.dead = true;
                    }
                }
                if (z.dead)
                {
                    FX.Electric(z.pos, 10);
                    Object.Destroy(z.orb);
                    foreach (var a in z.arcs) Object.Destroy(a.gameObject);
                    zones.RemoveAt(i);
                }
            }
        }

        void UpdateRings(float dt)
        {
            for (int i = rings.Count - 1; i >= 0; i--)
            {
                var r = rings[i];
                r.t += dt;
                float k = Mathf.Clamp01(r.t / r.dur);
                float e = 1f - (1f - k) * (1f - k);
                float rad = Mathf.Lerp(r.r0, r.r1, e);
                if (r.follow != null) r.go.transform.position = new Vector3(r.follow.position.x, r.go.transform.position.y, r.follow.position.z);
                r.go.transform.localScale = new Vector3(rad, 1, rad);
                r.mat.SetColor("_Color", new Color(r.col.r, r.col.g, r.col.b, 1f - k));
                if (k >= 1f) { Object.Destroy(r.go); Object.Destroy(r.mat); rings.RemoveAt(i); }
            }
        }
    }
}
