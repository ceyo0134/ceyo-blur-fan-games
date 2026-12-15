using System.Collections.Generic;
using UnityEngine;

namespace CeyoRush
{
    // Prosedurel 3D araba modeli: loft edilmis govde, kabin camlari, spoiler, jantlar, farlar, stoplar.
    public static class CarBuilder
    {
        static Mesh tireMesh, rimMesh;
        static Material tireMat, rimMat, glassMat, darkMat, plateMat, headMat, chromeMat;

        public class Parts
        {
            public Transform body;
            public MeshFilter bodyFilter;
            public Material paint;
            public Material tail;
            public Transform[] wheelPivots = new Transform[4];
            public Transform[] wheels = new Transform[4];
            public Transform[] tailPoints = new Transform[2];
            public Transform[] exhaust = new Transform[2];
            public Transform spoiler;
        }

        static void InitShared()
        {
            if (tireMesh != null) return;
            var mb = new MeshBuilder();
            mb.Cylinder(Matrix4x4.TRS(Vector3.zero, Quaternion.Euler(0, 0, 90), Vector3.one), 0.36f, 0.36f, 0.3f, 18, true);
            // lastik yanagi icin halka
            tireMesh = mb.ToMesh("Lastik");
            mb.Clear();
            var rot = Quaternion.Euler(0, 0, 90);
            mb.Cylinder(Matrix4x4.TRS(new Vector3(0.155f, 0, 0), rot, Vector3.one), 0.25f, 0.25f, 0.02f, 18, true);
            for (int k = 0; k < 5; k++)
            {
                float a = k * 72f;
                mb.Box(Matrix4x4.TRS(new Vector3(0.17f, 0, 0), Quaternion.Euler(a, 0, 0) * Quaternion.identity, Vector3.one) * Matrix4x4.Translate(new Vector3(0, 0.12f, 0)), new Vector3(0.03f, 0.22f, 0.06f), 0f, true, true);
            }
            mb.Cylinder(Matrix4x4.TRS(new Vector3(0.18f, 0, 0), rot, Vector3.one), 0.06f, 0.06f, 0.03f, 10, true);
            rimMesh = mb.ToMesh("Jant");
            tireMat = Res.Lit(new Color(0.05f, 0.05f, 0.055f), 0.25f);
            rimMat = Res.Lit(new Color(0.7f, 0.7f, 0.74f), 0.85f, 0.9f);
            glassMat = Res.Lit(new Color(0.03f, 0.04f, 0.06f), 0.96f, 0.4f);
            darkMat = Res.Lit(new Color(0.04f, 0.04f, 0.045f), 0.35f, 0.2f);
            plateMat = Res.Emissive(new Color(0.9f, 0.9f, 0.85f), new Color(0.35f, 0.35f, 0.33f), 0.3f);
            headMat = Res.Emissive(new Color(0.9f, 0.9f, 1f), new Color(3.5f, 3.4f, 3.0f), 0.9f);
            chromeMat = Res.Lit(new Color(0.8f, 0.8f, 0.82f), 0.9f, 1f);
        }

        // Govde kesitleri: (z orani, yari genislik orani, alt y, ust y)
        static readonly Vector4[] Sections =
        {
            new Vector4(-1.000f, 0.86f, 0.30f, 0.80f),
            new Vector4(-0.955f, 0.95f, 0.22f, 0.93f),
            new Vector4(-0.800f, 0.99f, 0.20f, 0.97f),
            new Vector4(-0.550f, 1.00f, 0.19f, 0.96f),
            new Vector4(-0.200f, 0.98f, 0.19f, 0.93f),
            new Vector4( 0.150f, 0.98f, 0.19f, 0.89f),
            new Vector4( 0.450f, 0.99f, 0.20f, 0.84f),
            new Vector4( 0.750f, 0.97f, 0.21f, 0.76f),
            new Vector4( 0.930f, 0.92f, 0.24f, 0.64f),
            new Vector4( 1.000f, 0.82f, 0.30f, 0.52f),
        };

