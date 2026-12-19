using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace CeyoRush
{
    // Ceyo City (Kirvana) araclari: KCR2 (tam model) ve KLD2 (hafif model) dosyalarini calisma aninda okur.
    // Dosyalar Resources/KCars altinda; meta JSON boya malzemesini ve ortalama doku renklerini tutar.
    // Oyuncu araci tam modelle, rakipler hafif modelle (kose rengiyle boyali, tek cizim) kurulur.
    public static class KCar
    {
        [System.Serializable]
        public class KMat
        {
            public float r, g, b, a, metal, smooth, er, eg, eb;
            public int alpha;
            public string tex;
            public float ar, ag, ab;
            public bool logo;
        }

        [System.Serializable]
        public class KMeta
        {
            public string key;
            public int paint;
            public KMat[] mats;
        }

        class Part
        {
            public string name;
            public Vector3 pivot;
            public Mesh mesh;
            public int[] subMat;      // submesh -> malzeme
        }

        class Model
        {
            public KMeta meta;
            public List<Part> full, lod;
            public Bounds bounds;
            public float wheelR;
            public Material[] mats;   // tam model malzemeleri (boya haric paylasilir)
        }

        static readonly Dictionary<string, Model> models = new Dictionary<string, Model>();
        static Material vcShared;
        static readonly string[] WheelNames = { "wheel-front-left", "wheel-front-right", "wheel-back-left", "wheel-back-right" };

        public static bool Exists(string key)
        {
            return Resources.Load<TextAsset>("KCars/" + key + "_meta") != null;
        }

        static Model Get(string key)
        {
            Model m;
            if (models.TryGetValue(key, out m)) return m;
            m = new Model();
            var mt = Resources.Load<TextAsset>("KCars/" + key + "_meta");
            m.meta = JsonUtility.FromJson<KMeta>(mt.text);
            models[key] = m;
            return m;
        }

        static string ReadStr(BinaryReader br)
        {
            int n = br.ReadInt32();
            return System.Text.Encoding.UTF8.GetString(br.ReadBytes(n));
        }

        // ------------------------------------------------------------ KCR2: tam model
        static void LoadFull(Model m, string key)
        {
            if (m.full != null) return;
            m.full = new List<Part>();
            var ta = Resources.Load<TextAsset>("KCars/" + key);
            var meta = m.meta;
            using (var br = new BinaryReader(new MemoryStream(ta.bytes)))
            {
                br.ReadBytes(4); // KCR2
                int nm = br.ReadInt32();
                for (int i = 0; i < nm; i++)
                {
                    ReadStr(br); br.ReadBytes(4 * 4 + 4 * 2 + 4 * 3); br.ReadInt32(); ReadStr(br);
                }
                int np = br.ReadInt32();
                bool first = true;
                for (int p = 0; p < np; p++)
                {
                    var part = new Part();
                    part.name = ReadStr(br);
                    part.pivot = new Vector3(br.ReadSingle(), br.ReadSingle(), br.ReadSingle());
                    int ns = br.ReadInt32();
                    var V = new List<Vector3>(); var N = new List<Vector3>(); var U = new List<Vector2>();
                    var subs = new List<int[]>(); var subMat = new List<int>();
                    for (int s = 0; s < ns; s++)
                    {
                        int mi = br.ReadInt32();
                        int nv = br.ReadInt32();
                        int baseV = V.Count;
                        for (int k = 0; k < nv; k++) V.Add(new Vector3(br.ReadSingle(), br.ReadSingle(), br.ReadSingle()));
                        for (int k = 0; k < nv; k++) N.Add(new Vector3(br.ReadSingle(), br.ReadSingle(), br.ReadSingle()));
                        for (int k = 0; k < nv; k++) U.Add(new Vector2(br.ReadSingle(), br.ReadSingle()));
                        int ni = br.ReadInt32();
                        var I = new int[ni];
                        for (int k = 0; k < ni; k++) I[k] = br.ReadInt32() + baseV;
                        if (mi < 0 || mi >= meta.mats.Length) mi = 0;
                        if (meta.mats[mi].logo) continue;   // marka logolari atilir
                        subs.Add(I); subMat.Add(mi);
                    }
                    var mesh = new Mesh { name = key + "_" + part.name };
                    if (V.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                    mesh.SetVertices(V); mesh.SetNormals(N); mesh.SetUVs(0, U);
                    mesh.subMeshCount = subs.Count;
                    for (int s = 0; s < subs.Count; s++) mesh.SetTriangles(subs[s], s, false);
                    mesh.RecalculateBounds();
                    part.mesh = mesh;
                    part.subMat = subMat.ToArray();
                    m.full.Add(part);
                    var b = mesh.bounds; b.center += part.pivot;
                    if (first) { m.bounds = b; first = false; } else m.bounds.Encapsulate(b);
                    if (part.name.StartsWith("wheel")) m.wheelR = Mathf.Max(m.wheelR, mesh.bounds.extents.y);
                }
            }
        }

        // ------------------------------------------------------------ KLD2: hafif model (kose renkli)
        static void LoadLod(Model m, string key)
        {
            if (m.lod != null) return;
            m.lod = new List<Part>();
            var ta = Resources.Load<TextAsset>("KCars/" + key + "_lod");
            var meta = m.meta;
            int nmat = meta.mats.Length;
            bool first = true;
            using (var br = new BinaryReader(new MemoryStream(ta.bytes)))
            {
                br.ReadBytes(4); // KLD2
                int np = br.ReadInt32();
                for (int p = 0; p < np; p++)
                {
                    var part = new Part();
                    part.name = ReadStr(br);
                    part.pivot = new Vector3(br.ReadSingle(), br.ReadSingle(), br.ReadSingle());
                    int nv = br.ReadInt32();
                    var V = new Vector3[nv]; var N = new Vector3[nv]; var M = new int[nv];
                    for (int k = 0; k < nv; k++) V[k] = new Vector3(br.ReadSingle(), br.ReadSingle(), br.ReadSingle());
                    for (int k = 0; k < nv; k++) N[k] = new Vector3(br.ReadSingle(), br.ReadSingle(), br.ReadSingle());
                    for (int k = 0; k < nv; k++) M[k] = Mathf.Clamp(br.ReadInt32(), 0, nmat - 1);
                    int ni = br.ReadInt32();
                    var I = new int[ni];
                    for (int k = 0; k < ni; k++) I[k] = br.ReadInt32();
                    // kose renkleri: malzeme rengi x ortalama doku rengi, a = parlaklik; boya koseleri beyaz (malzeme boyar)
                    var C = new Color[nv];
                    for (int k = 0; k < nv; k++)
                    {
                        var km = meta.mats[M[k]];
                        if (M[k] == meta.paint) C[k] = new Color(1, 1, 1, 1f);   // boya her zaman tam parlak: yansima her arabada gorunsun
                        else C[k] = new Color(km.r * km.ar, km.g * km.ag, km.b * km.ab, km.smooth * 0.8f);
                    }
                    var paintT = new List<int>(); var restT = new List<int>();
                    for (int k = 0; k + 2 < ni; k += 3)
                    {
                        int a = I[k], b = I[k + 1], c = I[k + 2];
                        if (meta.mats[M[a]].logo || meta.mats[M[b]].logo || meta.mats[M[c]].logo) continue;
                        bool paint = M[a] == meta.paint && M[b] == meta.paint && M[c] == meta.paint;
                        var dst = paint ? paintT : restT;
                        dst.Add(a); dst.Add(b); dst.Add(c);
                    }
                    var mesh = new Mesh { name = key + "_lod_" + part.name };
                    if (nv > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                    mesh.vertices = V; mesh.normals = N; mesh.colors = C;
                    mesh.subMeshCount = 2;
                    mesh.SetTriangles(paintT, 0, false);
                    mesh.SetTriangles(restT, 1, false);
                    mesh.RecalculateBounds();
                    part.mesh = mesh;
                    m.lod.Add(part);
                    var bb = mesh.bounds; bb.center += part.pivot;
                    if (first) { m.bounds = bb; first = false; } else m.bounds.Encapsulate(bb);
                    if (part.name.StartsWith("wheel")) m.wheelR = Mathf.Max(m.wheelR, mesh.bounds.extents.y);
                }
            }
        }

        static Material FullMat(Model m, string key, int i)
        {
            if (m.mats == null) m.mats = new Material[m.meta.mats.Length];
            if (m.mats[i] != null) return m.mats[i];
            var km = m.meta.mats[i];
            Texture tex = string.IsNullOrEmpty(km.tex) ? null : Resources.Load<Texture2D>("KCars/" + km.tex);
            Material mat;
            if (km.alpha == 2)
            {
                mat = Res.Alpha(new Color(km.r, km.g, km.b, Mathf.Clamp(km.a, 0.25f, 0.9f)), tex);
                mat.renderQueue = 3000;
            }
            else
            {
                mat = Res.Lit(new Color(km.r, km.g, km.b, 1f), km.smooth, km.metal, tex);
                if (km.er + km.eg + km.eb > 0.01f) mat.SetColor("_EmissionColor", new Color(km.er, km.eg, km.eb) * 1.5f);
            }
            m.mats[i] = mat;
            return mat;
        }

        // ------------------------------------------------------------ insa
        public static CarBuilder.Parts Build(GameObject root, CarModel cm, Color color, bool full)
        {
            string key = cm.kcar;
            var m = Get(key);
            if (full) LoadFull(m, key); else LoadLod(m, key);
            var list = full ? m.full : m.lod;
            var p = new CarBuilder.Parts();
            Bounds bb = m.bounds;
            p.length = bb.size.z; p.width = bb.size.x; p.height = bb.max.y;
            p.wheelRadius = Mathf.Max(0.28f, m.wheelR);
            cm.length = p.length; cm.width = p.width;

            var bodyGo = new GameObject("Govde");
            bodyGo.transform.SetParent(root.transform, false);
            p.body = bodyGo.transform;
            Vector3 shift = new Vector3(-bb.center.x, 0, -bb.center.z);

            var km = m.meta.paint >= 0 ? m.meta.mats[m.meta.paint] : null;
            Material paintMat;
            if (full)
            {
                Texture ptex = km != null && !string.IsNullOrEmpty(km.tex) ? Resources.Load<Texture2D>("KCars/" + km.tex) : null;
                paintMat = Res.Lit(color, 0.9f, 0.5f, ptex);   // cilali boya: yansima probu ve yol yansimasi iyi gorunur
            }
            else
            {
                if (vcShared == null) { vcShared = new Material(Res.SurfaceVCSh); vcShared.SetFloat("_Glossiness", 1f); vcShared.SetFloat("_Metallic", 0.25f); }
                paintMat = new Material(Res.SurfaceVCSh);
                paintMat.SetColor("_Color", color);
                paintMat.SetFloat("_Glossiness", 1f);
                paintMat.SetFloat("_Metallic", 0.5f);
            }
            if (full) { paintMat.SetColor("_RimColor", new Color(0.55f, 0.7f, 1f, 0.55f)); paintMat.SetFloat("_RimPower", 3.2f); }
            p.paint = paintMat;

            int wi = 0;
            foreach (var part in list)
            {
                int w = System.Array.IndexOf(WheelNames, part.name);
                Material[] mats;
                if (full)
                {
                    mats = new Material[part.subMat.Length];
                    for (int s = 0; s < mats.Length; s++)
                        mats[s] = part.subMat[s] == m.meta.paint ? paintMat : FullMat(m, key, part.subMat[s]);
                }
                else mats = new[] { paintMat, vcShared };

                if (w >= 0)
                {
                    var pivot = new GameObject("TekerPivot" + w).transform;
                    pivot.SetParent(p.body, false);
                    pivot.localPosition = part.pivot + shift;
                    p.wheelLocal[w] = pivot.localPosition;
                    var wg = new GameObject("Teker" + w);
                    wg.transform.SetParent(pivot, false);
                    wg.AddComponent<MeshFilter>().sharedMesh = part.mesh;
                    var wr = wg.AddComponent<MeshRenderer>();
                    wr.sharedMaterials = mats;
                    wr.shadowCastingMode = full ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
                    p.wheelPivots[w] = pivot;
                    p.wheels[w] = wg.transform;
                    wi++;
                }
                else
                {
                    var g = new GameObject(part.name);
                    g.transform.SetParent(p.body, false);
                    g.transform.localPosition = part.pivot + shift;
                    var mf = g.AddComponent<MeshFilter>();
                    // ezilme icin govde mesh'i arac basina kopya
                    mf.sharedMesh = part.name == "body" ? Object.Instantiate(part.mesh) : part.mesh;
                    var mr = g.AddComponent<MeshRenderer>();
                    mr.sharedMaterials = mats;
                    mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                    if (part.name == "body" || p.bodyFilter == null) p.bodyFilter = mf;
                }
            }
            // eksik teker olursa (olmamali) bos pivot
            for (int i = 0; i < 4; i++)
                if (p.wheelPivots[i] == null)
                {
                    var pv = new GameObject("TekerPivot" + i).transform;
                    pv.SetParent(p.body, false);
                    pv.localPosition = new Vector3((i % 2 == 0 ? -1 : 1) * p.width * 0.4f, p.wheelRadius, (i < 2 ? 1 : -1) * p.length * 0.32f);
                    p.wheelLocal[i] = pv.localPosition;
                    p.wheelPivots[i] = pv;
                    p.wheels[i] = new GameObject("Teker" + i).transform;
                    p.wheels[i].SetParent(pv, false);
                }

            float L = p.length, W = p.width, H = p.height;
            p.tail = Res.Emissive(new Color(0.5f, 0.02f, 0.03f), new Color(1.6f, 0.05f, 0.1f), 0.9f);   // fren isigi (iz rengi icin)
            for (int s = 0; s < 2; s++)
            {
                float sx = s == 0 ? -1 : 1;
                var tp = new GameObject("StopNokta" + s).transform;
                tp.SetParent(p.body, false);
                tp.localPosition = new Vector3(sx * W * 0.36f, H * 0.55f, -L * 0.5f - 0.05f);
                p.tailPoints[s] = tp;
                var ex = new GameObject("Egzoz" + s).transform;
                ex.SetParent(p.body, false);
                ex.localPosition = new Vector3(sx * W * 0.22f, p.wheelRadius * 0.6f, -L * 0.5f - 0.1f);
                p.exhaust[s] = ex;
            }
            p.paintBase = color;   // boya malzemesinin rengi (hasar karartmasi buna gore)
            return p;
        }
    }
}
