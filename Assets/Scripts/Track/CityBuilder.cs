using System.Collections.Generic;
using UnityEngine;

namespace CeyoRush
{
    // Sehir cevresi: binalar, kopruler, sokak lambalari, viraj oklari, agaclar, vinçler, tribun, start isiklari.
    public class CityBuilder
    {
        readonly Track track;
        readonly Transform root;
        readonly Theme th;
        System.Random rnd = new System.Random(1234);
        float minX, maxX, minZ, maxZ;
        readonly List<Vector4> placed = new List<Vector4>();
        public Material[] startLights = new Material[5];
        public List<Material> blinkers = new List<Material>();
        public List<Vector3> lampPositions = new List<Vector3>();

        public CityBuilder(Track t, Transform parent)
        {
            track = t; root = parent;
            th = t.def != null && t.def.theme != null ? t.def.theme : new Theme { neon = new Color[0] };
            minX = minZ = float.MaxValue; maxX = maxZ = float.MinValue;
            for (int i = 0; i < t.N; i++)
            {
                minX = Mathf.Min(minX, t.P[i].x); maxX = Mathf.Max(maxX, t.P[i].x);
                minZ = Mathf.Min(minZ, t.P[i].z); maxZ = Mathf.Max(maxZ, t.P[i].z);
            }
        }

        bool Free(Vector3 p, float half)
        {
            foreach (var q in placed)
                if (Mathf.Abs(q.x - p.x) < (q.w + half) * 0.9f && Mathf.Abs(q.z - p.z) < (q.w + half) * 0.9f) return false;
            return true;
        }

        float R01() { return (float)rnd.NextDouble(); }
        float Range(float a, float b) { return a + (b - a) * R01(); }

        float DistToTrack(Vector3 p)
        {
            float best = float.MaxValue;
            for (int i = 0; i < track.N; i += 3)
            {
                float dx = track.P[i].x - p.x, dz = track.P[i].z - p.z;
                float d = dx * dx + dz * dz;
                if (d < best) best = d;
            }
            return Mathf.Sqrt(best);
        }

        public void Build()
        {
            Ground();
            if (!string.IsNullOrEmpty(th.scan) && ScanScene.Build(th.scan, th.scanTint, root))
            {
                Lamps(); Chevrons(); StartArea(); Props();
                return;
            }
            Ramps();
            if (th.coast) Sea();
            if (th.docks) Containers();
            if (th.industry) Industry();
            Buildings();
            Lamps();
            Bridges();
            Chevrons();
            Trees();
            if (th.cranes) Cranes();
            if (th.highway) Gantries();
            StartArea();
            Props();
            Billboards();
        }

        // Atlayis rampalari: duz bolumlerde, yolun ortasinda 18 m, 9 derece. Inis dumduz yola olur.
        void Ramps()
        {
            if (th.ramps == null || th.ramps.Length == 0) return;
            var mb = new MeshBuilder(); var strip = new MeshBuilder();
            int n = track.N;
            const float L = 18f, Wd = 13f, T = 0.9f, deg = 9f;
            foreach (float f in th.ramps)
            {
                int i0 = Mathf.Clamp(Mathf.RoundToInt(f * n), 0, n - 1), found = -1;
                for (int s = 0; s < n / 8 && found < 0; s++)
                {
                    int i = track.Wrap(i0 + s), ok = 0;
                    for (int k = -12; k <= 12; k++) if (Mathf.Abs(track.Curv[track.Wrap(i + k)]) < 0.003f) ok++;
                    if (ok == 25) found = i;
                }
                if (found < 0) continue;
                Vector3 p = track.P[found], fw = track.F[found]; fw.y = 0; fw.Normalize();
                Quaternion rot = Quaternion.LookRotation(fw, Vector3.up) * Quaternion.Euler(-deg, 0, 0);
                Vector3 topCenter = p + fw * (L * 0.5f * Mathf.Cos(deg * Mathf.Deg2Rad)) + Vector3.up * (L * 0.5f * Mathf.Sin(deg * Mathf.Deg2Rad));
                Vector3 center = topCenter - rot * Vector3.up * (T * 0.5f);
                mb.Box(center, new Vector3(Wd, T, L), rot, 0.25f, true, false);
                // kenarlarda parlak seritler ve uc cizgisi
                foreach (float sd in new[] { -1f, 1f })
                    strip.Box(topCenter + rot * (new Vector3(sd * (Wd * 0.5f - 0.25f), 0.03f, 0f) - Vector3.up * (T * 0.5f) + Vector3.up * (T * 0.5f)), new Vector3(0.4f, 0.06f, L), rot, 0f, true, false);
                strip.Box(topCenter + rot * new Vector3(0, 0.03f, L * 0.5f - 0.25f), new Vector3(Wd, 0.06f, 0.5f), rot, 0f, true, false);
                var col = new GameObject("RampaCarpisma");
                col.transform.SetParent(root, false);
                col.transform.position = center; col.transform.rotation = rot;
                col.AddComponent<BoxCollider>().size = new Vector3(Wd, T, L);
            }
            mb.Build("Rampalar", Res.Lit(new Color(0.22f, 0.23f, 0.26f), 0.35f, 0f, Res.Concrete), root, true, true);
            Color neonC = th.neon != null && th.neon.Length > 0 ? th.neon[0] : new Color(1f, 0.6f, 0.1f);
            strip.Build("RampaSeritleri", Res.Emissive(Color.white, neonC * 2.5f), root, false, false);
        }

