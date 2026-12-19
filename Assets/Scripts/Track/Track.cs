using System.Collections.Generic;
using UnityEngine;

namespace CeyoRush
{
    // Pist: koselerden (yaricapli) duz + yay seklinde kapali guzergah uretir, esit araliklarla orneklenir.
    public class Track
    {
        public const float Spacing = 2f;
        public const float HalfWidth = 17f;      // asfalt yari genisligi
        public const float CurbWidth = 1.6f;
        public const float WallDist = 30f;       // bariyer merkezden uzaklik
        public const float OffroadDist = HalfWidth + CurbWidth;

        public Vector3[] P;   // merkez noktasi
        public Vector3[] F;   // ileri yonu
        public Vector3[] R;   // sag yonu
        public float[] Curv;  // isaretli egrilik (1/m), + = saga donus
        public float[] Dist;  // baslangictan mesafe
        public int N;
        public float Length;

        public readonly TrackDef def;
        public readonly bool reversed;
        readonly Vector3[] Corners;

        public Track(TrackDef d, bool reverse)
        {
            def = d; reversed = reverse;
            Corners = d.corners;
            var poly = BuildPolyline();
            if (reverse) poly.Reverse();
            Resample(poly);
            // baslangic cizgisi: ilk duzlugun ortasina yakin
            Vector3 startPos = new Vector3(d.start.x, 0, d.start.y);
            int s = NearestGlobal(startPos);
            Rotate(s);
            ComputeFrames();
        }

        List<Vector3> BuildPolyline()
        {
            int n = Corners.Length;
            var pts = new List<Vector3>();
            for (int i = 0; i < n; i++)
            {
                Vector3 pc = new Vector3(Corners[i].x, 0, Corners[i].y);
                Vector3 pa = new Vector3(Corners[(i + n - 1) % n].x, 0, Corners[(i + n - 1) % n].y);
                Vector3 pb = new Vector3(Corners[(i + 1) % n].x, 0, Corners[(i + 1) % n].y);
                float r = Corners[i].z;
                Vector3 d1 = (pa - pc).normalized, d2 = (pb - pc).normalized;
                float ang = Mathf.Acos(Mathf.Clamp(Vector3.Dot(d1, d2), -1f, 1f));
                float tl = r / Mathf.Tan(ang * 0.5f);
                float maxT = Mathf.Min((pa - pc).magnitude, (pb - pc).magnitude) * 0.48f;
                if (tl > maxT) { tl = maxT; r = tl * Mathf.Tan(ang * 0.5f); }
                Vector3 t1 = pc + d1 * tl, t2 = pc + d2 * tl;
                Vector3 bis = (d1 + d2).normalized;
                Vector3 center = pc + bis * (r / Mathf.Sin(ang * 0.5f));
                Vector3 a1 = t1 - center, a2 = t2 - center;
                float start = Mathf.Atan2(a1.z, a1.x), end = Mathf.Atan2(a2.z, a2.x);
                float sweep = Mathf.DeltaAngle(start * Mathf.Rad2Deg, end * Mathf.Rad2Deg) * Mathf.Deg2Rad;
                int steps = Mathf.Max(4, Mathf.CeilToInt(Mathf.Abs(sweep) * r / 1.0f));
                for (int k = 0; k <= steps; k++)
                {
                    float a = start + sweep * k / steps;
                    pts.Add(center + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * r);
                }
            }
            return pts;
        }

        void Resample(List<Vector3> poly)
        {
            var outPts = new List<Vector3>();
            int n = poly.Count;
            float total = 0;
            for (int i = 0; i < n; i++) total += Vector3.Distance(poly[i], poly[(i + 1) % n]);
            int count = Mathf.RoundToInt(total / Spacing);
            float step = total / count;
            float acc = 0; int seg = 0; float segPos = 0;
            Vector3 a = poly[0], b = poly[1 % n];
            float segLen = Vector3.Distance(a, b);
            for (int k = 0; k < count; k++)
            {
                float target = k * step;
                while (acc + segLen < target && seg < n)
                {
                    acc += segLen; seg++;
                    a = poly[seg % n]; b = poly[(seg + 1) % n];
                    segLen = Vector3.Distance(a, b);
                }
                segPos = segLen > 1e-5f ? (target - acc) / segLen : 0;
                outPts.Add(Vector3.Lerp(a, b, segPos));
            }
            P = outPts.ToArray();
            N = P.Length;
            Length = total;
        }

