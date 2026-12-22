using System.Collections.Generic;
using UnityEngine;

namespace CeyoRush
{
    // Poly Haven (CC0) sokak esyalari: hazir 3D modeller. Dosya (BPR1): sihir, altMeshSayisi,
    // her biri icin nV, nI, konum(3f), normal(3f), uv(2f), indeks(uint32). Dokular Resources/Props/<ad>_<k>(.jpg|_n.jpg).
    public static class PropLib
    {
        class Sub { public Vector3[] p, n; public Vector2[] uv; public int[] idx; public Material mat; }
        static readonly Dictionary<string, Sub[]> cache = new Dictionary<string, Sub[]>();

        static Sub[] Load(string name)
        {
            if (cache.TryGetValue(name, out var c)) return c;
            Sub[] res = null;
            var ta = Resources.Load<TextAsset>("Props/" + name);
            if (ta != null)
            {
                byte[] d = ta.bytes;
                if (d.Length > 8 && d[0] == (byte)'B' && d[1] == (byte)'P' && d[2] == (byte)'R' && d[3] == (byte)'1')
                {
                    int ns = System.BitConverter.ToInt32(d, 4), o = 8;
                    res = new Sub[ns];
                    for (int k = 0; k < ns; k++)
                    {
                        int nv = System.BitConverter.ToInt32(d, o), ni = System.BitConverter.ToInt32(d, o + 4); o += 8;
                        var s = new Sub { p = new Vector3[nv], n = new Vector3[nv], uv = new Vector2[nv], idx = new int[ni] };
                        var f = new float[nv * 3]; System.Buffer.BlockCopy(d, o, f, 0, nv * 12); o += nv * 12;
                        for (int i = 0; i < nv; i++) s.p[i] = new Vector3(f[i * 3], f[i * 3 + 1], f[i * 3 + 2]);
                        System.Buffer.BlockCopy(d, o, f, 0, nv * 12); o += nv * 12;
                        for (int i = 0; i < nv; i++) s.n[i] = new Vector3(f[i * 3], f[i * 3 + 1], f[i * 3 + 2]);
                        var g = new float[nv * 2]; System.Buffer.BlockCopy(d, o, g, 0, nv * 8); o += nv * 8;
                        for (int i = 0; i < nv; i++) s.uv[i] = new Vector2(g[i * 2], g[i * 2 + 1]);
                        System.Buffer.BlockCopy(d, o, s.idx, 0, ni * 4); o += ni * 4;
                        var t = Resources.Load<Texture2D>("Props/" + name + "_" + k);
                        var nm = Resources.Load<Texture2D>("Props/" + name + "_" + k + "_n");
                        s.mat = Res.LitN(Color.white, 0.35f, t, nm, 1f);
                        res[k] = s;
                    }
                }
            }
            cache[name] = res;
            return res;
        }

        // Modelin tum kopyalarini (konum, yon, olcek) birlestirip alt-mesh basina tek obje olarak kurar.
        public static bool Build(string name, List<Matrix4x4> inst, Transform parent)
        {
            if (inst.Count == 0) return false;
            var subs = Load(name);
            if (subs == null) return false;
            for (int k = 0; k < subs.Length; k++)
            {
                var s = subs[k];
                var P = new List<Vector3>(); var N = new List<Vector3>(); var U = new List<Vector2>(); var I = new List<int>();
                foreach (var m in inst)
                {
                    int b = P.Count;
                    for (int i = 0; i < s.p.Length; i++) { P.Add(m.MultiplyPoint3x4(s.p[i])); N.Add(m.MultiplyVector(s.n[i]).normalized); U.Add(s.uv[i]); }
                    for (int i = 0; i < s.idx.Length; i++) I.Add(b + s.idx[i]);
                }
                var mesh = new Mesh { name = "Esya_" + name + "_" + k, indexFormat = P.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
                mesh.SetVertices(P); mesh.SetNormals(N); mesh.SetUVs(0, U); mesh.SetTriangles(I, 0);
                mesh.RecalculateTangents(); mesh.RecalculateBounds(); mesh.UploadMeshData(true);
                var go = new GameObject("Esya_" + name + "_" + k);
                go.transform.SetParent(parent, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = s.mat;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            return true;
        }
    }
}