        void Ground()
        {
            var mb = new MeshBuilder();
            float m = th.coast ? 140f : 700f;
            float x0 = minX - m, x1 = maxX + m, z0 = minZ - m, z1 = maxZ + m;
            if (th.coast) z0 = minZ - 70f; // guney kiyisi denize bakar
            mb.Quad(new Vector3(x0, -0.03f, z0), new Vector3(x0, -0.03f, z1), new Vector3(x1, -0.03f, z1), new Vector3(x1, -0.03f, z0),
                new Vector2(x0 / 12f, z0 / 12f), new Vector2(x0 / 12f, z1 / 12f), new Vector2(x1 / 12f, z1 / 12f), new Vector2(x1 / 12f, z0 / 12f));
            Color g = th.groundTint * Color.Lerp(Color.white, new Color(0.7f, 0.72f, 0.78f), th.wet);
            var gMat = Res.Lit(g, 0.45f + th.wet * 0.4f, 0f, Res.Ground); gMat.SetFloat("_ReflAmt", Mathf.Clamp01(0.04f + th.wet * 0.15f));
            mb.Build("Zemin", gMat, root, false, true);
        }

        void Sea()
        {
            var mb = new MeshBuilder();
            float s = 4000;
            mb.Quad(new Vector3(-s, -1.2f, -s), new Vector3(-s, -1.2f, s), new Vector3(s, -1.2f, s), new Vector3(s, -1.2f, -s));
            mb.Build("Deniz", Res.Lit(new Color(0.06f, 0.16f, 0.22f), 0.97f, 0.1f), root, false, true);
            // kiyi seridi (kum)
            var sand = new MeshBuilder();
            float w = 26f, z = minZ - 70f;
            sand.Quad(new Vector3(minX - 140, -0.6f, z - w), new Vector3(minX - 140, -0.02f, z), new Vector3(maxX + 140, -0.02f, z), new Vector3(maxX + 140, -0.6f, z - w));
            sand.Build("Kiyi", Res.Lit(new Color(0.75f, 0.66f, 0.5f), 0.15f), root, false, true);
        }

        // Liman: renkli konteyner yiginlari (kose renkli tek mesh)
        void Containers()
        {
            var mb = new MeshBuilder();
            Color[] cc = { new Color(0.75f, 0.18f, 0.1f, 0.3f), new Color(0.1f, 0.35f, 0.7f, 0.3f), new Color(0.15f, 0.55f, 0.3f, 0.3f),
                           new Color(0.85f, 0.6f, 0.1f, 0.3f), new Color(0.55f, 0.55f, 0.58f, 0.3f), new Color(0.6f, 0.25f, 0.45f, 0.3f) };
            for (int k = 0; k < 140; k++)
            {
                int i = rnd.Next(track.N);
                int sd = R01() < 0.5f ? -1 : 1;
                Vector3 p = track.P[i] + track.R[i] * sd * Range(Track.WallDist + 12f, Track.WallDist + 70f);
                if (DistToTrack(p) < Track.WallDist + 10f || !Free(p, 9f)) continue;
                placed.Add(new Vector4(p.x, 0, p.z, 9f));
                Quaternion rot = Quaternion.LookRotation(track.F[i]);
                int rows = 1 + rnd.Next(3), cols = 1 + rnd.Next(3);
                for (int a = 0; a < cols; a++)
                    for (int b = 0; b < 2; b++)
                    {
                        int h = 1 + rnd.Next(rows + 1);
                        for (int y = 0; y < h; y++)
                        {
                            mb.color = cc[rnd.Next(cc.Length)] * Range(0.8f, 1.1f);
                            Vector3 o = rot * new Vector3((a - (cols - 1) * 0.5f) * 2.7f, 1.3f + y * 2.62f, (b - 0.5f) * 12.4f);
                            mb.Box(Matrix4x4.TRS(p + o, rot, Vector3.one), new Vector3(2.5f, 2.6f, 12.2f), 0f, true, false);
                        }
                    }
            }
            mb.Build("Konteynerler", new Material(Res.SurfaceVCSh), root, true, true);
        }

        // Sanayi: depolama tanklari, bacalar
        void Industry()
        {
            var tanks = new MeshBuilder();
            var stacks = new MeshBuilder();
            var tips = new MeshBuilder();
            for (int k = 0; k < 70; k++)
            {
                int i = rnd.Next(track.N);
                int sd = R01() < 0.5f ? -1 : 1;
                Vector3 p = track.P[i] + track.R[i] * sd * Range(Track.WallDist + 18f, Track.WallDist + 90f);
                float r = Range(6f, 12f);
                if (DistToTrack(p) < Track.WallDist + r + 6f || !Free(p, r)) continue;
                placed.Add(new Vector4(p.x, 0, p.z, r));
                if (R01() < 0.65f)
                {
                    float h = Range(10f, 22f);
                    tanks.Cylinder(Matrix4x4.TRS(p + Vector3.up * h * 0.5f, Quaternion.identity, Vector3.one), r, r, h, 20, true);
                    tanks.Sphere(Matrix4x4.TRS(p + Vector3.up * h, Quaternion.identity, new Vector3(1, 0.25f, 1)), r, 16, 6);
                }
                else
                {
                    float h = Range(45f, 85f);
                    stacks.Cylinder(Matrix4x4.TRS(p + Vector3.up * h * 0.5f, Quaternion.identity, Vector3.one), 3.4f, 2.2f, h, 14, false);
                    for (float y = h * 0.6f; y < h; y += 6f)
                        tips.Cylinder(Matrix4x4.TRS(p + Vector3.up * y, Quaternion.identity, Vector3.one), 2.6f, 2.6f, 1.2f, 14, false);
                    blinkTops.Add(p + Vector3.up * (h + 0.8f));
                }
            }
            tanks.Build("Tanklar", Res.Lit(new Color(0.62f, 0.64f, 0.66f), 0.55f, 0.6f), root, true, true);
            stacks.Build("Bacalar", Res.Lit(new Color(0.42f, 0.36f, 0.33f), 0.2f, 0f, Res.Concrete), root, true, true);
            tips.Build("BacaSeritleri", Res.Lit(new Color(0.8f, 0.15f, 0.1f), 0.3f), root, false, true);
        }