        void Rotate(int s)
        {
            var np = new Vector3[N];
            for (int i = 0; i < N; i++) np[i] = P[(i + s) % N];
            P = np;
        }

        void ComputeFrames()
        {
            F = new Vector3[N]; R = new Vector3[N]; Curv = new float[N]; Dist = new float[N];
            for (int i = 0; i < N; i++)
            {
                Vector3 f = (P[(i + 1) % N] - P[(i + N - 1) % N]).normalized;
                F[i] = f;
                R[i] = Vector3.Cross(Vector3.up, f).normalized;
                Dist[i] = i * (Length / N);
            }
            // egrilik: yumusatilmis yon degisimi
            for (int i = 0; i < N; i++)
            {
                Vector3 f0 = F[(i + N - 3) % N], f1 = F[(i + 3) % N];
                float ang = Vector3.SignedAngle(f0, f1, Vector3.up) * Mathf.Deg2Rad;
                Curv[i] = ang / (6 * Spacing);
            }
        }

        public int Wrap(int i) { i %= N; return i < 0 ? i + N : i; }

        public int NearestGlobal(Vector3 pos)
        {
            int best = 0; float bd = float.MaxValue;
            for (int i = 0; i < P.Length; i++)
            {
                float d = (P[i] - pos).sqrMagnitude;
                if (d < bd) { bd = d; best = i; }
            }
            return best;
        }

        public int Nearest(Vector3 pos, int hint, int window = 24)
        {
            int best = hint; float bd = float.MaxValue;
            for (int k = -window; k <= window; k++)
            {
                int i = Wrap(hint + k);
                float dx = P[i].x - pos.x, dz = P[i].z - pos.z;
                float d = dx * dx + dz * dz;
                if (d < bd) { bd = d; best = i; }
            }
            // cok uzaksa global ara
            if (bd > 60f * 60f) best = NearestGlobal(pos);
            return best;
        }

        public float Lateral(Vector3 pos, int i)
        {
            Vector3 d = pos - P[i]; d.y = 0;
            return Vector3.Dot(d, R[i]);
        }

        public float Along(Vector3 pos, int i)
        {
            Vector3 d = pos - P[i]; d.y = 0;
            return Vector3.Dot(d, F[i]);
        }

        public Vector3 PointAt(int i, float lateral) { i = Wrap(i); return P[i] + R[i] * lateral; }

        // index'ten itibaren 'samples' ornek icindeki en buyuk mutlak egrilik
        public float MaxCurvAhead(int i, int from, int samples)
        {
            float m = 0;
            for (int k = from; k < samples; k += 2)
            {
                float c = Mathf.Abs(Curv[Wrap(i + k)]);
                if (c > m) m = c;
            }
            return m;
        }

        public float SignedCurvAhead(int i, int from, int samples)
        {
            float best = 0;
            for (int k = from; k < samples; k += 2)
            {
                float c = Curv[Wrap(i + k)];
                if (Mathf.Abs(c) > Mathf.Abs(best)) best = c;
            }
            return best;
        }