        public static Mesh BodyMesh(CarModel m)
        {
            var mb = new MeshBuilder();
            float hl = m.length * 0.5f, hw = m.width * 0.5f;
            int ring = 20;
            int sc = Sections.Length;
            var rings = new List<int>();
            for (int s = 0; s < sc; s++)
            {
                var sec = Sections[s];
                float z = sec.x * hl;
                float w = sec.y * hw;
                float y0 = sec.z, y1 = sec.w;
                if (s == sc - 1) y1 = Mathf.Lerp(0.45f, 0.62f, m.nose);
                float mid = (y0 + y1) * 0.5f, hh = (y1 - y0) * 0.5f;
                rings.Add(mb.Count);
                for (int k = 0; k <= ring; k++)
                {
                    float a = k / (float)ring * Mathf.PI * 2f;
                    float c = Mathf.Cos(a), sn = Mathf.Sin(a);
                    // yuvarlatilmis dikdortgen (superelips)
                    float ex = 0.35f;
                    float x = Mathf.Sign(c) * Mathf.Pow(Mathf.Abs(c), ex) * w;
                    float y = mid + Mathf.Sign(sn) * Mathf.Pow(Mathf.Abs(sn), ex) * hh;
                    // ust kisim hafif daralsin (omuz cizgisi)
                    if (sn > 0) x *= Mathf.Lerp(1f, 0.9f, sn * sn);
                    mb.Vert(new Vector3(x, y, z), new Vector2(k / (float)ring, s / (float)(sc - 1)));
                }
            }
            for (int s = 0; s < sc - 1; s++)
                for (int k = 0; k < ring; k++)
                {
                    int a = rings[s] + k, b = rings[s + 1] + k;
                    mb.Tri(a, a + 1, b); mb.Tri(a + 1, b + 1, b);
                }
            // uc kapaklar
            for (int e = 0; e < 2; e++)
            {
                int ri = e == 0 ? 0 : sc - 1;
                var sec = Sections[ri];
                float z = sec.x * hl;
                int baseIdx = rings[ri];
                Vector3 center = Vector3.zero;
                for (int k = 0; k < ring; k++) center += mb.V[baseIdx + k];
                center /= ring;
                int c = mb.Vert(center, new Vector2(0.5f, 0.5f));
                int first = mb.Count;
                for (int k = 0; k <= ring; k++) mb.Vert(mb.V[baseIdx + k], mb.UV[baseIdx + k]);
                for (int k = 0; k < ring; k++)
                {
                    if (e == 0) mb.Tri(c, first + k + 1, first + k);
                    else mb.Tri(c, first + k, first + k + 1);
                }
            }
            var mesh = mb.ToMesh("Govde");
            mesh.MarkDynamic();
            return mesh;
        }