        // Otoyol: yol ustu isikli tabela kopruleri
        void Gantries()
        {
            var frame = new MeshBuilder();
            var signs = new MeshBuilder();
            int step = Mathf.RoundToInt(380f / Track.Spacing);
            for (int i = step / 2; i < track.N - 40; i += step)
            {
                int j = i;
                for (int k = 0; k < 60 && Mathf.Abs(track.Curv[j]) > 0.003f; k++) j = track.Wrap(j + 2);
                Vector3 c = track.P[j], r = track.R[j], f = track.F[j];
                Quaternion rot = Quaternion.LookRotation(f);
                float hw = Track.WallDist + 0.8f, h = 8.5f;
                frame.Box(Matrix4x4.TRS(c + r * hw + Vector3.up * h * 0.5f, rot, Vector3.one), new Vector3(0.6f, h, 0.6f), 0f, true, false);
                frame.Box(Matrix4x4.TRS(c - r * hw + Vector3.up * h * 0.5f, rot, Vector3.one), new Vector3(0.6f, h, 0.6f), 0f, true, false);
                frame.Box(Matrix4x4.TRS(c + Vector3.up * h, rot, Vector3.one), new Vector3(hw * 2 + 0.6f, 0.9f, 0.9f), 0f, true, true);
                for (int sgn = -1; sgn <= 1; sgn += 2)
                {
                    Vector3 sc = c + r * sgn * 7f + Vector3.up * (h - 2.1f) - f * 0.5f;
                    float w = 9f, hh = 3f;
                    Vector3 bl = sc - r * w * 0.5f - Vector3.up * hh * 0.5f;
                    signs.Quad(bl, bl + Vector3.up * hh, bl + Vector3.up * hh + r * w, bl + r * w);
                }
            }
            frame.Build("TabelaKopruleri", Res.Lit(new Color(0.3f, 0.32f, 0.34f), 0.5f, 0.6f), root, true, true);
            signs.Build("Tabelalar", Res.Emissive(new Color(0.05f, 0.3f, 0.15f), new Color(0.2f, 1.1f, 0.5f)), root, false, false);
        }

