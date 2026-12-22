using UnityEngine;

namespace CeyoRush
{
    // Fotogrametri taramasindan pist cevresi. Dosya (BSC1): sihir, nV, nI, konum(3f), uv(2f), indeks(uint32).
    // Kaynaklar README/LICENSE'ta: Osaka downtown (matousekfoto, CC BY 4.0), Skid Row Los Angeles (Brian Trepanier / CMBC, CC BY 4.0).
    public static class ScanScene
    {
        static Shader sh;

        public static bool Build(string name, Color tint, Transform parent)
        {
            var ta = Resources.Load<TextAsset>("Scan/" + name);
            var tex = Resources.Load<Texture2D>("Scan/" + name + "_tex");
            if (ta == null) return false;
            byte[] d = ta.bytes;
            if (d.Length < 12 || d[0] != (byte)'B' || d[1] != (byte)'S' || d[2] != (byte)'C' || d[3] != (byte)'1') return false;
            int nv = System.BitConverter.ToInt32(d, 4), ni = System.BitConverter.ToInt32(d, 8);
            int o = 12;
            var pos = new Vector3[nv]; var uv = new Vector2[nv];
            var f = new float[nv * 3]; System.Buffer.BlockCopy(d, o, f, 0, nv * 12); o += nv * 12;
            for (int i = 0; i < nv; i++) pos[i] = new Vector3(f[i * 3], f[i * 3 + 1], f[i * 3 + 2]);
            var g = new float[nv * 2]; System.Buffer.BlockCopy(d, o, g, 0, nv * 8); o += nv * 8;
            for (int i = 0; i < nv; i++) uv[i] = new Vector2(g[i * 2], g[i * 2 + 1]);
            var idx = new int[ni]; System.Buffer.BlockCopy(d, o, idx, 0, ni * 4);
            var mesh = new Mesh { name = "Tarama_" + name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.vertices = pos; mesh.uv = uv; mesh.triangles = idx;
            mesh.RecalculateBounds(); mesh.UploadMeshData(true);
            if (sh == null) { sh = Resources.Load<Shader>("Shaders/CeyoScan"); if (sh == null || !sh.isSupported) sh = Shader.Find("Unlit/Texture"); }
            var mat = new Material(sh);
            if (tex != null) mat.mainTexture = tex;
            mat.SetColor("_Color", tint);
            var go = new GameObject("Tarama");
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; mr.receiveShadows = false;
            return true;
        }
    }
}