        public static Parts Build(GameObject root, CarModel m, Color paintColor, bool isPlayer, int number)
        {
            InitShared();
            var p = new Parts();
            float hl = m.length * 0.5f, hw = m.width * 0.5f;
            var body = new GameObject("Govde").transform;
            body.SetParent(root.transform, false);
            p.body = body;

            p.paint = Res.Lit(paintColor, 0.88f, 0.45f);
            var bodyGo = MeshBuilder.Make("Kaporta", BodyMesh(m), p.paint, body);
            p.bodyFilter = bodyGo.GetComponent<MeshFilter>();

            // kabin (cam) - faset yuzeyler
            var cab = new MeshBuilder();
            float r = m.roof;
            Vector4[] cs =
            {
                new Vector4(-0.62f, 0.84f, 0.58f, 0.0f),
                new Vector4(-0.40f, 0.86f, 0.66f, 1.0f),
                new Vector4( 0.05f, 0.87f, 0.69f, 1.0f),
                new Vector4( 0.22f, 0.87f, 0.67f, 0.93f),
                new Vector4( 0.52f, 0.86f, 0.60f, 0.05f),
            };
            Vector3[] prev = null;
            for (int s = 0; s < cs.Length; s++)
            {
                float z = cs[s].x * hl;
                float bw = cs[s].y * hw, tw = cs[s].z * hw;
                float by = BodyTopAt(cs[s].x) - 0.04f;
                float ty = Mathf.Lerp(by + 0.02f, r, cs[s].w);
                var pts = new[] { new Vector3(-bw, by, z), new Vector3(-tw, ty, z), new Vector3(tw, ty, z), new Vector3(bw, by, z) };
                if (prev != null)
                {
                    for (int k = 0; k < 3; k++)
                        cab.Quad(prev[k], pts[k], pts[k + 1], prev[k + 1]);
                }
                prev = pts;
            }
            MeshBuilder.Make("Cam", cab.ToMesh("Cam"), glassMat, body);

            // tavan paneli (boyali) + yan direkler
            var roofMb = new MeshBuilder();
            roofMb.Box(Matrix4x4.TRS(new Vector3(0, r + 0.012f, -0.1f * hl), Quaternion.identity, Vector3.one), new Vector3(m.width * 0.62f, 0.03f, m.length * 0.36f), 0f, true, false);
            // ayna
            for (int s = -1; s <= 1; s += 2)
                roofMb.Box(Matrix4x4.TRS(new Vector3(s * (hw * 0.95f), 0.98f, 0.42f * hl), Quaternion.Euler(0, s * 10, 0), Vector3.one), new Vector3(0.2f, 0.11f, 0.12f), 0f, true, true);
            MeshBuilder.Make("Tavan", roofMb.ToMesh("Tavan"), p.paint, body);

            // spoiler
            if (m.spoiler > 0.01f)
            {
                var sp = new MeshBuilder();
                float sh = 0.18f + 0.16f * m.spoiler;
                float sy = BodyTopAt(-0.9f);
                for (int s = -1; s <= 1; s += 2)
                    sp.Box(Matrix4x4.TRS(new Vector3(s * hw * 0.55f, sy + sh * 0.5f, -0.9f * hl), Quaternion.identity, Vector3.one), new Vector3(0.06f, sh, 0.22f), 0f, true, false);
                sp.Box(Matrix4x4.TRS(new Vector3(0, sy + sh + 0.03f, -0.92f * hl), Quaternion.Euler(-6, 0, 0), Vector3.one), new Vector3(m.width * 0.98f, 0.05f, 0.36f), 0f, true, true);
                for (int s = -1; s <= 1; s += 2)
                    sp.Box(Matrix4x4.TRS(new Vector3(s * m.width * 0.49f, sy + sh + 0.02f, -0.92f * hl), Quaternion.identity, Vector3.one), new Vector3(0.03f, 0.16f, 0.4f), 0f, true, true);
                var spGo = MeshBuilder.Make("Spoiler", sp.ToMesh("Spoiler"), darkMat, body);
                p.spoiler = spGo.transform;
            }

            // alt etek / tampon detaylari
            var dark = new MeshBuilder();
            dark.Box(Matrix4x4.TRS(new Vector3(0, 0.22f, -hl + 0.02f), Quaternion.identity, Vector3.one), new Vector3(m.width * 0.82f, 0.14f, 0.1f), 0f, true, true);
            dark.Box(Matrix4x4.TRS(new Vector3(0, 0.33f, hl - 0.02f), Quaternion.identity, Vector3.one), new Vector3(m.width * 0.6f, 0.14f, 0.08f), 0f, true, true);
            for (int s = -1; s <= 1; s += 2)
                dark.Box(Matrix4x4.TRS(new Vector3(s * hw * 0.99f, 0.26f, 0), Quaternion.identity, Vector3.one), new Vector3(0.05f, 0.1f, m.length * 0.5f), 0f, true, true);
            MeshBuilder.Make("Etek", dark.ToMesh("Etek"), darkMat, body);

            // stop lambalari: yuvarlak cift lamba
            p.tail = Res.Emissive(new Color(0.5f, 0.02f, 0.03f), new Color(1.6f, 0.05f, 0.1f), 0.9f);
            var tl = new MeshBuilder();
            float ty0 = 0.66f;
            for (int s = -1; s <= 1; s += 2)
                for (int k = 0; k < 2; k++)
                {
                    float x = s * hw * (0.48f + k * 0.26f);
                    tl.Cylinder(Matrix4x4.TRS(new Vector3(x, ty0, -hl * 0.985f), Quaternion.Euler(90, 0, 0), Vector3.one), 0.115f, 0.115f, 0.06f, 14, true);
                }
            MeshBuilder.Make("Stoplar", tl.ToMesh("Stoplar"), p.tail, body, false, false);
            for (int s = 0; s < 2; s++)
            {
                var t = new GameObject("StopNokta" + s).transform;
                t.SetParent(body, false);
                t.localPosition = new Vector3((s == 0 ? -1 : 1) * hw * 0.6f, ty0, -hl - 0.05f);
                p.tailPoints[s] = t;
            }
            // farlar
            var hlb = new MeshBuilder();
            float hy = Mathf.Lerp(0.42f, 0.5f, m.nose);
            for (int s = -1; s <= 1; s += 2)
                hlb.Box(Matrix4x4.TRS(new Vector3(s * hw * 0.62f, hy, hl * 0.965f), Quaternion.Euler(-20, s * 12, 0), Vector3.one), new Vector3(0.42f, 0.09f, 0.12f), 0f, true, true);
            MeshBuilder.Make("Farlar", hlb.ToMesh("Farlar"), headMat, body, false, false);
            // plaka + egzoz
            var pl = new MeshBuilder();
            pl.Box(Matrix4x4.TRS(new Vector3(0, 0.44f, -hl - 0.005f), Quaternion.identity, Vector3.one), new Vector3(0.52f, 0.13f, 0.02f), 0f, true, true);
            MeshBuilder.Make("Plaka", pl.ToMesh("Plaka"), plateMat, body, false, false);
            var ex = new MeshBuilder();
            for (int s = -1; s <= 1; s += 2)
            {
                ex.Cylinder(Matrix4x4.TRS(new Vector3(s * hw * 0.38f, 0.26f, -hl - 0.02f), Quaternion.Euler(90, 0, 0), Vector3.one), 0.055f, 0.055f, 0.2f, 10, true);
                var t = new GameObject("Egzoz").transform;
                t.SetParent(body, false);
                t.localPosition = new Vector3(s * hw * 0.38f, 0.26f, -hl - 0.15f);
                p.exhaust[s < 0 ? 0 : 1] = t;
            }
            MeshBuilder.Make("Egzozlar", ex.ToMesh("Egzozlar"), chromeMat, body, false, false);

            // tekerlekler
            float wz = hl * 0.64f, wx = hw * 0.86f;
            Vector3[] wpos = { new Vector3(-wx, 0.36f, wz), new Vector3(wx, 0.36f, wz), new Vector3(-wx, 0.36f, -wz * 0.95f), new Vector3(wx, 0.36f, -wz * 0.95f) };
            for (int i = 0; i < 4; i++)
            {
                var pivot = new GameObject("TekerPivot" + i).transform;
                pivot.SetParent(root.transform, false);
                pivot.localPosition = wpos[i];
                var w = new GameObject("Teker" + i).transform;
                w.SetParent(pivot, false);
                if (wpos[i].x < 0) w.localRotation = Quaternion.Euler(0, 180, 0);
                var spin = new GameObject("Don").transform;
                spin.SetParent(w, false);
                MeshBuilder.Make("Lastik", tireMesh, tireMat, spin);
                MeshBuilder.Make("Jant", rimMesh, rimMat, spin);
                p.wheelPivots[i] = pivot;
                p.wheels[i] = spin;
            }
            return p;
        }

        static float BodyTopAt(float zr)
        {
            for (int i = 0; i < Sections.Length - 1; i++)
            {
                if (zr >= Sections[i].x && zr <= Sections[i + 1].x)
                {
                    float t = Mathf.InverseLerp(Sections[i].x, Sections[i + 1].x, zr);
                    return Mathf.Lerp(Sections[i].w, Sections[i + 1].w, t);
                }
            }
            return Sections[Sections.Length - 1].w;
        }
    }
}
