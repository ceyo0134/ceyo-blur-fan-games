using System.Collections.Generic;
using UnityEngine;

namespace CeyoRush
{
    // Sehir cevresi: binalar, kopruler, sokak lambalari, viraj oklari, agaclar, vinçler, tribun, start isiklari.
    public class CityBuilder
    {
        readonly Track track;
        readonly Transform root;
        System.Random rnd = new System.Random(1234);
        public Material[] startLights = new Material[5];
        public List<Material> blinkers = new List<Material>();
        public List<Vector3> lampPositions = new List<Vector3>();

        public CityBuilder(Track t, Transform parent) { track = t; root = parent; }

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
            Buildings();
            Lamps();
            Bridges();
            Chevrons();
            Trees();
            Cranes();
            StartArea();
            Billboards();
        }

        void Ground()
        {
            var mb = new MeshBuilder();
            float s = 1600;
            mb.Quad(new Vector3(-s, -0.03f, -s), new Vector3(-s, -0.03f, s), new Vector3(s, -0.03f, s), new Vector3(s, -0.03f, -s),
                new Vector2(0, 0), new Vector2(0, 2 * s / 12f), new Vector2(2 * s / 12f, 2 * s / 12f), new Vector2(2 * s / 12f, 0));
            mb.Build("Zemin", Res.Lit(Color.white, 0.25f, 0f, Res.Ground), root, false, true);
        }

        void Buildings()
        {
            var facades = new MeshBuilder[4];
            for (int i = 0; i < 4; i++) facades[i] = new MeshBuilder();
            var roofs = new MeshBuilder();
            var placed = new List<Vector4>();
            for (float x = -760; x <= 760; x += 34)
                for (float z = -720; z <= 760; z += 34)
                {
                    Vector3 p = new Vector3(x + Range(-8, 8), 0, z + Range(-8, 8));
                    float d = DistToTrack(p);
                    if (d < 46 || d > 260) continue;
                    if (d > 120 && R01() < 0.35f) continue;
                    float w = Range(16, 28), dep = Range(16, 28);
                    int ni = track.NearestGlobal(p);
                    float yaw = Mathf.Atan2(track.F[ni].x, track.F[ni].z) * Mathf.Rad2Deg;
                    // ayak izi pistle carpismasin
                    float half = Mathf.Max(w, dep) * 0.72f;
                    if (d - half < 34) continue;
                    bool overlap = false;
                    foreach (var q in placed)
                        if (Mathf.Abs(q.x - p.x) < (q.w + half) * 0.9f && Mathf.Abs(q.z - p.z) < (q.w + half) * 0.9f) { overlap = true; break; }
                    if (overlap) continue;
                    placed.Add(new Vector4(p.x, 0, p.z, half));
                    float far = Mathf.InverseLerp(40, 260, d);
                    float h = Range(12, 26) + far * Range(10, 70) + (R01() < 0.08f ? 60 : 0);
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
                    // kirmizi uyari isigi (yuksek binalar)
                    if (h > 55)
                        blinkTops.Add(p + Vector3.up * (h + 1.5f));
                }
            for (int i = 0; i < 4; i++)
            {
                var m = Res.Lit(Color.white, 0.6f, 0.1f, Res.Facades[i]);
                m.SetTexture("_EmissionMap", Res.FacadeEmis[i]);
                m.SetColor("_EmissionColor", new Color(1.6f, 1.5f, 1.4f));
                facades[i].Build("Binalar" + i, m, root, true, true);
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
            heads.Build("LambaBaslari", Res.Emissive(new Color(1, 0.9f, 0.7f), new Color(5f, 4.2f, 3f)), root, false, false);
            // yol uzerinde isik havuzlari (ucuz sahte aydinlatma)
            var pools = new MeshBuilder();
            foreach (var lp in lampPositions)
            {
                Vector3 c = new Vector3(lp.x, 0.05f, lp.z);
                float r = 9f;
                pools.Quad(c + new Vector3(-r, 0, -r), c + new Vector3(-r, 0, r), c + new Vector3(r, 0, r), c + new Vector3(r, 0, -r));
            }
            pools.Build("IsikHavuzlari", Res.Add(new Color(1f, 0.75f, 0.45f, 0.16f), Res.Glow), root, false, false);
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
            deck.Build("Kopruler", Res.Lit(new Color(0.5f, 0.5f, 0.5f), 0.25f, 0f, Res.Concrete), root, true, true);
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
            for (int k = 0; k < 220; k++)
            {
                int i = rnd.Next(track.N);
                int s = R01() < 0.5f ? -1 : 1;
                Vector3 p = track.P[i] + track.R[i] * s * Range(Track.WallDist + 4f, Track.WallDist + 14f);
                if (DistToTrack(p) < Track.WallDist + 3f) continue;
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
            Vector3[] spots = { new Vector3(470, 0, 60), new Vector3(-230, 0, -340), new Vector3(60, 0, 560), new Vector3(-420, 0, 330) };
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
