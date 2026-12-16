using System.Collections.Generic;
using UnityEngine;

namespace CeyoRush
{
    // Taraftar kosusu: yarista arada bir oyuncunun onunde parlayan kapilar belirir.
    // Hepsinden gecersen bonus taraftar; birini kacirirsan kosu biter.
    public class FanRun
    {
        class Gate { public int idx; public float lat; public GameObject go; public float prevDist; }
        readonly List<Gate> gates = new List<Gate>();
        GameObject root;
        float timer = 22f;
        int passed, total;
        const int GateCount = 5;
        static readonly Color GateCol = new Color(1f, 0.35f, 0.75f);

        public bool Active { get { return gates.Count > 0; } }

        public void Clear()
        {
            if (root != null) Object.Destroy(root);
            root = null;
            gates.Clear();
            timer = Random.Range(18f, 26f);
            passed = 0;
        }

        public void Tick(float dt, bool racing, Game g)
        {
            var p = g.player;
            var tr = g.track;
            if (p == null || tr == null) return;
            if (!racing || p.finished || p.wrecked) { if (Active && (p.finished || !racing)) Clear(); return; }

            if (!Active)
            {
                timer -= dt;
                if (timer <= 0 && p.lap < Game.TotalLaps) Spawn(g);
                return;
            }

            int N = tr.N;
            var gt = gates[0];
            int d = ((gt.idx - p.idx) % N + N) % N;
            float dist = d * Track.Spacing;
            bool crossed = gt.prevDist < 30f && dist > N * Track.Spacing * 0.5f;
            gt.prevDist = dist;
            if (!crossed) { Pulse(); return; }

            float lat = Vector3.Dot(p.pos - tr.P[gt.idx], tr.R[gt.idx]);
            if (Mathf.Abs(lat - gt.lat) < 4.6f)
            {
                passed++;
                FX.Energy(gt.go.transform.position + Vector3.up * 3f, GateCol, 26, 9f);
                Sfx.Play2D(Sfx.Pickup, 0.8f, 1f + passed * 0.08f);
                g.score.FanGate(passed, total);
                Object.Destroy(gt.go);
                gates.RemoveAt(0);
                if (gates.Count == 0)
                {
                    g.score.FanRunDone(total);
                    Clear();
                }
            }
            else
            {
                g.hud.Warn("KAPI KAÇIRILDI  -  TARAFTAR KOŞUSU BİTTİ", new Color(1f, 0.5f, 0.5f), 1.6f);
                Clear();
            }
        }

        void Spawn(Game g)
        {
            Clear();
            var tr = g.track;
            root = new GameObject("TaraftarKosusu");
            total = GateCount;
            int idx = g.player.idx + 90;
            float lat = Random.Range(-5f, 5f);
            var mat = Res.Cached("fanGate", () => Res.Add(new Color(GateCol.r, GateCol.g, GateCol.b, 0.9f)));
            var matSoft = Res.Cached("fanGateSoft", () => Res.Add(new Color(GateCol.r, GateCol.g, GateCol.b, 0.25f)));
            for (int k = 0; k < GateCount; k++)
            {
                int i = tr.Wrap(idx);
                var gate = new Gate { idx = i, lat = lat, prevDist = 999f };
                gate.go = BuildGate(tr.P[i] + tr.R[i] * lat, tr.F[i], mat, matSoft);
                gate.go.transform.SetParent(root.transform, true);
                gates.Add(gate);
                idx += 26;
                lat = Mathf.Clamp(lat + Random.Range(-4.5f, 4.5f), -7f, 7f);
            }
            g.hud.Warn("TARAFTAR KOŞUSU!  KAPILARDAN GEÇ", GateCol, 2f);
        }

        GameObject BuildGate(Vector3 pos, Vector3 fwd, Material mat, Material soft)
        {
            var mb = new MeshBuilder();
            float w = 4.2f, h = 4.6f, t = 0.35f;
            mb.Box(new Vector3(-w, h * 0.5f, 0), new Vector3(t, h, t));
            mb.Box(new Vector3(w, h * 0.5f, 0), new Vector3(t, h, t));
            mb.Box(new Vector3(0, h, 0), new Vector3(w * 2 + t, t, t));
            var go = MeshBuilder.Make("Kapi", mb.ToMesh("fanGate"), mat, null, false, false);
            var mb2 = new MeshBuilder();
            mb2.Box(new Vector3(0, h * 0.5f, 0), new Vector3(w * 2, h, 0.05f));
            MeshBuilder.Make("KapiPerde", mb2.ToMesh("fanGateFill"), soft, go.transform, false, false);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.LookRotation(new Vector3(fwd.x, 0, fwd.z));
            return go;
        }

        void Pulse()
        {
            float s = 1f + Mathf.Sin(Time.time * 6f) * 0.04f;
            for (int i = 0; i < gates.Count; i++) if (gates[i].go != null) gates[i].go.transform.localScale = new Vector3(s, s, 1f);
        }
    }
}