        // ---------------- Mesh ----------------
        // fizik: zemin kutusu + bariyerin ic yuzunde yuksek gorunmez duvar
        public void BuildColliders(Transform parent)
        {
            var ground = new GameObject("ZeminFizik");
            ground.transform.SetParent(parent, false);
            var gb = ground.AddComponent<BoxCollider>();
            gb.center = new Vector3(0, -0.5f, 0);
            gb.size = new Vector3(6000f, 1f, 6000f);

            var mb = new MeshBuilder();
            const float h = 6f;
            for (int i = 0; i < N; i++)
            {
                int j = (i + 1) % N;
                for (int s = -1; s <= 1; s += 2)
                {
                    float d = (WallDist - 0.3f) * s;
                    Vector3 a = P[i] + R[i] * d, b = P[j] + R[j] * d;
                    Vector3 up = Vector3.up * h, dn = Vector3.down * 0.5f;
                    mb.Quad(a + dn, a + up, b + up, b + dn);
                    mb.Quad(b + dn, b + up, a + up, a + dn);
                }
            }
            var go = new GameObject("BariyerFizik");
            go.transform.SetParent(parent, false);
            var mc = go.AddComponent<MeshCollider>();
            mc.sharedMesh = mb.ToMesh("BariyerFizik");
        }

