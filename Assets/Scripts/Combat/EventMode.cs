using System.Collections.Generic;
using UnityEngine;

namespace CeyoRush
{
    // Etkinlik turleri (Blur'daki gibi): 0 YARIS, 1 KONTROL NOKTASI (sureye karsi), 2 YIKIM (hedefleri vur).
    // Ayrica her modda yolda taraftar simgeleri belirir; uzerinden gecince taraftar kazandirir.
    public class EventMode
    {
        public const int Race = 0, Checkpoint = 1, Destruction = 2;
        public static readonly string[] Names = { "YARIŞ", "KONTROL NOKTASI", "YIKIM" };

        public int mode;
        public float timeLeft;
        public int score, target, gatesPassed;
        public bool ended;
        public bool Timed { get { return mode != Race; } }

        class Item { public int idx; public float lat; public GameObject go; public bool alive = true; public float prev; public float phase; }
        readonly List<Item> gates = new List<Item>();
        readonly List<Item> targets = new List<Item>();
        readonly List<Item> icons = new List<Item>();
        GameObject root;
        int nextGate;
        float iconRespawn;

        static readonly Color GateCol = new Color(0.3f, 0.9f, 1f);
        static readonly Color TargetCol = new Color(1f, 0.5f, 0.1f);
        static readonly Color IconCol = new Color(1f, 0.4f, 0.8f);

        public void Clear()
        {
            if (root != null) Object.Destroy(root);
            root = null; gates.Clear(); targets.Clear(); icons.Clear();
            mode = Race; ended = false; score = 0; gatesPassed = 0; nextGate = 0; timeLeft = 0; target = 0; iconRespawn = 0;
        }

        // Yaris baslarken cagrilir (pist yuklenmis olmali).
        public void Setup(Game g, RaceConfig cfg)
        {
            Clear();
            mode = cfg != null ? cfg.mode : Race;
            var tr = g.track;
            root = new GameObject("Etkinlik");
            if (mode == Checkpoint)
            {
                timeLeft = 24f;
                target = 0;
                float step = 128f;
                int count = Mathf.Max(8, Mathf.FloorToInt(tr.Length / step));
                var mat = Res.Cached("cpGate", () => Res.Add(new Color(GateCol.r, GateCol.g, GateCol.b, 0.95f)));
                var soft = Res.Cached("cpGateSoft", () => Res.Add(new Color(GateCol.r, GateCol.g, GateCol.b, 0.18f)));
                for (int k = 1; k <= count; k++)
                {
                    int i = tr.Wrap(Mathf.RoundToInt(k * step / Track.Spacing));
                    var it = new Item { idx = i, prev = 999f };
                    it.go = BuildGate(tr.P[i], tr.F[i], mat, soft);
                    it.go.transform.SetParent(root.transform, true);
                    gates.Add(it);
                }
            }
            else if (mode == Destruction)
            {
                timeLeft = 100f;
                target = cfg.laps >= 3 ? 16 : 12;
                var mat = Res.Cached("dxTarget", () => Res.Add(new Color(TargetCol.r * 1.2f, TargetCol.g * 1.2f, TargetCol.b, 0.95f), Res.Glow));
                float step = 70f;
                int count = Mathf.FloorToInt(tr.Length / step);
                var rnd = new System.Random(tr.N * 7 + 3);
                for (int k = 1; k <= count; k++)
                {
                    int i = tr.Wrap(Mathf.RoundToInt(k * step / Track.Spacing));
                    var it = new Item { idx = i, lat = (float)(rnd.NextDouble() * 22.0 - 11.0), phase = (float)rnd.NextDouble() * 6f };
                    it.go = BuildTarget(tr.P[i] + tr.R[i] * it.lat + Vector3.up * 1.7f, mat);
                    it.go.transform.SetParent(root.transform, true);
                    targets.Add(it);
                }
            }
            // taraftar simgeleri: her modda
            {
                var mat = Res.Cached("fanIcon", () => Res.Add(new Color(IconCol.r * 1.3f, IconCol.g * 1.3f, IconCol.b * 1.3f, 0.95f), Res.Glow));
                float step = 215f;
                int count = Mathf.FloorToInt(tr.Length / step);
                var rnd = new System.Random(tr.N * 13 + 5);
                for (int k = 0; k < count; k++)
                {
                    int i = tr.Wrap(Mathf.RoundToInt((k + 0.5f) * step / Track.Spacing));
                    var it = new Item { idx = i, lat = (float)(rnd.NextDouble() * 20.0 - 10.0), phase = (float)rnd.NextDouble() * 6f };
                    it.go = BuildIcon(tr.P[i] + tr.R[i] * it.lat + Vector3.up * 1.5f, mat);
                    it.go.transform.SetParent(root.transform, true);
                    icons.Add(it);
                }
            }
        }