        void Buildings()
        {
            var facades = new MeshBuilder[4];
            for (int i = 0; i < 4; i++) facades[i] = new MeshBuilder();
            var roofs = new MeshBuilder();
            var neonB = new MeshBuilder[th.neon != null ? th.neon.Length : 0];
            for (int i = 0; i < neonB.Length; i++) neonB[i] = new MeshBuilder();
            for (float x = minX - 260; x <= maxX + 260; x += 34)
                for (float z = minZ - 260; z <= maxZ + 260; z += 34)
                {
                    if (R01() > th.buildingDensity) continue;
                    Vector3 p = new Vector3(x + Range(-8, 8), 0, z + Range(-8, 8));
                    float d = DistToTrack(p);
                    if (d < 46 || d > 260) continue;
                    if (th.coast && p.z < minZ - 60f) continue;
                    if (d > 120 && R01() < 0.35f) continue;
                    float w = Range(16, 28), dep = Range(16, 28);
                    int ni = track.NearestGlobal(p);
                    float yaw = Mathf.Atan2(track.F[ni].x, track.F[ni].z) * Mathf.Rad2Deg;
                    // ayak izi pistle carpismasin
                    float half = Mathf.Max(w, dep) * 0.72f;
                    if (d - half < 34) continue;
                    if (!Free(p, half)) continue;
                    placed.Add(new Vector4(p.x, 0, p.z, half));
                    float far = Mathf.InverseLerp(40, 260, d);
                    float h = (Range(12, 26) + far * Range(10, 70) + (R01() < 0.08f ? 60 : 0)) * th.buildingHeight;
                    int v = R01() < 0.3f + far * 0.4f ? 2 : (R01() < 0.5f ? 0 : (R01() < 0.5f ? 1 : 3));
                    Quaternion rot = Quaternion.Euler(0, yaw, 0);
                    facades[v].Box(Matrix4x4.TRS(p + Vector3.up * h * 0.5f, rot, Vector3.one), new Vector3(w, h, dep), 16f, false, false);
                    roofs.Box(Matrix4x4.TRS(p + Vector3.up * (h + 0.4f), rot, Vector3.one), new Vector3(w + 0.6f, 0.8f, dep + 0.6f), 0f, true, false);
                    // cati ustu ekipman
                    if (R01() < 0.6f)
                        roofs.Box(Matrix4x4.TRS(p + rot * new Vector3(Range(-w * 0.25f, w * 0.25f), h + 2f, Range(-dep * 0.25f, dep * 0.25f)), rot, Vector3.one), new Vector3(Range(3, 7), 3.2f, Range(3, 7)), 0f, true, false);
                    // ikinci kat kademe
                    if (h > 40 && R01() < 0.5f)
                    {
                        float h2 = Range(8, 24);
                        facades[v].Box(Matrix4x4.TRS(p + Vector3.up * (h + h2 * 0.5f), rot, Vector3.one), new Vector3(w * 0.6f, h2, dep * 0.6f), 16f, false, false);
                        roofs.Box(Matrix4x4.TRS(p + Vector3.up * (h + h2 + 0.3f), rot, Vector3.one), new Vector3(w * 0.6f + 0.4f, 0.6f, dep * 0.6f + 0.4f), 0f, true, false);
                    }
                    // neon tabela: pist tarafindaki yuzde dikey/yatay parlak panel
                    if (neonB.Length > 0 && d < 150 && R01() < th.neonDensity * 0.7f)
                    {
                        Vector3 toT = track.P[ni] - p; toT.y = 0; toT.Normalize();
                        // pist tarafindaki yuze en yakin eksen
                        Vector3 fx = rot * Vector3.right, fz = rot * Vector3.forward;
                        Vector3 nrm; float ext; Vector3 tang; float tw;
                        if (Mathf.Abs(Vector3.Dot(toT, fx)) > Mathf.Abs(Vector3.Dot(toT, fz))) { nrm = fx * Mathf.Sign(Vector3.Dot(toT, fx)); ext = w * 0.5f; tang = fz; tw = dep; }
                        else { nrm = fz * Mathf.Sign(Vector3.Dot(toT, fz)); ext = dep * 0.5f; tang = fx; tw = w; }
                        var nb = neonB[rnd.Next(neonB.Length)];
                        Vector3 fc = p + nrm * (ext + 0.15f);
                        if (R01() < 0.5f)
                        {   // dikey tabela
                            float sh = Mathf.Min(h * 0.6f, Range(8, 18)), sw = Range(1.6f, 2.6f);
                            Vector3 c0 = fc + tang * Range(-tw * 0.3f, tw * 0.3f) + Vector3.up * Range(4f, Mathf.Max(4.5f, h - sh - 2f));
                            nb.Quad(c0 - tang * sw * 0.5f, c0 - tang * sw * 0.5f + Vector3.up * sh, c0 + tang * sw * 0.5f + Vector3.up * sh, c0 + tang * sw * 0.5f);
                            nb.Quad(c0 + tang * sw * 0.5f, c0 + tang * sw * 0.5f + Vector3.up * sh, c0 - tang * sw * 0.5f + Vector3.up * sh, c0 - tang * sw * 0.5f);
                        }
                        else
                        {   // yatay serit (dukkan ustu)
                            float sw = tw * Range(0.5f, 0.85f);
                            Vector3 c0 = fc + Vector3.up * Range(3.5f, 5f);
                            nb.Quad(c0 - tang * sw * 0.5f, c0 - tang * sw * 0.5f + Vector3.up * 0.8f, c0 + tang * sw * 0.5f + Vector3.up * 0.8f, c0 + tang * sw * 0.5f);
                            nb.Quad(c0 + tang * sw * 0.5f, c0 + tang * sw * 0.5f + Vector3.up * 0.8f, c0 - tang * sw * 0.5f + Vector3.up * 0.8f, c0 - tang * sw * 0.5f);
                            // cati kenari neon
                            if (R01() < 0.4f)
                            {
                                Vector3 c1 = fc + Vector3.up * (h - 0.6f);
                                nb.Quad(c1 - tang * tw * 0.5f, c1 - tang * tw * 0.5f + Vector3.up * 0.35f, c1 + tang * tw * 0.5f + Vector3.up * 0.35f, c1 + tang * tw * 0.5f);
                            }
                        }
                    }
                    // kirmizi uyari isigi (yuksek binalar)
                    if (h > 55)
                        blinkTops.Add(p + Vector3.up * (h + 1.5f));
                }
            for (int i = 0; i < 4; i++)
            {
                var m = Res.Lit(th.night ? new Color(0.55f, 0.55f, 0.62f) : Color.white, 0.6f, 0.1f, Res.Facades[i]);
                m.SetTexture("_EmissionMap", Res.FacadeEmis[i]);
                m.SetColor("_EmissionColor", new Color(1.6f, 1.5f, 1.4f) * th.windowGlow);
                facades[i].Build("Binalar" + i, m, root, true, true);
            }
            for (int i = 0; i < neonB.Length; i++)
            {
                if (neonB[i].Count == 0) continue;
                Color nc = th.neon[i];
                neonB[i].Build("Neon" + i, Res.Emissive(nc * 0.3f, nc * (th.night ? 5f : 2.2f)), root, false, false);
            }
            roofs.Build("Catilar", Res.Lit(new Color(0.22f, 0.22f, 0.24f), 0.2f), root, true, true);
            var blink = new MeshBuilder();
            foreach (var b in blinkTops) blink.Sphere(Matrix4x4.TRS(b, Quaternion.identity, Vector3.one), 0.8f, 8, 6);
            if (blinkTops.Count > 0)
            {
                var bm = Res.Emissive(new Color(0.3f, 0, 0), new Color(4, 0.2f, 0.1f));
                blinkers.Add(bm);
                blink.Build("UyariIsiklari", bm, root, false, false);
            }
        }
        readonly List<Vector3> blinkTops = new List<Vector3>();