        public void BuildMeshes(Transform parent)
        {
            var road = new MeshBuilder();
            var curb = new MeshBuilder();
            var side = new MeshBuilder();
            var grass = new MeshBuilder();
            var wall = new MeshBuilder();
            var wallTop = new MeshBuilder();
            var lane = new MeshBuilder();
            var neonA = new MeshBuilder(); var neonB = new MeshBuilder();   // neon seritler: sol camgobegi, sag eflatun
            float y = 0.02f;
            for (int i = 0; i < N; i++)
            {
                int j = (i + 1) % N;
                float v0 = Dist[i] / 10f, v1 = (i + 1) * (Length / N) / 10f;
                float uMax = 2f * HalfWidth / 10f;   // dokuyu yol genisligine gore tekrarla: gercek olcekte, gerilmez
                // asfalt
                Vector3 l0 = P[i] - R[i] * HalfWidth, r0 = P[i] + R[i] * HalfWidth;
                Vector3 l1 = P[j] - R[j] * HalfWidth, r1 = P[j] + R[j] * HalfWidth;
                l0.y = r0.y = l1.y = r1.y = y;
                road.Quad(l0, l1, r1, r0, new Vector2(0, v0), new Vector2(0, v1), new Vector2(uMax, v1), new Vector2(uMax, v0));
                // serit cizgileri: kesikli beyaz (2 serit ayirici) - dokuda cizgi yok artik
                {
                    float dash = Dist[i] % 9f;
                    if (dash < 4.2f)
                        for (int k = -1; k <= 1; k += 2)
                        {
                            float c = k * HalfWidth / 3f;
                            Vector3 a0 = P[i] + R[i] * (c - 0.14f), a1 = P[i] + R[i] * (c + 0.14f), b0 = P[j] + R[j] * (c - 0.14f), b1 = P[j] + R[j] * (c + 0.14f);
                            a0.y = a1.y = b0.y = b1.y = y + 0.012f;
                            lane.Quad(a0, b0, b1, a1);
                        }
                }

                bool corner = Mathf.Abs(Curv[i]) > 0.006f || Mathf.Abs(Curv[j]) > 0.006f;
                for (int s = -1; s <= 1; s += 2)
                {
                    // bordur / kaldirim seridi
                    float a = HalfWidth * s, b = (HalfWidth + CurbWidth) * s;
                    Vector3 p0 = P[i] + R[i] * a, p1 = P[j] + R[j] * a, q0 = P[i] + R[i] * b, q1 = P[j] + R[j] * b;
                    float cy = corner ? 0.06f : 0.04f;
                    p0.y = p1.y = y; q0.y = q1.y = cy;
                    var mb = corner ? curb : side;
                    float cs = corner ? 5f : 2f, cu = corner ? 1f : 0.8f;   // kaldirim dokusu gercek olcekte (2 m), bordur seritleri 5 m
                    float cv0 = Dist[i] / cs, cv1 = (i + 1) * (Length / N) / cs;
                    if (s > 0) mb.Quad(p0, p1, q1, q0, new Vector2(0, cv0), new Vector2(0, cv1), new Vector2(cu, cv1), new Vector2(cu, cv0));
                    else mb.Quad(q0, q1, p1, p0, new Vector2(cu, cv0), new Vector2(cu, cv1), new Vector2(0, cv1), new Vector2(0, cv0));
                    // cim / kacis alani
                    float c0 = (HalfWidth + CurbWidth) * s, c1 = (WallDist - 0.3f) * s;
                    Vector3 g0 = P[i] + R[i] * c0, g1 = P[j] + R[j] * c0, h0 = P[i] + R[i] * c1, h1 = P[j] + R[j] * c1;
                    g0.y = g1.y = cy; h0.y = h1.y = 0.0f;
                    float gv0 = Dist[i] / 8f, gv1 = (i + 1) * (Length / N) / 8f;
                    if (s > 0) grass.Quad(g0, g1, h1, h0, new Vector2(0, gv0), new Vector2(0, gv1), new Vector2(1, gv1), new Vector2(1, gv0));
                    else grass.Quad(h0, h1, g1, g0, new Vector2(1, gv0), new Vector2(1, gv1), new Vector2(0, gv1), new Vector2(0, gv0));
                    // neon seritler: yol kenarinda yere yatik cizgi + bariyerin ic yuzunde parlayan serit
                    {
                        var nb = s < 0 ? neonA : neonB;
                        float e0 = (HalfWidth - 0.75f) * s, e1 = (HalfWidth - 0.25f) * s;
                        Vector3 n0 = P[i] + R[i] * e0, n1 = P[j] + R[j] * e0, m0 = P[i] + R[i] * e1, m1 = P[j] + R[j] * e1;
                        n0.y = n1.y = m0.y = m1.y = 0.045f;
                        if (s > 0) nb.Quad(n0, n1, m1, m0); else nb.Quad(m0, m1, n1, n0);
                        float wx = (WallDist - 0.38f) * s;
                        Vector3 w0 = P[i] + R[i] * wx, w1 = P[j] + R[j] * wx;
                        Vector3 lo = Vector3.up * 0.42f, hi = Vector3.up * 0.78f;
                        if (s < 0) nb.Quad(w0 + lo, w0 + hi, w1 + hi, w1 + lo); else nb.Quad(w1 + lo, w1 + hi, w0 + hi, w0 + lo);
                    }
                    // bariyer (beton duvar)
                    float wi = (WallDist - 0.3f) * s, wo = (WallDist + 0.35f) * s;
                    float wh = 1.15f;
                    Vector3 i0 = P[i] + R[i] * wi, i1 = P[j] + R[j] * wi, o0 = P[i] + R[i] * wo, o1 = P[j] + R[j] * wo;
                    float wv0 = Dist[i] / 1.6f, wv1 = (i + 1) * (Length / N) / 1.6f;
                    Vector3 up = Vector3.up * wh;
                    if (s < 0)
                    {
                        wall.Quad(i0, i0 + up, i1 + up, i1, new Vector2(wv0, 0), new Vector2(wv0, 1), new Vector2(wv1, 1), new Vector2(wv1, 0));
                        wall.Quad(o1, o1 + up, o0 + up, o0, new Vector2(wv1, 0), new Vector2(wv1, 1), new Vector2(wv0, 1), new Vector2(wv0, 0));
                        wallTop.Quad(i0 + up, o0 + up, o1 + up, i1 + up);
                    }
                    else
                    {
                        wall.Quad(i1, i1 + up, i0 + up, i0, new Vector2(wv1, 0), new Vector2(wv1, 1), new Vector2(wv0, 1), new Vector2(wv0, 0));
                        wall.Quad(o0, o0 + up, o1 + up, o1, new Vector2(wv0, 0), new Vector2(wv0, 1), new Vector2(wv1, 1), new Vector2(wv1, 0));
                        wallTop.Quad(o0 + up, i0 + up, i1 + up, o1 + up);
                    }
                }
            }
            float wet = def != null && def.theme != null ? def.theme.wet : 0f;
            // her pistin kendi asfalt dokusu (Poly Haven CC0); yoksa ortak asfalt
            Texture2D roadTex = Res.Road, roadNrm = Res.RoadN;
            if (def != null)
            {
                string key = def.name == "LİMAN" ? "liman" : def.name == "SANAYİ" ? "sanayi" : def.name == "SAHİL YOLU" ? "sahil" : def.name == "OTOBAN GECE" ? "otoban" : null;
                if (key != null)
                {
                    var rt = Resources.Load<Texture2D>("Tex/road_" + key);
                    if (rt != null) { roadTex = rt; roadNrm = Resources.Load<Texture2D>("Tex/road_" + key + "_n"); }
                }
            }
            var roadMat = Res.LitN(Color.Lerp(Color.white, new Color(0.62f, 0.64f, 0.7f), wet), 0.55f + wet * 0.4f, roadTex, roadNrm, Mathf.Lerp(1f, 0.45f, wet));
            roadMat.SetFloat("_ReflAmt", Mathf.Clamp01(0.4f + wet * 0.7f));   // kuru pistte de yansima var, islakta guclu
            road.Build("Yol", roadMat, parent, false, true);
            var laneMat = Res.Lit(new Color(0.92f, 0.92f, 0.9f), 0.5f); laneMat.SetFloat("_ReflAmt", 0.35f);
            lane.Build("SeritCizgisi", laneMat, parent, false, true);
            float rA = Mathf.Clamp01(0.3f + wet * 0.5f);
            var curbMat = Res.Lit(Color.white, 0.6f + wet * 0.3f, 0f, Res.Curb); curbMat.SetFloat("_ReflAmt", rA);
            var sideMat = Res.LitN(new Color(0.9f, 0.9f, 0.9f), 0.55f + wet * 0.4f, Res.Sidewalk, Res.SidewalkN); sideMat.SetFloat("_ReflAmt", rA);
            curb.Build("Bordur", curbMat, parent, false, true);
            side.Build("Kaldirim", sideMat, parent, false, true);
            grass.Build("Cim", Res.Lit(Color.white, 0.1f, 0f, Res.Grass), parent, false, true);
            wall.Build("Bariyer", Res.BarrierN != null ? Res.LitN(Color.white, 0.5f, Res.Barrier, Res.BarrierN) : Res.Lit(Color.white, 0.3f, 0f, Res.Barrier), parent, true, true);
            {
                var th = def != null ? def.theme : null;
                bool nightT = th != null && th.night;
                float k = nightT ? 3.2f : 1.3f;
                Color ca = th != null && th.neon != null && th.neon.Length > 0 ? th.neon[0] : new Color(0.1f, 0.85f, 1f);
                Color cb = th != null && th.neon != null && th.neon.Length > 1 ? th.neon[1] : new Color(1f, 0.2f, 0.75f);
                neonA.Build("NeonSol", Res.Add(new Color(ca.r, ca.g, ca.b, 1f) * k), parent, false, false);
                neonB.Build("NeonSag", Res.Add(new Color(cb.r, cb.g, cb.b, 1f) * k), parent, false, false);
            }
            wallTop.Build("BariyerUst", Res.Lit(new Color(0.55f, 0.55f, 0.53f), 0.2f), parent, false, true);

            // baslangic / bitis cizgisi (damali)
            var chk = new MeshBuilder();
            {
                Vector3 a = P[0] - R[0] * HalfWidth - F[0] * 1.5f, b = P[0] + R[0] * HalfWidth - F[0] * 1.5f;
                Vector3 c = P[0] + R[0] * HalfWidth + F[0] * 1.5f, d = P[0] - R[0] * HalfWidth + F[0] * 1.5f;
                a.y = b.y = c.y = d.y = 0.035f;
                chk.Quad(a, d, c, b, new Vector2(0, 0), new Vector2(0, 0.75f), new Vector2(6, 0.75f), new Vector2(6, 0));
            }
            chk.Build("BitisCizgisi", Res.Lit(Color.white, 0.4f, 0f, Res.Checker), parent, false, true);
        }
    }
}