        public void Tick(float dt, bool racing, Game g)
        {
            var p = g.player;
            if (p == null || root == null) return;
            float t = Time.time;
            // simgeler/hedefler hep doner ve suzulur
            Spin(targets, t, 1.4f); Spin(icons, t, 2.2f);
            if (!racing || ended || p.finished) return;

            // taraftar simgeleri
            for (int i = 0; i < icons.Count; i++)
            {
                var it = icons[i];
                if (!it.alive) continue;
                if (NearPlayer(p, it.go.transform.position, 3.2f))
                {
                    it.alive = false; it.go.SetActive(false);
                    FX.Energy(it.go.transform.position, IconCol, 22, 8f);
                    Sfx.Play2D(Sfx.Pickup, 0.8f, 1.35f);
                    g.score.FanIcon();
                }
            }
            iconRespawn -= dt;
            if (iconRespawn <= 0)
            {
                iconRespawn = 20f;
                // geride kalan (oyuncunun gerisindeki) simgeleri yeniden dogur
                foreach (var it in icons)
                {
                    if (it.alive) continue;
                    int d = ((it.idx - p.idx) % g.track.N + g.track.N) % g.track.N;
                    if (d > g.track.N * 0.3f && d < g.track.N * 0.7f) { it.alive = true; it.go.SetActive(true); }
                }
            }

            if (mode == Checkpoint) TickCheckpoint(dt, g, p);
            else if (mode == Destruction) TickDestruction(dt, g, p);
        }

        void TickCheckpoint(float dt, Game g, Car p)
        {
            timeLeft -= dt;
            var tr = g.track;
            if (nextGate < gates.Count)
            {
                var gt = gates[nextGate];
                float along = tr.Along(p.pos, gt.idx);
                int d = ((gt.idx - p.idx) % tr.N + tr.N) % tr.N;
                bool near = d < 40 || d > tr.N - 40;
                if (near && gt.prev < 0 && along >= 0 && Mathf.Abs(tr.Lateral(p.pos, gt.idx)) < Track.HalfWidth + 2f)
                {
                    gatesPassed++; nextGate++;
                    float add = 3.6f;
                    timeLeft += add;
                    FX.Energy(gt.go.transform.position + Vector3.up * 2f, GateCol, 26, 9f);
                    Sfx.Play2D(Sfx.Pickup, 0.9f, 1f + Mathf.Min(0.5f, gatesPassed * 0.03f));
                    g.hud.Warn("KONTROL NOKTASI  +" + add.ToString("0.0") + " SN", GateCol, 1.1f);
                    g.score.CheckpointPassed(gatesPassed);
                    gt.go.SetActive(false);
                }
                else if (near) gt.prev = along;
                else gt.prev = -1f;
            }
            else
            {
                // tum kapilar gecildi, bir sonraki tura gec: kapilari yeniden ac
                nextGate = 0; foreach (var it in gates) { it.go.SetActive(true); it.prev = -1f; }
            }
            if (nextGate < gates.Count) { var cur = gates[nextGate]; if (cur.prev == 999f) cur.prev = -1f; PulseGate(cur, Time.time); }
            if (timeLeft <= 0) { timeLeft = 0; ended = true; g.EndEvent(false); }
        }