        // Poly Haven (CC0) hazir sokak esyalari: lamba, yangin musluğu, pano, bariyer.
        void Props()
        {
            var lamp = new List<Matrix4x4>(); var hyd = new List<Matrix4x4>(); var box = new List<Matrix4x4>(); var bar = new List<Matrix4x4>();
            var rnd = new System.Random(track.N * 31 + 7);
            int stepL = Mathf.RoundToInt(84f / Track.Spacing), stepH = Mathf.RoundToInt(104f / Track.Spacing), stepB = Mathf.RoundToInt(146f / Track.Spacing);
            for (int i = 0; i < track.N; i++)
            {
                for (int s = -1; s <= 1; s += 2)
                {
                    float side = s;
                    Vector3 f = track.F[i], r = track.R[i];
                    Quaternion face = Quaternion.LookRotation(-r * side);
                    if ((i + (s > 0 ? stepL / 2 : 0)) % stepL == 0)
                        lamp.Add(Matrix4x4.TRS(track.P[i] + r * (Track.WallDist - 1.2f) * side, face, Vector3.one * 2.2f));
                    if ((i + (s > 0 ? stepH / 2 : 0) + 13) % stepH == 0)
                        hyd.Add(Matrix4x4.TRS(track.P[i] + r * (Track.WallDist - 5f) * side, face * Quaternion.Euler(0, rnd.Next(-20, 20), 0), Vector3.one * 1.25f));
                    if ((i + (s > 0 ? stepB / 2 : 0) + 31) % stepB == 0)
                        box.Add(Matrix4x4.TRS(track.P[i] + r * (Track.WallDist - 3.5f) * side, face, Vector3.one * 1.6f));
                }
            }
            // baslangic cizgisinden sonraki 24 m: yol kenarinda beton bariyer dizisi
            for (int i = 4; i < 4 + 14; i++)
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector3 p = track.P[i] + track.R[i] * (Track.HalfWidth + 2.2f) * s;
                    bar.Add(Matrix4x4.TRS(p, Quaternion.LookRotation(track.F[i]), new Vector3(1.8f, 1.6f, 1.6f)));
                }
            PropLib.Build("lamp1", lamp, root);
            PropLib.Build("hydrant", hyd, root);
            PropLib.Build("ubox", box, root);
            PropLib.Build("barrier", bar, root);
        }

        void Lamps()
        {
            var poles = new MeshBuilder();
            var heads = new MeshBuilder();
            int step = Mathf.RoundToInt(42f / Track.Spacing);
            for (int i = 0; i < track.N; i += step)
            {
                for (int s = -1; s <= 1; s += 2)
                {
                    if ((i / step + (s > 0 ? 1 : 0)) % 2 == 0) continue; // zikzak
                    Vector3 basePos = track.P[i] + track.R[i] * (Track.WallDist + 1.4f) * s;
                    poles.Cylinder(Matrix4x4.TRS(basePos + Vector3.up * 5f, Quaternion.identity, Vector3.one), 0.16f, 0.11f, 10f, 8, false);
                    Vector3 armEnd = basePos + Vector3.up * 10f - track.R[i] * 3.2f * s;
                    Vector3 mid = (basePos + Vector3.up * 10f + armEnd) * 0.5f;
                    poles.Box(Matrix4x4.TRS(mid, Quaternion.LookRotation(track.F[i]), Vector3.one), new Vector3(3.4f, 0.18f, 0.18f), 0f, true, true);
                    heads.Box(Matrix4x4.TRS(armEnd - Vector3.up * 0.15f, Quaternion.LookRotation(track.F[i]), Vector3.one), new Vector3(1.1f, 0.22f, 0.5f), 0f, true, true);
                    lampPositions.Add(armEnd - Vector3.up * 0.4f);
                }
            }
            poles.Build("LambaDirekleri", Res.Lit(new Color(0.18f, 0.19f, 0.2f), 0.5f, 0.6f), root, true, true);
            heads.Build("LambaBaslari", Res.Emissive(th.lampColor, th.lampColor * 5f), root, false, false);
            // yol uzerinde isik havuzlari (ucuz sahte aydinlatma)
            var pools = new MeshBuilder();
            foreach (var lp in lampPositions)
            {
                Vector3 c = new Vector3(lp.x, 0.05f, lp.z);
                float r = 9f;
                pools.Quad(c + new Vector3(-r, 0, -r), c + new Vector3(-r, 0, r), c + new Vector3(r, 0, r), c + new Vector3(r, 0, -r));
            }
            Color pc = th.lampColor; pc.a = th.night ? 0.3f : 0.12f;
            pools.Build("IsikHavuzlari", Res.Add(pc, Res.Glow), root, false, false);
        }

