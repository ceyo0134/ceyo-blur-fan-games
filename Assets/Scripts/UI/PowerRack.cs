using System.Collections.Generic;
using UnityEngine;

namespace CeyoRush
{
    // Aracin arka tamponuna monte edilmis 3D guc envanteri (3 yuva).
    // Aracin govde transform'unun cocugudur: takla, yuvarlanma, ziplama, egilme ile birlikte ayni eksende doner.
    // Kendi yonunu duzeltmez; sadece carpisma/inis titresimi ve atalet salinimi (yerel yay) uygular.
    public class PowerRack : MonoBehaviour
    {
        class Slot
        {
            public Transform root, icon, frame, halo;
            public GameObject back;
            public MeshFilter iconFilter;
            public Material iconMat, frameMat, backMat, haloMat;
            public PowerType? shown; public int shownCharge;
            public float pop;     // toplama animasyonu
            public float flash;   // kullanim parlamasi
            public float slide;   // kaydirma (soldan bosalan yuva)
            public float scale = 1f;
        }

        class Launch
        {
            public Transform t; public Material mat; public Color col; public float age; public Vector3 from; public float spin;
            public Transform ring; public Material ringMat;
        }

        Car car;
        readonly Slot[] slots = new Slot[3];
        readonly List<Launch> launches = new List<Launch>();
        Vector3 basePos;
        Quaternion baseRot;
        Vector3 joltPos, joltPosVel, joltRot, joltRotVel;
        float prevVf;
        static Mesh panelMesh, frameMesh, haloMesh, ringMesh;
        public const float Spacing = 0.86f;

        public static PowerRack Attach(Car c)
        {
            var go = new GameObject("GucRafi3D");
            go.transform.SetParent(c.parts.body, false);   // govdeye bagli: takla ile birlikte doner
            var r = go.AddComponent<PowerRack>();
            r.Init(c);
            return r;
        }

        // aracin gercek modelinden (govde altindaki tum mesh'ler) arka tamponun yerini hesapla
        static Vector3 RearMount(Car c, out float fit)
        {
            fit = Mathf.Clamp(c.parts.width * 0.92f / (Spacing * 2f + 0.8f), 0.55f, 1f);
            Transform body = c.parts.body;
            bool any = false;
            Vector3 mn = Vector3.zero, mx = Vector3.zero;
            foreach (var mf in body.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf.sharedMesh == null) continue;
                var mr = mf.GetComponent<MeshRenderer>();
                if (mr == null || !mr.enabled) continue;
                string n = mf.name.ToLowerInvariant();
                if (n.Contains("glow") || n.Contains("parilti") || n.Contains("kalkan") || n.Contains("far") || n.Contains("raf")) continue;
                Bounds b = mf.sharedMesh.bounds;
                Matrix4x4 m = body.worldToLocalMatrix * mf.transform.localToWorldMatrix;
                for (int k = 0; k < 8; k++)
                {
                    Vector3 cpt = b.center + Vector3.Scale(b.extents, new Vector3((k & 1) == 0 ? -1 : 1, (k & 2) == 0 ? -1 : 1, (k & 4) == 0 ? -1 : 1));
                    Vector3 q = m.MultiplyPoint3x4(cpt);
                    if (!any) { mn = mx = q; any = true; }
                    else { mn = Vector3.Min(mn, q); mx = Vector3.Max(mx, q); }
                }
            }
            if (!any || mx.z - mn.z < 1f)
                return new Vector3(0, Mathf.Clamp(c.parts.height * 0.6f, 0.8f, 1.45f), -(c.parts.length * 0.5f + 0.45f));
            float hgt = mx.y - mn.y;
            fit = Mathf.Clamp((mx.x - mn.x) * 0.92f / (Spacing * 2f + 0.8f), 0.55f, 1f);
            // arka tamponun tam arkasi: montaj kollari tampona degecek kadar yakin, bagaj kapagi hizasinda
            float y = Mathf.Clamp(mn.y + hgt * 0.55f, mn.y + 0.5f, mn.y + 1.4f);
            return new Vector3((mn.x + mx.x) * 0.5f, y + 0.3f * fit, mn.z - 0.42f * fit);
        }

