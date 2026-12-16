using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace CeyoRush
{
    // Araba modelleri: Kenney "Car Kit" (CC0, www.kenney.nl) OBJ dosyalari, Resources/Cars altinda.
    // OBJ calisma aninda okunur; govde, spoiler ve tekerlekler ayri parcalara bolunur, boya rengi dokuda degistirilir.
    public static class CarBuilder
    {
        public class Parts
        {
            public Transform body;
            public MeshFilter bodyFilter;
            public Material paint;
            public Material tail;
            public Transform[] wheelPivots = new Transform[4];   // 0,1 on (direksiyon), 2,3 arka
            public Transform[] wheels = new Transform[4];
            public Vector3[] wheelLocal = new Vector3[4];         // tekerlek merkezleri (arac yerel)
            public float wheelRadius;
            public float length, width, height;
            public Transform[] tailPoints = new Transform[2];
            public Transform[] exhaust = new Transform[2];
            public Transform spoiler;
            public Color paintBase = Color.white;   // boya malzemesinin normal rengi
        }

        // ------------------------------------------------------------ OBJ
        class ObjModel
        {
            public Mesh body;                     // govde + spoiler + diger parcalar
            public Mesh[] wheels = new Mesh[4];   // merkezlenmis
            public Vector3[] wheelCenter = new Vector3[4];
            public float wheelRadius;
            public Bounds bounds;
            public List<int> paintPixels;         // boya tonundaki doku pikselleri
            public float[] paintShade;            // her pikselin boya tonuna gore parlakligi
        }

        static readonly Dictionary<string, ObjModel> models = new Dictionary<string, ObjModel>();
        static readonly Dictionary<string, Texture2D> paintTex = new Dictionary<string, Texture2D>();
        static Texture2D baseTex;
        static Color32[] basePx;
        static Material headMat, lightMat;

        static readonly string[] WheelNames = { "wheel-front-left", "wheel-front-right", "wheel-back-left", "wheel-back-right" };

        static void InitShared()
        {
            if (baseTex != null) return;
            var ta = Resources.Load<TextAsset>("Cars/colormap");
            baseTex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (ta != null) baseTex.LoadImage(ta.bytes, false);
            baseTex.filterMode = FilterMode.Bilinear;
            baseTex.wrapMode = TextureWrapMode.Clamp;
            basePx = baseTex.GetPixels32();
            headMat = Res.Emissive(new Color(0.9f, 0.9f, 1f), new Color(3.2f, 3.1f, 2.8f), 0.9f);
            lightMat = Res.Add(new Color(1f, 0.95f, 0.8f, 0.55f), Res.Glow);
        }

        static ObjModel Load(string asset)
        {
            ObjModel om;
            if (models.TryGetValue(asset, out om)) return om;
            InitShared();
            var ta = Resources.Load<TextAsset>("Cars/" + asset);
            om = Parse(ta != null ? ta.text : "", asset);
            models[asset] = om;
            return om;
        }

        static float F(string s) { return float.Parse(s, NumberStyles.Float, CultureInfo.InvariantCulture); }

        static ObjModel Parse(string text, string asset)
        {
            var v = new List<Vector3>();
            var vt = new List<Vector2>();
            var vn = new List<Vector3>();
            // grup -> (pozisyon, uv, normal) uclusu listesi (ucgen basina 3)
            var groups = new Dictionary<string, List<int[]>>();
            string cur = "body";
            var lines = text.Split('\n');
            foreach (var raw in lines)
            {
                var l = raw.Trim();
                if (l.Length < 2) continue;
                var p = l.Split((char[])null, System.StringSplitOptions.RemoveEmptyEntries);
                switch (p[0])
                {
                    case "v": v.Add(new Vector3(-F(p[1]), F(p[2]), F(p[3]))); break;   // OBJ sag el -> Unity sol el
                    case "vt": vt.Add(new Vector2(F(p[1]), F(p[2]))); break;
                    case "vn": vn.Add(new Vector3(-F(p[1]), F(p[2]), F(p[3]))); break;
                    case "g": case "o": cur = p.Length > 1 ? p[1] : "body"; break;
                    case "f":
                        {
                            List<int[]> list;
                            if (!groups.TryGetValue(cur, out list)) { list = new List<int[]>(); groups[cur] = list; }
                            var idx = new List<int[]>();
                            for (int k = 1; k < p.Length; k++)
                            {
                                var t = p[k].Split('/');
                                int a = int.Parse(t[0]) - 1;
                                int b = t.Length > 1 && t[1].Length > 0 ? int.Parse(t[1]) - 1 : -1;
                                int c = t.Length > 2 && t[2].Length > 0 ? int.Parse(t[2]) - 1 : -1;
                                idx.Add(new[] { a, b, c });
                            }
                            // yelpaze ucgenleme, ayna nedeniyle sira ters
                            for (int k = 1; k + 1 < idx.Count; k++)
                            {
                                list.Add(idx[0]); list.Add(idx[k + 1]); list.Add(idx[k]);
                            }
                            break;
                        }
                }
            }

            var om = new ObjModel();
            var bodyTris = new List<int[]>();
            foreach (var kv in groups)
            {
                int wi = System.Array.IndexOf(WheelNames, kv.Key);
                if (wi >= 0)
                {
                    // tekerlek merkezi
                    Vector3 mn = Vector3.one * 1e9f, mx = -Vector3.one * 1e9f;
                    foreach (var t in kv.Value) { mn = Vector3.Min(mn, v[t[0]]); mx = Vector3.Max(mx, v[t[0]]); }
                    Vector3 c = (mn + mx) * 0.5f;
                    om.wheelCenter[wi] = c;
                    om.wheelRadius = Mathf.Max(om.wheelRadius, (mx.y - mn.y) * 0.5f);
                    om.wheels[wi] = ToMesh(kv.Value, v, vt, vn, -c, asset + "_" + kv.Key);
                }
                else bodyTris.AddRange(kv.Value);
            }
            om.body = ToMesh(bodyTris, v, vt, vn, Vector3.zero, asset + "_body");
            om.body.RecalculateBounds();
            om.bounds = om.body.bounds;
            foreach (var w in om.wheels) if (w == null) Debug.LogWarning("Ceyo: tekerlek eksik " + asset);

            // boya tonunu bul: govde yuzeylerinde alanca en baskin doygun renk tonu
            var hueArea = new float[36];
            for (int i = 0; i + 2 < bodyTris.Count; i += 3)
            {
                var a = bodyTris[i]; var b = bodyTris[i + 1]; var c = bodyTris[i + 2];
                if (a[1] < 0) continue;
                float area = Vector3.Cross(v[b[0]] - v[a[0]], v[c[0]] - v[a[0]]).magnitude * 0.5f;
                Color col = Sample(vt[a[1]]);
                float h, s, val;
                Color.RGBToHSV(col, out h, out s, out val);
                if (s < 0.35f || val < 0.3f) continue;
                hueArea[Mathf.Clamp((int)(h * 36f), 0, 35)] += area;
            }
            int best = 0;
            for (int i = 1; i < 36; i++) if (hueArea[i] > hueArea[best]) best = i;
            float paintHue = (best + 0.5f) / 36f;
            om.paintPixels = new List<int>();
            var shades = new List<float>();
            float maxV = 0.01f;
            for (int i = 0; i < basePx.Length; i++)
            {
                float h, s, val;
                Color.RGBToHSV(basePx[i], out h, out s, out val);
                float dh = Mathf.Abs(h - paintHue); dh = Mathf.Min(dh, 1f - dh);
                if (s > 0.3f && val > 0.15f && dh < 0.05f)
                {
                    om.paintPixels.Add(i); shades.Add(val);
                    if (val > maxV) maxV = val;
                }
            }
            om.paintShade = shades.ToArray();
            for (int i = 0; i < om.paintShade.Length; i++) om.paintShade[i] /= maxV;
            return om;
        }

        static Color Sample(Vector2 uv)
        {
            int w = baseTex.width, h = baseTex.height;
            int x = Mathf.Clamp((int)(uv.x * w), 0, w - 1), y = Mathf.Clamp((int)(uv.y * h), 0, h - 1);
            return basePx[y * w + x];
        }

        static Mesh ToMesh(List<int[]> tris, List<Vector3> v, List<Vector2> vt, List<Vector3> vn, Vector3 offset, string name)
        {
            var verts = new List<Vector3>(); var uvs = new List<Vector2>(); var nrm = new List<Vector3>();
            var map = new Dictionary<long, int>();
            var idx = new List<int>();
            bool hasN = true;
            foreach (var t in tris)
            {
                long key = ((long)t[0] << 40) ^ ((long)(t[1] + 1) << 20) ^ (long)(t[2] + 1);
                int i;
                if (!map.TryGetValue(key, out i))
                {
                    i = verts.Count;
                    verts.Add(v[t[0]] + offset);
                    uvs.Add(t[1] >= 0 ? vt[t[1]] : Vector2.zero);
                    if (t[2] >= 0) nrm.Add(vn[t[2]]); else hasN = false;
                    map[key] = i;
                }
                idx.Add(i);
            }
            var m = new Mesh { name = name };
            if (verts.Count > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            m.SetVertices(verts);
            m.SetUVs(0, uvs);
            m.SetTriangles(idx, 0);
            if (hasN && nrm.Count == verts.Count) m.SetNormals(nrm); else m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        // secilen renge boyanmis doku (model + renk basina bir kez)
        static Texture2D PaintTexture(string asset, ObjModel om, Color col)
        {
            string key = asset + "_" + ColorUtility.ToHtmlStringRGB(col);
            Texture2D t;
            if (paintTex.TryGetValue(key, out t) && t != null) return t;
            var px = (Color32[])basePx.Clone();
            float th, ts, tv;
            Color.RGBToHSV(col, out th, out ts, out tv);
            for (int k = 0; k < om.paintPixels.Count; k++)
            {
                float shade = om.paintShade[k];
                Color c = Color.HSVToRGB(th, ts, Mathf.Clamp01(tv * Mathf.Lerp(0.55f, 1f, shade)));
                px[om.paintPixels[k]] = c;
            }
            t = new Texture2D(baseTex.width, baseTex.height, TextureFormat.RGBA32, false);
            t.SetPixels32(px);
            t.filterMode = FilterMode.Bilinear;
            t.wrapMode = TextureWrapMode.Clamp;
            t.Apply(false, true);
            paintTex[key] = t;
            return t;
        }

        // ------------------------------------------------------------ insa
        public static Parts Build(GameObject root, CarModel m, Color color, bool player, int id)
        {
            // Ceyo City araci (varsa): oyuncu/vitrin tam model, rakipler hafif model
            if (!string.IsNullOrEmpty(m.kcar) && KCar.Exists(m.kcar)) return KCar.Build(root, m, color, player || (Game.I != null && Game.I.quality >= 2));   // YUKSEK ve ULTRA: rakipler de tam detayli
            var om = Load(m.asset);
            var p = new Parts();
            Vector3 size = om.bounds.size;
            float objLen = Mathf.Max(0.1f, size.z);
            float S = m.length / objLen;
            p.length = size.z * S; p.width = size.x * S; p.height = size.y * S;
            p.wheelRadius = om.wheelRadius * S;
            m.width = p.width;

            var bodyGo = new GameObject("Govde");
            bodyGo.transform.SetParent(root.transform, false);
            p.body = bodyGo.transform;

            // govde mesh'i olceklenmis kopya (ezilme icin arac basina ayri)
            var mesh = Object.Instantiate(om.body);
            var verts = mesh.vertices;
            Vector3 shift = new Vector3(-om.bounds.center.x, 0, -om.bounds.center.z);
            for (int i = 0; i < verts.Length; i++) verts[i] = (verts[i] + shift) * S;
            mesh.vertices = verts;
            mesh.RecalculateBounds();

            p.paint = Res.Lit(Color.white, 0.62f, 0.25f, PaintTexture(m.asset, om, color), Vector2.one);
            var bgo = MeshBuilder.Make("Kaporta", mesh, p.paint, p.body, true, true);
            p.bodyFilter = bgo.GetComponent<MeshFilter>();

            var wheelMat = Res.Cached("kenneyWheel", () => Res.Lit(Color.white, 0.35f, 0.1f, baseTex, Vector2.one));
            for (int i = 0; i < 4; i++)
            {
                var pivot = new GameObject("TekerPivot" + i).transform;
                pivot.SetParent(p.body, false);
                Vector3 c = (om.wheelCenter[i] + shift) * S;
                pivot.localPosition = c;
                p.wheelLocal[i] = c;
                var w = MeshBuilder.Make("Teker" + i, om.wheels[i], wheelMat, pivot, true, true);
                w.transform.localScale = Vector3.one * S;
                p.wheelPivots[i] = pivot;
                p.wheels[i] = w.transform;
            }

            float L = p.length, W = p.width, H = p.height;
            // stop lambalari (fren isigi icin emissive), farlar
            p.tail = Res.Emissive(new Color(0.5f, 0.02f, 0.03f), new Color(1.6f, 0.05f, 0.1f), 0.9f);
            var tl = new MeshBuilder();
            var hl = new MeshBuilder();
            for (int s = -1; s <= 1; s += 2)
            {
                tl.Box(Matrix4x4.Translate(new Vector3(s * W * 0.33f, H * 0.42f, -L * 0.5f + 0.02f)), new Vector3(W * 0.2f, 0.09f, 0.06f), 0f, true, true);
                hl.Box(Matrix4x4.Translate(new Vector3(s * W * 0.33f, H * 0.36f, L * 0.5f - 0.02f)), new Vector3(W * 0.18f, 0.08f, 0.06f), 0f, true, true);
            }
            MeshBuilder.Make("Stoplar", tl.ToMesh("Stoplar"), p.tail, p.body, false, false);
            MeshBuilder.Make("Farlar", hl.ToMesh("Farlar"), headMat, p.body, false, false);

            for (int s = 0; s < 2; s++)
            {
                float sx = s == 0 ? -1 : 1;
                var tp = new GameObject("StopNokta" + s).transform;
                tp.SetParent(p.body, false);
                tp.localPosition = new Vector3(sx * W * 0.33f, H * 0.42f, -L * 0.5f - 0.05f);
                p.tailPoints[s] = tp;
                var ex = new GameObject("Egzoz" + s).transform;
                ex.SetParent(p.body, false);
                ex.localPosition = new Vector3(sx * W * 0.22f, p.wheelRadius * 0.7f, -L * 0.5f - 0.1f);
                p.exhaust[s] = ex;
            }
            return p;
        }
    }
}