        void Bridges()
        {
            float[] at = { 0.33f, 0.64f, 0.86f };
            var deck = new MeshBuilder();
            var lights = new MeshBuilder();
            foreach (float f in at)
            {
                int i = Mathf.RoundToInt(f * track.N);
                // duz bir noktaya kaydir
                for (int k = 0; k < 60 && Mathf.Abs(track.Curv[i]) > 0.002f; k++) i = track.Wrap(i + 1);
                Vector3 c = track.P[i];
                Vector3 r = track.R[i], fw = track.F[i];
                Quaternion rot = Quaternion.LookRotation(r);
                float h = 9.5f;
                float span = 160f;
                // tabliye
                deck.Box(Matrix4x4.TRS(c + Vector3.up * h, rot, Vector3.one), new Vector3(12f, 1.4f, span), 8f, true, true);
                // korkuluk
                deck.Box(Matrix4x4.TRS(c + Vector3.up * (h + 1.3f) + fw * 5.6f, rot, Vector3.one), new Vector3(0.4f, 1.2f, span), 8f, true, false);
                deck.Box(Matrix4x4.TRS(c + Vector3.up * (h + 1.3f) - fw * 5.6f, rot, Vector3.one), new Vector3(0.4f, 1.2f, span), 8f, true, false);
                // ayaklar
                for (int s = -1; s <= 1; s += 2)
                    for (int p = 0; p < 3; p++)
                    {
                        Vector3 pp = c + r * s * (Track.WallDist + 4f + p * 24f);
                        deck.Box(Matrix4x4.TRS(pp + Vector3.up * (h * 0.5f), rot, Vector3.one), new Vector3(9f, h, 2.4f), 8f, false, false);
                    }
                // alt isiklar
                for (int k = -6; k <= 6; k++)
                    lights.Box(Matrix4x4.TRS(c + Vector3.up * (h - 0.75f) + r * k * 4f, rot, Vector3.one), new Vector3(0.3f, 0.1f, 1.6f), 0f, true, true);
                // kopru ustunde kemer
                for (int s = -1; s <= 1; s += 2)
                    deck.Box(Matrix4x4.TRS(c + Vector3.up * (h + 4f) + fw * 5.6f * s, rot, Vector3.one), new Vector3(0.5f, 0.5f, 60f), 8f, true, true);
                for (int k = -3; k <= 3; k++)
                    for (int s = -1; s <= 1; s += 2)
                        deck.Box(Matrix4x4.TRS(c + Vector3.up * (h + 2.3f) + fw * 5.6f * s + r * k * 9f, Quaternion.identity, Vector3.one), new Vector3(0.3f, 3.4f, 0.3f), 0f, true, false);
            }
            deck.Build("Kopruler", Res.LitN(new Color(0.75f, 0.75f, 0.75f), 0.3f, Res.Concrete, Res.ConcreteN), root, true, true);
            lights.Build("KopruIsiklari", Res.Emissive(Color.white, new Color(2.5f, 3f, 4f)), root, false, false);
        }

        void Chevrons()
        {
            var boards = new MeshBuilder();
            var posts = new MeshBuilder();
            // her viraj bolgesini bul
            int n = track.N;
            bool[] used = new bool[n];
            for (int i = 0; i < n; i++)
            {
                if (used[i]) continue;
                float c = track.Curv[i];
                if (Mathf.Abs(c) < 0.012f) continue;
                // virajin tepe noktasini bul
                int start = i, end = i;
                while (Mathf.Abs(track.Curv[track.Wrap(end + 1)]) > 0.008f && end - start < 200) end++;
                int apex = start; float best = 0;
                for (int k = start; k <= end; k++) { used[track.Wrap(k)] = true; float a = Mathf.Abs(track.Curv[track.Wrap(k)]); if (a > best) { best = a; apex = k; } }
                float sign = Mathf.Sign(track.Curv[track.Wrap(apex)]);
                // dis tarafa, virajin girisinden itibaren panolar
                int count = 9;
                for (int b = 0; b < count; b++)
                {
                    int idx = track.Wrap(apex - 8 + b * 3);
                    Vector3 basePos = track.P[idx] - track.R[idx] * sign * (Track.WallDist - 0.6f);
                    Vector3 toTrack = track.R[idx] * sign; // dis taraftan pist merkezine dogru
                    Vector3 rgt = Vector3.Cross(Vector3.up, -toTrack); // izleyiciye gore sag
                    float w = 2.6f, hh = 1.3f, y0 = 1.25f;
                    Vector3 c0 = basePos + Vector3.up * y0;
                    Vector3 bl = c0 - rgt * w * 0.5f, br = c0 + rgt * w * 0.5f;
                    Vector3 up = Vector3.up * hh;
                    // saga donuste oklar saga bakmali => doku "<" sola bakar, bu yuzden saga donuste u'yu ters cevir
                    float u0 = sign > 0 ? 1 : 0, u1 = sign > 0 ? 0 : 1;
                    boards.Quad(bl, bl + up, br + up, br, new Vector2(u0, 0), new Vector2(u0, 1), new Vector2(u1, 1), new Vector2(u1, 0));
                    boards.Quad(br, br + up, bl + up, bl, new Vector2(u1, 0), new Vector2(u1, 1), new Vector2(u0, 1), new Vector2(u0, 0));
                    posts.Box(Matrix4x4.TRS(basePos + Vector3.up * 1.2f - toTrack * 0.1f, Quaternion.LookRotation(toTrack), Vector3.one), new Vector3(0.12f, 1.2f, 0.12f), 0f, true, false);
                }
            }
            var m = Res.Lit(Color.white, 0.4f, 0f, Res.Chevron);
            m.SetTexture("_EmissionMap", Res.Chevron);
            m.SetColor("_EmissionColor", new Color(1.4f, 1.4f, 1.5f));
            boards.Build("VirajOklari", m, root, true, true);
            posts.Build("OkDirekleri", Res.Lit(new Color(0.2f, 0.2f, 0.2f), 0.3f), root, false, true);
        }

