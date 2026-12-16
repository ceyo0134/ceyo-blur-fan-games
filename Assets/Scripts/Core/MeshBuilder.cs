using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace CeyoRush
{
    // Prosedurel mesh uretici: kutu, silindir, kure, halka gibi parcalari tek mesh'te birlestirir.
    public class MeshBuilder
    {
        public readonly List<Vector3> V = new List<Vector3>();
        public readonly List<Vector2> UV = new List<Vector2>();
        public readonly List<Color> C = new List<Color>();
        public readonly List<int> T = new List<int>();
        public Color color = Color.white;

        public int Count { get { return V.Count; } }

        public int Vert(Vector3 p, Vector2 uv)
        {
            V.Add(p); UV.Add(uv); C.Add(color);
            return V.Count - 1;
        }

        public void Tri(int a, int b, int c) { T.Add(a); T.Add(b); T.Add(c); }

        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud)
        {
            int i0 = Vert(a, ua), i1 = Vert(b, ub), i2 = Vert(c, uc), i3 = Vert(d, ud);
            Tri(i0, i1, i2); Tri(i0, i2, i3);
        }

        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            Quad(a, b, c, d, new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0));
        }

        // Kutu. uvScale > 0 ise UV dunyadaki boyuta gore (metre / uvScale) olur.
        public void Box(Matrix4x4 m, Vector3 size, float uvScale = 0f, bool top = true, bool bottom = false)
        {
            Vector3 h = size * 0.5f;
            Vector3[] p =
            {
                new Vector3(-h.x, -h.y, -h.z), new Vector3(h.x, -h.y, -h.z), new Vector3(h.x, h.y, -h.z), new Vector3(-h.x, h.y, -h.z),
                new Vector3(-h.x, -h.y, h.z), new Vector3(h.x, -h.y, h.z), new Vector3(h.x, h.y, h.z), new Vector3(-h.x, h.y, h.z)
            };
            for (int i = 0; i < 8; i++) p[i] = m.MultiplyPoint3x4(p[i]);
            float sx = uvScale > 0 ? size.x / uvScale : 1, sy = uvScale > 0 ? size.y / uvScale : 1, sz = uvScale > 0 ? size.z / uvScale : 1;
            // -z
            Quad(p[0], p[3], p[2], p[1], new Vector2(0, 0), new Vector2(0, sy), new Vector2(sx, sy), new Vector2(sx, 0));
            // +z
            Quad(p[5], p[6], p[7], p[4], new Vector2(0, 0), new Vector2(0, sy), new Vector2(sx, sy), new Vector2(sx, 0));
            // -x
            Quad(p[4], p[7], p[3], p[0], new Vector2(0, 0), new Vector2(0, sy), new Vector2(sz, sy), new Vector2(sz, 0));
            // +x
            Quad(p[1], p[2], p[6], p[5], new Vector2(0, 0), new Vector2(0, sy), new Vector2(sz, sy), new Vector2(sz, 0));
            if (top) Quad(p[3], p[7], p[6], p[2], new Vector2(0, 0), new Vector2(0, sz), new Vector2(sx, sz), new Vector2(sx, 0));
            if (bottom) Quad(p[0], p[1], p[5], p[4], new Vector2(0, 0), new Vector2(sx, 0), new Vector2(sx, sz), new Vector2(0, sz));
        }

        public void Box(Vector3 center, Vector3 size, Quaternion rot, float uvScale = 0f, bool top = true, bool bottom = false)
        {
            Box(Matrix4x4.TRS(center, rot, Vector3.one), size, uvScale, top, bottom);
        }

        public void Box(Vector3 center, Vector3 size)
        {
            Box(Matrix4x4.TRS(center, Quaternion.identity, Vector3.one), size, 0f, true, true);
        }

        // Y ekseni boyunca silindir (yari yukseklik h/2), smooth yan yuzeyler.
        public void Cylinder(Matrix4x4 m, float r0, float r1, float h, int seg, bool caps = true)
        {
            int start = V.Count;
            for (int i = 0; i <= seg; i++)
            {
                float a = i / (float)seg * Mathf.PI * 2f;
                float cs = Mathf.Cos(a), sn = Mathf.Sin(a);
                Vert(m.MultiplyPoint3x4(new Vector3(cs * r0, -h * 0.5f, sn * r0)), new Vector2(i / (float)seg, 0));
                Vert(m.MultiplyPoint3x4(new Vector3(cs * r1, h * 0.5f, sn * r1)), new Vector2(i / (float)seg, 1));
            }
            for (int i = 0; i < seg; i++)
            {
                int a = start + i * 2;
                Tri(a, a + 1, a + 3); Tri(a, a + 3, a + 2);
            }
            if (!caps) return;
            for (int s = 0; s < 2; s++)
            {
                float y = s == 0 ? -h * 0.5f : h * 0.5f;
                float r = s == 0 ? r0 : r1;
                if (r <= 0.0001f) continue;
                int c = Vert(m.MultiplyPoint3x4(new Vector3(0, y, 0)), new Vector2(0.5f, 0.5f));
                int first = V.Count;
                for (int i = 0; i <= seg; i++)
                {
                    float a = i / (float)seg * Mathf.PI * 2f;
                    Vert(m.MultiplyPoint3x4(new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r)), new Vector2(Mathf.Cos(a) * 0.5f + 0.5f, Mathf.Sin(a) * 0.5f + 0.5f));
                }
                for (int i = 0; i < seg; i++)
                {
                    if (s == 0) Tri(c, first + i, first + i + 1);
                    else Tri(c, first + i + 1, first + i);
                }
            }
        }

        public void Sphere(Matrix4x4 m, float r, int lon = 16, int lat = 10)
        {
            int start = V.Count;
            for (int y = 0; y <= lat; y++)
            {
                float v = y / (float)lat;
                float th = v * Mathf.PI;
                for (int x = 0; x <= lon; x++)
                {
                    float u = x / (float)lon;
                    float ph = u * Mathf.PI * 2f;
                    Vector3 p = new Vector3(Mathf.Sin(th) * Mathf.Cos(ph), Mathf.Cos(th), Mathf.Sin(th) * Mathf.Sin(ph)) * r;
                    Vert(m.MultiplyPoint3x4(p), new Vector2(u, 1 - v));
                }
            }
            for (int y = 0; y < lat; y++)
                for (int x = 0; x < lon; x++)
                {
                    int a = start + y * (lon + 1) + x;
                    int b = a + lon + 1;
                    Tri(a, a + 1, b); Tri(a + 1, b + 1, b);
                }
        }

        // XZ duzleminde halka (torus benzeri yassi halka)
        public void Torus(Matrix4x4 m, float R, float r, int seg = 32, int side = 8)
        {
            int start = V.Count;
            for (int i = 0; i <= seg; i++)
            {
                float a = i / (float)seg * Mathf.PI * 2f;
                Vector3 c = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                for (int j = 0; j <= side; j++)
                {
                    float b = j / (float)side * Mathf.PI * 2f;
                    Vector3 p = c * (R + Mathf.Cos(b) * r) + Vector3.up * Mathf.Sin(b) * r;
                    Vert(m.MultiplyPoint3x4(p), new Vector2(i / (float)seg, j / (float)side));
                }
            }
            for (int i = 0; i < seg; i++)
                for (int j = 0; j < side; j++)
                {
                    int a = start + i * (side + 1) + j;
                    int b = a + side + 1;
                    Tri(a, a + 1, b); Tri(a + 1, b + 1, b);
                }
        }

        // Duz halka (disk seridi), XZ duzleminde
        public void FlatRing(Matrix4x4 m, float r0, float r1, int seg = 48)
        {
            int start = V.Count;
            for (int i = 0; i <= seg; i++)
            {
                float a = i / (float)seg * Mathf.PI * 2f;
                Vector3 d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                Vert(m.MultiplyPoint3x4(d * r0), new Vector2(i / (float)seg, 0));
                Vert(m.MultiplyPoint3x4(d * r1), new Vector2(i / (float)seg, 1));
            }
            for (int i = 0; i < seg; i++)
            {
                int a = start + i * 2;
                Tri(a, a + 3, a + 1); Tri(a, a + 2, a + 3);
            }
        }

        public Mesh ToMesh(string name = "mesh", bool recalcNormals = true)
        {
            var mesh = new Mesh();
            mesh.name = name;
            if (V.Count > 65000) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(V);
            mesh.SetUVs(0, UV);
            mesh.SetColors(C);
            mesh.SetTriangles(T, 0);
            if (recalcNormals) mesh.RecalculateNormals();
            if (UV.Count == V.Count && V.Count > 0) mesh.RecalculateTangents();   // normal haritalari icin
            mesh.RecalculateBounds();
            return mesh;
        }

        public void Clear() { V.Clear(); UV.Clear(); C.Clear(); T.Clear(); }

        public static GameObject Make(string name, Mesh mesh, Material mat, Transform parent, bool castShadows = true, bool receive = true)
        {
            var go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            mr.receiveShadows = receive;
            return go;
        }

        public GameObject Build(string name, Material mat, Transform parent, bool castShadows = true, bool receive = true)
        {
            return Make(name, ToMesh(name), mat, parent, castShadows, receive);
        }
    }
}
