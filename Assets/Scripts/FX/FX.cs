using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace CeyoRush
{
    // Paylasilan parcacik sistemleri (Emit ile) ve gecici isiklar.
    public static class FX
    {
        static ParticleSystem sparks, smoke, fire, flash, debris, electric, energy, tire, nitro, dust, repair, speedLines;
        static readonly List<Light> lights = new List<Light>();
        static readonly List<float> lightLife = new List<float>();
        static readonly List<float> lightMax = new List<float>();
        public static float quality = 1f;
        static Transform root;

        public static void Init(Transform parent)
        {
            root = new GameObject("FX").transform;
            root.SetParent(parent, false);
            var add = Res.ParticleAdd;
            var alpha = Res.ParticleAlpha;
            var streakAdd = new Material(Res.AdditiveSh) { mainTexture = Res.Streak };
            sparks = Make("Kivilcim", streakAdd, 600, ParticleSystemRenderMode.Stretch, 0.05f, 9f);
            smoke = Make("Duman", alpha, 700, ParticleSystemRenderMode.Billboard, 0f, -0.15f);
            fire = Make("Ates", add, 500, ParticleSystemRenderMode.Billboard, 0f, -0.3f);
            flash = Make("Parlama", add, 40, ParticleSystemRenderMode.Billboard, 0f, 0f);
            debris = Make("Enkaz", Res.Lit(new Color(0.08f, 0.08f, 0.08f), 0.3f), 200, ParticleSystemRenderMode.Mesh, 0f, 14f);
            var dr = debris.GetComponent<ParticleSystemRenderer>();
            var cube = new MeshBuilder(); cube.Box(Vector3.zero, Vector3.one); dr.mesh = cube.ToMesh("Parca");
            electric = Make("Elektrik", streakAdd, 400, ParticleSystemRenderMode.Stretch, 0.04f, 0f);
            energy = Make("Enerji", add, 800, ParticleSystemRenderMode.Billboard, 0f, 0f);
            tire = Make("LastikDumani", alpha, 600, ParticleSystemRenderMode.Billboard, 0f, -0.05f);
            nitro = Make("NitroAlev", add, 500, ParticleSystemRenderMode.Stretch, 0.02f, 0f);
            dust = Make("Toz", alpha, 300, ParticleSystemRenderMode.Billboard, 0f, -0.05f);
            repair = Make("Onarim", add, 300, ParticleSystemRenderMode.Billboard, 0f, -0.6f);
            speedLines = Make("HizCizgileri", streakAdd, 300, ParticleSystemRenderMode.Stretch, 0.03f, 0f);

            // boyut buyumesi (duman)
            foreach (var ps in new[] { smoke, tire, dust })
            {
                var sz = ps.sizeOverLifetime;
                sz.enabled = true;
                sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 0.4f, 1, 1.6f));
                var col = ps.colorOverLifetime;
                col.enabled = true;
                var g = new Gradient();
                g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                    new[] { new GradientAlphaKey(0.0f, 0), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(0f, 1) });
                col.color = new ParticleSystem.MinMaxGradient(g);
            }
            foreach (var ps in new[] { fire, flash, energy, nitro, repair, electric, sparks })
            {
                var col = ps.colorOverLifetime;
                col.enabled = true;
                var g = new Gradient();
                g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                    new[] { new GradientAlphaKey(1f, 0), new GradientAlphaKey(0.8f, 0.4f), new GradientAlphaKey(0f, 1) });
                col.color = new ParticleSystem.MinMaxGradient(g);
            }
            {
                var sz = fire.sizeOverLifetime;
                sz.enabled = true;
                sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 1f, 1, 0.3f));
                var fz = flash.sizeOverLifetime;
                fz.enabled = true;
                fz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0, 0.5f, 1, 1.4f));
            }
            {
                var ro = debris.rotationOverLifetime;
                ro.enabled = true;
                ro.x = new ParticleSystem.MinMaxCurve(-8f, 8f);
                ro.y = new ParticleSystem.MinMaxCurve(-8f, 8f);
                ro.z = new ParticleSystem.MinMaxCurve(-8f, 8f);
            }

            for (int i = 0; i < 4; i++)
            {
                var lg = new GameObject("PatlamaIsigi");
                lg.transform.SetParent(root, false);
                var l = lg.AddComponent<Light>();
                l.type = LightType.Point;
                l.range = 30f;
                l.color = new Color(1f, 0.6f, 0.3f);
                l.intensity = 0;
                l.enabled = false;
                l.shadows = LightShadows.None;
                lights.Add(l); lightLife.Add(0); lightMax.Add(1);
            }
        }

        static ParticleSystem Make(string name, Material mat, int max, ParticleSystemRenderMode mode, float velScale, float gravity)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = true;
            main.playOnAwake = false;
            main.maxParticles = max;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = 1f;
            main.startSpeed = 0f;
            main.startSize = 1f;
            main.gravityModifier = gravity / 9.81f;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            var em = ps.emission; em.enabled = false;
            var sh = ps.shape; sh.enabled = false;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = mat;
            r.renderMode = mode;
            r.shadowCastingMode = mode == ParticleSystemRenderMode.Mesh ? ShadowCastingMode.On : ShadowCastingMode.Off;
            r.receiveShadows = false;
            if (mode == ParticleSystemRenderMode.Stretch) { r.velocityScale = velScale; r.lengthScale = 1f; }
            r.sortingFudge = 0;
            ps.Play();
            return ps;
        }

        static void Emit(ParticleSystem ps, Vector3 pos, Vector3 vel, float size, float life, Color col)
        {
            var ep = new ParticleSystem.EmitParams();
            ep.position = pos;
            ep.velocity = vel;
            ep.startSize = size;
            ep.startLifetime = life;
            ep.startColor = col;
            ep.rotation = Random.value * 360f;
            ps.Emit(ep, 1);
        }

        static int Q(int n) { return Mathf.Max(1, Mathf.RoundToInt(n * quality)); }

        public static void Sparks(Vector3 pos, Vector3 dir, int count)
        {
            if (sparks == null) return;
            count = Q(count);
            for (int i = 0; i < count; i++)
            {
                Vector3 v = (dir.normalized + Random.insideUnitSphere * 0.8f).normalized * Random.Range(6f, 22f);
                Emit(sparks, pos, v, Random.Range(0.06f, 0.14f), Random.Range(0.2f, 0.6f), new Color(1f, Random.Range(0.6f, 0.85f), 0.3f, 1f));
            }
        }

        public static void Smoke(Vector3 pos, Vector3 vel, float size)
        {
            if (smoke == null) return;
            float g = Random.Range(0.12f, 0.25f);
            Emit(smoke, pos + Random.insideUnitSphere * 0.2f, vel + Vector3.up * Random.Range(1f, 2.5f) + Random.insideUnitSphere * 0.6f, size * Random.Range(0.8f, 1.3f), Random.Range(1.2f, 2.2f), new Color(g, g, g, 0.55f));
        }

        public static void Fire(Vector3 pos, Vector3 vel, float size = 1f)
        {
            if (fire == null) return;
            Emit(fire, pos + Random.insideUnitSphere * 0.2f * size, vel + Vector3.up * Random.Range(1f, 3f), Random.Range(0.6f, 1.2f) * size, Random.Range(0.2f, 0.45f), new Color(1f, Random.Range(0.35f, 0.6f), 0.12f, 1f));
        }

        public static void Explosion(Vector3 pos, float scale)
        {
            if (flash == null) return;
            Emit(flash, pos, Vector3.zero, 9f * scale, 0.25f, new Color(1f, 0.85f, 0.6f, 1f));
            int n = Q((int)(26 * scale));
            for (int i = 0; i < n; i++)
            {
                Vector3 v = Random.insideUnitSphere * 9f * scale + Vector3.up * 4f;
                Emit(fire, pos + Random.insideUnitSphere * scale, v, Random.Range(1.5f, 3.2f) * scale, Random.Range(0.35f, 0.8f), new Color(1f, Random.Range(0.3f, 0.65f), 0.1f, 1f));
            }
            for (int i = 0; i < Q((int)(14 * scale)); i++)
            {
                float g = Random.Range(0.08f, 0.2f);
                Emit(smoke, pos + Random.insideUnitSphere * 1.5f * scale, Random.insideUnitSphere * 4f + Vector3.up * 3f, Random.Range(2.5f, 4.5f) * scale, Random.Range(1.5f, 3f), new Color(g, g, g, 0.7f));
            }
            Sparks(pos, Vector3.up, (int)(30 * scale));
            for (int i = 0; i < Q((int)(10 * scale)); i++)
                Emit(debris, pos, Random.insideUnitSphere * 10f + Vector3.up * 8f, Random.Range(0.1f, 0.35f), Random.Range(1f, 2f), Color.white);
            // isik
            for (int i = 0; i < lights.Count; i++)
            {
                if (lightLife[i] <= 0)
                {
                    lights[i].transform.position = pos + Vector3.up;
                    lights[i].enabled = true;
                    lightLife[i] = 0.45f; lightMax[i] = 0.45f;
                    lights[i].range = 25f * scale + 10f;
                    break;
                }
            }
        }

        public static void Electric(Vector3 pos, int count)
        {
            if (electric == null) return;
            for (int i = 0; i < Q(count); i++)
            {
                Vector3 v = Random.insideUnitSphere * 12f;
                Emit(electric, pos + Random.insideUnitSphere * 0.5f, v, Random.Range(0.08f, 0.16f), Random.Range(0.08f, 0.22f), new Color(0.6f, 0.9f, 1f, 1f));
            }
            Emit(energy, pos, Vector3.zero, Random.Range(1f, 2f), 0.1f, new Color(0.4f, 0.7f, 1f, 0.6f));
        }

        public static void Energy(Vector3 pos, Color c, int count, float speed)
        {
            if (energy == null) return;
            for (int i = 0; i < Q(count); i++)
            {
                Vector3 v = Random.onUnitSphere * speed * Random.Range(0.4f, 1f);
                Emit(energy, pos, v, Random.Range(0.25f, 0.7f), Random.Range(0.3f, 0.7f), new Color(c.r, c.g, c.b, 1f));
            }
        }

        public static void TireSmoke(Vector3 pos, Vector3 vel)
        {
            if (tire == null || Random.value > quality) return;
            float g = Random.Range(0.6f, 0.8f);
            Emit(tire, pos + Random.insideUnitSphere * 0.2f, vel * 0.2f + Vector3.up * Random.Range(0.4f, 1.2f) + Random.insideUnitSphere, Random.Range(1.2f, 2.2f), Random.Range(0.8f, 1.6f), new Color(g, g, g * 1.02f, 0.35f));
        }

        public static void Dust(Vector3 pos, Vector3 vel)
        {
            if (dust == null) return;
            Emit(dust, pos + Random.insideUnitSphere * 0.4f, vel * 0.2f + Vector3.up * 1.2f, Random.Range(1.5f, 2.5f), Random.Range(0.8f, 1.4f), new Color(0.35f, 0.32f, 0.25f, 0.4f));
        }

        public static void NitroFlame(Vector3 pos, Vector3 back, Vector3 carVel, float k = 1f)
        {
            if (nitro == null) return;
            Vector3 v = carVel + back * Random.Range(10f, 18f) + Random.insideUnitSphere * 1.5f;
            Emit(nitro, pos, v, Random.Range(0.25f, 0.45f) * k, Random.Range(0.08f, 0.16f), Color.Lerp(new Color(0.4f, 0.7f, 1f), Color.white, Random.value * 0.5f));
            if (Random.value < 0.5f * k)
                Emit(energy, pos, carVel + back * 6f + Random.insideUnitSphere * 2f, Random.Range(0.2f, 0.4f), 0.35f, new Color(0.6f, 0.85f, 1f, 1f));
        }

        public static void Repair(Vector3 pos)
        {
            if (repair == null) return;
            float a = Random.value * Mathf.PI * 2f;
            Vector3 o = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * Random.Range(1.2f, 2.4f);
            Emit(repair, pos + o + Vector3.up * Random.Range(-0.3f, 0.6f), Vector3.up * Random.Range(1.5f, 3.5f) - o * 0.5f, Random.Range(0.2f, 0.45f), Random.Range(0.5f, 0.9f), new Color(0.5f, 1f, 0.35f, 1f));
            if (Random.value < 0.3f) Emit(sparks, pos + o, Random.insideUnitSphere * 4f + Vector3.up * 3f, 0.08f, 0.3f, new Color(0.9f, 1f, 0.5f, 1f));
        }

        // kameranin onunde hiz cizgileri
        public static void SpeedLines(Camera cam, Vector3 carVel, float amount)
        {
            if (speedLines == null || amount <= 0.01f) return;
            int n = Mathf.RoundToInt(amount * 3f * quality + Random.value);
            for (int i = 0; i < n; i++)
            {
                Vector2 r = Random.insideUnitCircle.normalized * Random.Range(4f, 9f);
                Vector3 p = cam.transform.position + cam.transform.forward * Random.Range(14f, 26f) + cam.transform.right * r.x + cam.transform.up * r.y * 0.6f;
                Vector3 v = carVel - cam.transform.forward * Random.Range(20f, 40f) * amount;
                Emit(speedLines, p, v, Random.Range(0.03f, 0.06f), Random.Range(0.15f, 0.3f), new Color(0.85f, 0.92f, 1f, 0.55f * amount));
            }
        }

        public static void UpdateLights(float dt)
        {
            for (int i = 0; i < lights.Count; i++)
            {
                if (lightLife[i] <= 0) continue;
                lightLife[i] -= dt;
                float k = Mathf.Clamp01(lightLife[i] / lightMax[i]);
                lights[i].intensity = k * k * 6f;
                if (lightLife[i] <= 0) lights[i].enabled = false;
            }
        }

        public static void ClearAll()
        {
            foreach (var ps in new[] { sparks, smoke, fire, flash, debris, electric, energy, tire, nitro, dust, repair, speedLines })
                if (ps != null) ps.Clear();
        }
    }
}