        static void BuildMeshes()
        {
            if (panelMesh != null) return;
            // pahli kare (sekizgen) panel ve cercevesi, XY duzleminde
            var outer = Octagon(0.34f, 0.09f);
            var inner = Octagon(0.30f, 0.075f);
            var mb = new MeshBuilder();
            int c = mb.Vert(Vector3.zero, new Vector2(0.5f, 0.5f));
            int first = mb.Count;
            foreach (var p in inner) mb.Vert(p, new Vector2(p.x + 0.5f, p.y + 0.5f));
            for (int i = 0; i < inner.Length; i++) mb.Tri(c, first + (i + 1) % inner.Length, first + i);
            panelMesh = mb.ToMesh("RafPanel", false);
            mb.Clear();
            for (int i = 0; i < outer.Length; i++)
            {
                int j = (i + 1) % outer.Length;
                mb.Quad(inner[i], outer[i], outer[j], inner[j]);
            }
            // alt kosede kisa vurgu cizgisi
            mb.Quad(new Vector3(-0.2f, -0.39f, 0), new Vector3(-0.2f, -0.365f, 0), new Vector3(0.2f, -0.365f, 0), new Vector3(0.2f, -0.39f, 0));
            frameMesh = mb.ToMesh("RafCerceve", false);
            mb.Clear();
            mb.Quad(new Vector3(-0.5f, -0.5f, 0), new Vector3(-0.5f, 0.5f, 0), new Vector3(0.5f, 0.5f, 0), new Vector3(0.5f, -0.5f, 0),
                new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0));
            haloMesh = mb.ToMesh("RafHale", false);
            mb.Clear();
            mb.FlatRing(Matrix4x4.TRS(Vector3.zero, Quaternion.Euler(90, 0, 0), Vector3.one), 0.85f, 1f, 40);
            ringMesh = mb.ToMesh("RafHalka", false);
        }

        static Vector3[] Octagon(float h, float ch)
        {
            return new[]
            {
                new Vector3(-h + ch, h, 0), new Vector3(h - ch, h, 0), new Vector3(h, h - ch, 0), new Vector3(h, -h + ch, 0),
                new Vector3(h - ch, -h, 0), new Vector3(-h + ch, -h, 0), new Vector3(-h, -h + ch, 0), new Vector3(-h, h - ch, 0)
            };
        }

        void Init(Car c)
        {
            car = c;
            BuildMeshes();
            // arka tamponun hemen arkasi ve biraz ustu; kameraya (arkaya-yukari) bakacak sekilde egik
            // her aracin kendi olcusune gore: tamponun arkasi, govde yuksekliginin ~%60'i
            float fit;
            basePos = RearMount(c, out fit);
            transform.localScale = Vector3.one * fit;   // raf aracin genisligine sigar
            baseRot = Quaternion.Euler(22f, 0, 0);
            transform.localPosition = basePos;
            transform.localRotation = baseRot;

            // tampon ile raf arasinda baglanti kollari (fiziksel montaj hissi)
            var arms = new MeshBuilder();
            for (int s = -1; s <= 1; s += 2)
                arms.Box(Matrix4x4.TRS(new Vector3(s * 0.5f, -0.28f, 0.28f), Quaternion.Euler(-35, 0, 0), Vector3.one), new Vector3(0.05f, 0.05f, 0.62f), 0f, true, true);
            arms.Box(Matrix4x4.TRS(new Vector3(0, -0.36f, 0.04f), Quaternion.identity, Vector3.one), new Vector3(Spacing * 2 + 0.5f, 0.04f, 0.05f), 0f, true, true);
            MeshBuilder.Make("MontajKollari", arms.ToMesh("MontajKollari"), Res.Lit(new Color(0.08f, 0.09f, 0.11f), 0.7f, 0.8f), transform, false, false);

            for (int i = 0; i < 3; i++)
            {
                var s = new Slot();
                s.root = new GameObject("Yuva" + i).transform;
                s.root.SetParent(transform, false);
                s.root.localPosition = SlotPos(i);
                s.root.localRotation = Quaternion.Euler(0, (i - 1) * -10f, 0);

                s.backMat = Res.Alpha(new Color(0.02f, 0.05f, 0.12f, 0.6f));
                s.backMat.renderQueue = 3000;
                s.back = MeshBuilder.Make("Panel", panelMesh, s.backMat, s.root, false, false);

                s.haloMat = Res.Add(new Color(1, 1, 1, 0), Res.Glow);
                s.haloMat.renderQueue = 3001;
                s.halo = MeshBuilder.Make("Hale", haloMesh, s.haloMat, s.root, false, false).transform;
                s.halo.localPosition = new Vector3(0, 0, -0.02f);
                s.halo.localScale = Vector3.one * 0.75f;

                s.frameMat = Res.Add(new Color(0.4f, 0.5f, 0.6f, 0.4f));
                s.frameMat.renderQueue = 3002;
                s.frame = MeshBuilder.Make("Cerceve", frameMesh, s.frameMat, s.root, false, false).transform;
                s.frame.localPosition = new Vector3(0, 0, -0.01f);

                // guc karti (oyuncunun ikon tasarimi), yuva cercevesinin onunde
                s.iconMat = Res.Alpha(Color.white, PowerInfo.Tex(PowerType.Nitro));
                s.iconMat.renderQueue = 3003;
                var ic = MeshBuilder.Make("Kart", PowerInfo.CardMesh(), s.iconMat, s.root, false, false);
                s.icon = ic.transform;
                s.iconFilter = ic.GetComponent<MeshFilter>();
                s.icon.localPosition = new Vector3(0, 0, -0.06f);
                s.icon.gameObject.SetActive(false);
                slots[i] = s;
            }
            car.OnItemGained += Gained;
            car.OnItemUsed += Used;
        }

        // 3D yuvalarin ekrandaki alanlari: dokununca / tiklayinca o guc secilir
        void UpdateTapRects()
        {
            var cam = Camera.main;
            PlayerInput.rackRectCount = 0;
            if (cam == null || !gameObject.activeInHierarchy) return;
            for (int i = 0; i < 3; i++)
            {
                var r = slots[i].root;
                float xmin = float.MaxValue, ymin = float.MaxValue, xmax = float.MinValue, ymax = float.MinValue;
                bool behind = false;
                for (int k = 0; k < 4; k++)
                {
                    Vector3 lp = new Vector3((k & 1) == 0 ? -0.5f : 0.5f, (k & 2) == 0 ? -0.45f : 0.45f, 0);
                    Vector3 sp = cam.WorldToScreenPoint(r.TransformPoint(lp));
                    if (sp.z < 0.1f) { behind = true; break; }
                    float y = Screen.height - sp.y;
                    xmin = Mathf.Min(xmin, sp.x); xmax = Mathf.Max(xmax, sp.x);
                    ymin = Mathf.Min(ymin, y); ymax = Mathf.Max(ymax, y);
                }
                if (behind) { PlayerInput.rackRects[i] = Rect.zero; continue; }
                // parmakla kolay basilsin diye en az ~70 px
                float pad = Mathf.Max(0f, (Screen.height * 0.065f - (xmax - xmin)) * 0.5f);
                PlayerInput.rackRects[i] = Rect.MinMaxRect(xmin - pad, ymin - pad, xmax + pad, ymax + pad);
            }
            PlayerInput.rackRectCount = 3;
        }

        void OnDisable() { PlayerInput.rackRectCount = 0; }

        static Vector3 SlotPos(int i)
        {
            // hafif yay: kenar yuvalar biraz one (araca) dogru
            return new Vector3((i - 1) * Spacing, 0, Mathf.Abs(i - 1) * 0.12f);
        }

        // ------------------------------------------------ olaylar
        void Gained(int index, PowerType t)
        {
            if (index < 0 || index > 2) return;
            var s = slots[index];
            s.pop = 1f;
            Show(s, t);
            FX.Energy(s.root.position, PowerInfo.Col(t), 14, 3f);
        }

        void Used(int index, PowerType t)
        {
            if (index < 0 || index > 2) return;
            var s = slots[index];
            s.flash = 1f;
            // ikonun bir kopyasi yuvadan firlar (3D, aracla ayni uzayda)
            var l = new Launch();
            l.col = PowerInfo.Col(t);
            l.mat = Res.Add(new Color(1f, 1f, 1f, 1f), PowerInfo.Tex(t));
            l.mat.renderQueue = 3005;
            l.t = MeshBuilder.Make("Firlayan", PowerInfo.CardMesh(), l.mat, transform, false, false).transform;
            l.from = SlotPos(index) + new Vector3(0, 0, -0.06f);
            l.t.localPosition = l.from;
            l.t.localRotation = s.icon.localRotation;
            l.t.localScale = s.icon.localScale;
            l.spin = Random.value < 0.5f ? -1f : 1f;
            l.ringMat = Res.Add(new Color(l.col.r, l.col.g, l.col.b, 1f), Res.Glow);
            l.ringMat.renderQueue = 3004;
            l.ring = MeshBuilder.Make("Halka", ringMesh, l.ringMat, transform, false, false).transform;
            l.ring.localPosition = SlotPos(index) + new Vector3(0, 0, -0.05f);
            l.ring.localRotation = s.root.localRotation;
            launches.Add(l);
            // sagdaki yuvalar bosalan yere kayar
            for (int j = index + 1; j < 3; j++) slots[j].slide = Spacing;
            Jolt(0.25f);
        }

        public void Jolt(float k)
        {
            joltPosVel += new Vector3(Random.Range(-1f, 1f), Random.Range(-0.4f, 1f), Random.Range(-0.5f, 0.5f)) * k * 1.6f;
            joltRotVel += new Vector3(Random.Range(-1f, 1f), Random.Range(-1f, 1f), Random.Range(-1f, 1f)) * k * 260f;
        }

        void Show(Slot s, PowerType? t)
        {
            s.shown = t;
            if (t.HasValue)
            {
                Color c = PowerInfo.Col(t.Value);
                s.iconMat.SetTexture("_MainTex", PowerInfo.Tex(t.Value));
                s.icon.gameObject.SetActive(true);
                s.back.SetActive(false);
            }
            else { s.icon.gameObject.SetActive(false); s.back.SetActive(true); }
        }

        // ------------------------------------------------ guncelleme (arac gorselinden sonra)
        public void Tick(float dt)
        {
            if (dt <= 0) return;
            // yay: titresim + atalet salinimi (araca gore yerel; yonu asla dunyaya gore duzeltmez)
            float vf = car.ForwardSpeed;
            float accel = (vf - prevVf) / dt;
            prevVf = vf;
            Vector3 swayTarget = new Vector3(Mathf.Clamp(accel * 0.25f, -6f, 6f), Mathf.Clamp(-car.yawRate * 5f, -8f, 8f), Mathf.Clamp(car.yawRate * vf * 0.12f, -7f, 7f));
            const float k = 140f, d = 11f;
            joltPosVel += (-k * joltPos - d * joltPosVel) * dt;
            joltPos += joltPosVel * dt;
            joltRotVel += (-k * (joltRot - swayTarget) - d * joltRotVel) * dt;
            joltRot += joltRotVel * dt;
            transform.localPosition = basePos + Vector3.ClampMagnitude(joltPos, 0.25f);
            transform.localRotation = baseRot * Quaternion.Euler(joltRot);

            // envanteri gercek oyun durumuyla esitle
            float t = Time.time;
            for (int i = 0; i < 3; i++)
            {
                var s = slots[i];
                PowerType? want = i < car.items.Count ? car.items[i] : (PowerType?)null;
                if (want != s.shown) { Show(s, want); s.shownCharge = 0; }
                if (want == PowerType.Bolt)
                {   // Simsek: kalan atis sayisina gore ikon (3, 2, 1)
                    int ch = car.ChargesAt(i);
                    if (ch != s.shownCharge) { s.shownCharge = ch; s.iconMat.SetTexture("_MainTex", PowerInfo.BoltTex(ch)); }
                }
                bool has = want.HasValue;
                bool sel = has && i == car.slot;
                Color c = has ? PowerInfo.Col(want.Value) : new Color(0.5f, 0.6f, 0.7f);

                s.pop = Mathf.MoveTowards(s.pop, 0, dt * 2.5f);
                s.flash = Mathf.MoveTowards(s.flash, 0, dt * 3f);
                s.slide = Mathf.MoveTowards(s.slide, 0, dt * Spacing * 6f);
                float targetScale = sel ? 1.15f : (has ? 0.92f : 0.82f);
                s.scale = Mathf.Lerp(s.scale, targetScale, 1f - Mathf.Exp(-12f * dt));
                float popScale = 1f + Mathf.Sin(s.pop * Mathf.PI) * 0.45f;
                s.root.localScale = Vector3.one * s.scale * popScale;
                s.root.localPosition = SlotPos(i) + new Vector3(s.slide, sel ? 0.06f + Mathf.Sin(t * 4f) * 0.015f : 0f, sel ? -0.06f : 0f);

                // kart: hafif salinir; toplaninca bir tur doner (3D)
                if (has)
                {
                    float spin = s.pop * 360f;
                    s.icon.localRotation = Quaternion.Euler(Mathf.Sin(t * 1.7f + i) * 8f, Mathf.Sin(t * 1.3f + i * 2f) * 12f + spin, 0);
                    s.icon.localScale = Vector3.one * (sel ? 0.9f : 0.78f);
                    float br = sel ? 1f : 0.72f;
                    s.iconMat.SetColor("_Color", new Color(br, br, br, 1f));
                }

                float pulse = sel ? 0.75f + Mathf.Sin(t * 6f) * 0.25f : 1f;
                Color fc = has ? Color.Lerp(c, Color.white, sel ? 0.35f : 0f) : c;
                float fa = has ? (sel ? 0.9f : 0.0f) : 0.22f;
                fa = Mathf.Max(fa * pulse, s.flash);
                s.frameMat.SetColor("_Color", new Color(fc.r, fc.g, fc.b, fa));
                s.backMat.SetColor("_Color", sel ? new Color(0.03f, 0.08f, 0.18f, 0.75f) : new Color(0.02f, 0.04f, 0.1f, has ? 0.55f : 0.3f));
                float ha = has ? (sel ? 0.55f * pulse : 0.2f) : 0f;
                ha = Mathf.Max(ha, s.flash * 0.9f, s.pop * 0.8f);
                s.haloMat.SetColor("_Color", new Color(c.r, c.g, c.b, ha));
                s.halo.localScale = Vector3.one * (0.75f + s.flash * 0.5f);
            }
            UpdateTapRects();

            // kullanim animasyonlari: ikon yuvadan yukari-ileri firlar, buyur, doner, soner
            for (int i = launches.Count - 1; i >= 0; i--)
            {
                var l = launches[i];
                l.age += dt;
                float a = Mathf.Clamp01(l.age / 0.5f);
                float e = 1f - (1f - a) * (1f - a);
                l.t.localPosition = l.from + new Vector3(0, e * 0.9f, -e * 0.6f);
                l.t.localRotation = Quaternion.Euler(0, l.spin * e * 360f, e * 25f * l.spin);
                l.t.localScale = Vector3.one * Mathf.Lerp(0.9f, 1.6f, e);
                l.mat.SetColor("_Color", new Color(1f, 1f, 1f, 1f - a));
                float rs = Mathf.Lerp(0.3f, 0.9f, e);
                l.ring.localScale = new Vector3(rs, rs, 1f);
                l.ringMat.SetColor("_Color", new Color(l.col.r, l.col.g, l.col.b, (1f - a) * 0.9f));
                if (a >= 1f)
                {
                    Destroy(l.t.gameObject); Destroy(l.mat);
                    Destroy(l.ring.gameObject); Destroy(l.ringMat);
                    launches.RemoveAt(i);
                }
            }
        }

        // bazi ikon modelleri yatay (z ekseninde) uretildi; rafta dik dursunlar
        static Quaternion IconBase(PowerType t)
        {
            switch (t)
            {
                case PowerType.Missile:
                case PowerType.Bolt: return Quaternion.Euler(-90, 0, 0);
                default: return Quaternion.identity;
            }
        }

        void OnDestroy()
        {
            if (car != null) { car.OnItemGained -= Gained; car.OnItemUsed -= Used; }
            foreach (var l in launches) { if (l.mat != null) Destroy(l.mat); if (l.ringMat != null) Destroy(l.ringMat); }
        }
    }
}