        void Trees()
        {
            var trunks = new MeshBuilder();
            var leaves = new MeshBuilder();
            int treeCount = th.coast ? 260 : (th.industry ? 90 : 220);
            for (int k = 0; k < treeCount; k++)
            {
                int i = rnd.Next(track.N);
                int s = R01() < 0.5f ? -1 : 1;
                Vector3 p = track.P[i] + track.R[i] * s * Range(Track.WallDist + 4f, Track.WallDist + 14f);
                if (DistToTrack(p) < Track.WallDist + 3f) continue;
                if (!Free(p, 2f)) continue;
                if (th.coast)
                {   // palmiye
                    float ph = Range(9, 14);
                    trunks.Cylinder(Matrix4x4.TRS(p + Vector3.up * ph * 0.5f, Quaternion.Euler(Range(-6, 6), 0, Range(-6, 6)), Vector3.one), 0.32f, 0.2f, ph, 7, false);
                    for (int f = 0; f < 7; f++)
                        leaves.Box(Matrix4x4.TRS(p + Vector3.up * ph + Quaternion.Euler(0, f * 51f + R01() * 20, 0) * new Vector3(0, -0.6f, 2.4f),
                            Quaternion.Euler(0, f * 51f, 0) * Quaternion.Euler(22, 0, 0), Vector3.one), new Vector3(1.1f, 0.08f, 5f), 0f, true, true);
                    continue;
                }
                float h = Range(5, 9);
                trunks.Cylinder(Matrix4x4.TRS(p + Vector3.up * h * 0.3f, Quaternion.identity, Vector3.one), 0.25f, 0.18f, h * 0.6f, 6, false);
                leaves.Sphere(Matrix4x4.TRS(p + Vector3.up * h * 0.72f, Quaternion.Euler(0, R01() * 360, 0), new Vector3(1, 1.25f, 1)), Range(2.2f, 3.4f), 9, 6);
            }
            trunks.Build("Govdeler", Res.Lit(new Color(0.22f, 0.16f, 0.1f), 0.1f), root, true, true);
            leaves.Build("Yapraklar", Res.Lit(new Color(0.14f, 0.24f, 0.12f), 0.15f, 0f, Res.Grass), root, true, true);
        }

        void Cranes()
        {
            var mb = new MeshBuilder();
            var tips = new MeshBuilder();
            var spots = new List<Vector3>();
            int want = th.docks ? 9 : 4;
            for (int tries = 0; tries < 300 && spots.Count < want; tries++)
            {
                int i = rnd.Next(track.N);
                int sd = R01() < 0.5f ? -1 : 1;
                Vector3 c = track.P[i] + track.R[i] * sd * Range(60f, 150f);
                if (DistToTrack(c) < 50f || !Free(c, 4f)) continue;
                bool near = false;
                foreach (var q in spots) if ((q - c).sqrMagnitude < 120f * 120f) near = true;
                if (near) continue;
                spots.Add(c);
            }
            foreach (var p in spots)
            {
                float h = 70;
                for (int k = 0; k < 4; k++)
                {
                    Vector3 o = new Vector3((k & 1) == 0 ? -1 : 1, 0, (k & 2) == 0 ? -1 : 1) * 1.2f;
                    mb.Box(p + o + Vector3.up * h * 0.5f, new Vector3(0.3f, h, 0.3f));
                }
                for (float y = 4; y < h; y += 4)
                {
                    mb.Box(p + Vector3.up * y, new Vector3(2.6f, 0.2f, 0.2f));
                    mb.Box(p + Vector3.up * y, new Vector3(0.2f, 0.2f, 2.6f));
                }
                float yaw = R01() * 360;
                Quaternion rot = Quaternion.Euler(0, yaw, 0);
                mb.Box(Matrix4x4.TRS(p + Vector3.up * h + rot * new Vector3(0, 0, 18), rot, Vector3.one), new Vector3(1.6f, 1.6f, 56f), 0f, true, true);
                mb.Box(Matrix4x4.TRS(p + Vector3.up * (h - 1) + rot * new Vector3(0, 0, -12), rot, Vector3.one), new Vector3(3f, 3f, 5f), 0f, true, true);
                mb.Box(Matrix4x4.TRS(p + Vector3.up * (h + 4), rot, Vector3.one), new Vector3(0.6f, 8f, 0.6f), 0f, true, true);
                // kanca kablosu
                mb.Box(Matrix4x4.TRS(p + Vector3.up * (h - 14) + rot * new Vector3(0, 0, 36), rot, Vector3.one), new Vector3(0.08f, 28f, 0.08f), 0f, true, true);
                tips.Sphere(Matrix4x4.TRS(p + Vector3.up * (h + 8.4f), Quaternion.identity, Vector3.one), 0.7f, 8, 6);
                tips.Sphere(Matrix4x4.TRS(p + Vector3.up * h + rot * new Vector3(0, 1, 46), Quaternion.identity, Vector3.one), 0.7f, 8, 6);
            }
            mb.Build("Vincler", Res.Lit(new Color(0.75f, 0.6f, 0.15f), 0.4f, 0.3f), root, true, true);
            var tm = Res.Emissive(new Color(0.3f, 0, 0), new Color(5, 0.3f, 0.1f));
            blinkers.Add(tm);
            tips.Build("VincIsiklari", tm, root, false, false);
        }