        void TickDestruction(float dt, Game g, Car p)
        {
            timeLeft -= dt;
            foreach (var it in targets)
            {
                if (!it.alive) continue;
                if (NearPlayer(p, it.go.transform.position, 3.4f)) Destroy(it, g, 1);
            }
            if (timeLeft <= 0) { timeLeft = 0; ended = true; g.EndEvent(score >= target); }
        }

        // Guclerin rakibe isabeti de hedef sayilir.
        public void OnWeaponHit(Game g)
        {
            if (mode != Destruction || ended) return;
            score++; timeLeft += 1.5f;
        }

        void Destroy(Item it, Game g, int pts)
        {
            it.alive = false; it.go.SetActive(false);
            FX.Explosion(it.go.transform.position, 0.8f);
            Sfx.Play2D(Sfx.Pickup, 1f, 0.7f);
            score += pts; timeLeft += 1.5f;
            g.score.TargetDestroyed(score);
            g.cam.Kick(0.5f);
        }

        static bool NearPlayer(Car p, Vector3 pos, float r)
        {
            Vector3 d = p.pos - pos;
            return d.x * d.x + d.z * d.z < r * r && Mathf.Abs(d.y) < 4f;
        }

        void Spin(List<Item> list, float t, float spd)
        {
            foreach (var it in list)
            {
                if (!it.alive || it.go == null) continue;
                var tf = it.go.transform;
                tf.rotation = Quaternion.Euler(0, t * 90f * spd + it.phase * 57f, 0);
            }
        }

        void PulseGate(Item it, float t)
        {
            float s = 1f + Mathf.Sin(t * 8f) * 0.05f;
            it.go.transform.localScale = new Vector3(s, 1f, s);
        }

        GameObject BuildGate(Vector3 pos, Vector3 fwd, Material mat, Material soft)
        {
            var mb = new MeshBuilder();
            float w = Track.HalfWidth + 1.5f, h = 7.5f, t = 0.55f;
            mb.Box(new Vector3(-w, h * 0.5f, 0), new Vector3(t, h, t));
            mb.Box(new Vector3(w, h * 0.5f, 0), new Vector3(t, h, t));
            mb.Box(new Vector3(0, h, 0), new Vector3(w * 2 + t, t, t));
            var go = MeshBuilder.Make("KontrolKapisi", mb.ToMesh("cpGate"), mat, null, false, false);
            var mb2 = new MeshBuilder();
            mb2.Box(new Vector3(0, h * 0.5f, 0), new Vector3(w * 2, h, 0.05f));
            MeshBuilder.Make("KapiPerde", mb2.ToMesh("cpGateFill"), soft, go.transform, false, false);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.LookRotation(new Vector3(fwd.x, 0, fwd.z));
            return go;
        }

        GameObject BuildTarget(Vector3 pos, Material mat)
        {
            var mb = new MeshBuilder();
            mb.Box(Vector3.zero, new Vector3(1.5f, 1.5f, 1.5f), Quaternion.Euler(45, 0, 45));
            mb.Box(Vector3.zero, new Vector3(1.0f, 2.4f, 1.0f), Quaternion.Euler(0, 45, 0));
            var go = MeshBuilder.Make("YikimHedefi", mb.ToMesh("dxTarget"), mat, null, false, false);
            go.transform.position = pos;
            return go;
        }

        GameObject BuildIcon(Vector3 pos, Material mat)
        {
            var mb = new MeshBuilder();
            mb.Box(Vector3.zero, new Vector3(0.9f, 0.9f, 0.9f), Quaternion.Euler(45, 45, 0));
            mb.Torus(Matrix4x4.TRS(Vector3.zero, Quaternion.Euler(90, 0, 0), Vector3.one), 1.0f, 0.07f, 24, 6);
            var go = MeshBuilder.Make("TaraftarSimgesi", mb.ToMesh("fanIcon"), mat, null, false, false);
            go.transform.position = pos;
            return go;
        }
    }
}