        void StartArea()
        {
            Vector3 c = track.P[0], r = track.R[0], f = track.F[0];
            Quaternion rot = Quaternion.LookRotation(f);
            var frame = new MeshBuilder();
            float hw = Track.WallDist + 0.5f;
            frame.Box(Matrix4x4.TRS(c + r * hw + Vector3.up * 5.5f, rot, Vector3.one), new Vector3(1f, 11f, 1f), 0f, true, false);
            frame.Box(Matrix4x4.TRS(c - r * hw + Vector3.up * 5.5f, rot, Vector3.one), new Vector3(1f, 11f, 1f), 0f, true, false);
            frame.Box(Matrix4x4.TRS(c + Vector3.up * 11.5f, rot, Vector3.one), new Vector3(hw * 2 + 1, 2.2f, 1.4f), 0f, true, true);
            frame.Build("StartKoprusu", Res.Lit(new Color(0.12f, 0.12f, 0.14f), 0.6f, 0.5f), root, true, true);
            // isik paneli (5 lamba)
            for (int k = 0; k < 5; k++)
            {
                var mb = new MeshBuilder();
                Vector3 p = c + Vector3.up * 11.5f - f * 0.75f + r * ((k - 2) * 2.2f);
                mb.Sphere(Matrix4x4.TRS(p, Quaternion.identity, Vector3.one), 0.7f, 12, 8);
                var m = Res.Emissive(new Color(0.1f, 0.02f, 0.02f), Color.black, 0.8f);
                startLights[k] = m;
                mb.Build("StartIsigi" + k, m, root, false, false);
            }
            // tribun (taraftarlar)
            var stand = new MeshBuilder();
            var crowd = new MeshBuilder();
            for (int s = -1; s <= 1; s += 2)
            {
                if (s < 0) continue;
                for (int seg = -6; seg <= 2; seg++)
                {
                    int i = track.Wrap(seg * 12);
                    Vector3 basePos = track.P[i] + track.R[i] * s * (Track.WallDist + 6f);
                    Quaternion rr = Quaternion.LookRotation(track.F[i]);
                    for (int row = 0; row < 6; row++)
                    {
                        Vector3 rp = basePos + track.R[i] * s * row * 1.6f + Vector3.up * (row * 1.1f + 0.5f);
                        stand.Box(Matrix4x4.TRS(rp, rr, Vector3.one), new Vector3(1.6f, 1.0f, 24f), 0f, true, false);
                        // seyirci seridi
                        Vector3 a = rp + Vector3.up * 0.5f - track.F[i] * 12f - track.R[i] * s * 0.7f;
                        Vector3 b = rp + Vector3.up * 0.5f + track.F[i] * 12f - track.R[i] * s * 0.7f;
                        Vector3 up = Vector3.up * 1.0f;
                        float u = seg * 2f + row * 0.37f;
                        crowd.Quad(a, a + up, b + up, b, new Vector2(u, 0), new Vector2(u, 1), new Vector2(u + 2.5f, 1), new Vector2(u + 2.5f, 0));
                        crowd.Quad(b, b + up, a + up, a, new Vector2(u + 2.5f, 0), new Vector2(u + 2.5f, 1), new Vector2(u, 1), new Vector2(u, 0));
                    }
                    // cati
                    stand.Box(Matrix4x4.TRS(basePos + track.R[i] * s * 5f + Vector3.up * 10f, rr * Quaternion.Euler(0, 0, -8 * s), Vector3.one), new Vector3(12f, 0.4f, 24f), 0f, true, true);
                }
            }
            stand.Build("Tribun", Res.Lit(new Color(0.35f, 0.36f, 0.4f), 0.3f), root, true, true);
            var cm = Res.Lit(Color.white, 0.1f, 0f, Res.Crowd);
            cm.SetTexture("_EmissionMap", Res.Crowd);
            cm.SetColor("_EmissionColor", new Color(0.35f, 0.35f, 0.35f));
            crowd.Build("Seyirciler", cm, root, false, true);
        }

        void Billboards()
        {
            var mb = new MeshBuilder();
            var posts = new MeshBuilder();
            for (int k = 0; k < 10; k++)
            {
                int i = track.Wrap(k * track.N / 10 + 40);
                if (Mathf.Abs(track.Curv[i]) > 0.004f) i = track.Wrap(i + 30);
                int s = k % 2 == 0 ? 1 : -1;
                Vector3 p = track.P[i] + track.R[i] * s * (Track.WallDist + 3.5f) + Vector3.up * 6.5f;
                Vector3 face = -track.R[i] * s;
                Vector3 rgt = Vector3.Cross(Vector3.up, face);
                float w = 12, h = 3;
                Vector3 bl = p - rgt * w * 0.5f - Vector3.up * h * 0.5f;
                mb.Quad(bl, bl + Vector3.up * h, bl + Vector3.up * h + rgt * w, bl + rgt * w, new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0));
                posts.Box(p - Vector3.up * 3.5f, new Vector3(0.4f, 7f, 0.4f));
                posts.Box(Matrix4x4.TRS(p - face * 0.15f, Quaternion.LookRotation(face), Vector3.one), new Vector3(w + 0.4f, h + 0.4f, 0.2f), 0f, true, true);
            }
            var m = Res.Lit(Color.white, 0.6f, 0f, Res.Ad);
            m.SetTexture("_EmissionMap", Res.Ad);
            m.SetColor("_EmissionColor", new Color(1.6f, 1.6f, 1.6f));
            mb.Build("Reklamlar", m, root, false, true);
            posts.Build("ReklamDirekleri", Res.Lit(new Color(0.15f, 0.15f, 0.17f), 0.4f, 0.4f), root, true, true);
        }
    }
}
