using System.Collections.Generic;
using UnityEngine;

namespace IBOfTwo
{
    /// Procedural combat effects (no texture assets): tracers, muzzle flashes, impacts, blood, explosions.
    public class Fx : MonoBehaviour
    {
        public static Fx I;
        ParticleSystem sparks, dust, blood, fire, smoke, shells, flash;
        readonly List<LineRenderer> tracers = new List<LineRenderer>();
        readonly List<float> tracerLife = new List<float>();
        Texture2D soft;
        Material softAdd, softAlpha, tracerMat;
        readonly List<Light> flashes = new List<Light>();
        readonly List<float> flashLife = new List<float>();
        public static bool Low => QualitySettings.GetQualityLevel() == 0;

        public static void Ensure()
        {
            if (I != null) return;
            var go = new GameObject("Fx");
            DontDestroyOnLoad(go);
            I = go.AddComponent<Fx>();
            I.Init();
        }

        void Init()
        {
            soft = new Texture2D(64, 64, TextureFormat.RGBA32, false);
            for (int y = 0; y < 64; y++) for (int x = 0; x < 64; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(31.5f, 31.5f)) / 32f;
                float a = Mathf.Clamp01(1f - d); a = a * a * (3 - 2 * a);
                soft.SetPixel(x, y, new Color(1, 1, 1, a));
            }
            soft.Apply();
            softAdd = new Material(Res.Load<Material>("Gen/Mat/fx_add")); SetupParticleMat(softAdd, true);
            softAlpha = new Material(Res.Load<Material>("Gen/Mat/fx_alpha")); SetupParticleMat(softAlpha, false);
            tracerMat = new Material(Res.Load<Material>("Gen/Mat/fx_add")); SetupParticleMat(tracerMat, true);
            sparks = MakePS("sparks", softAdd, 0.18f, 0.03f, 0.08f, 14f, new Color(1f, 0.8f, 0.4f), 0.6f, true);
            dust = MakePS("dust", softAlpha, 0.9f, 0.2f, 0.6f, 2.2f, new Color(0.55f, 0.5f, 0.45f, 0.6f), 0.15f, false);
            blood = MakePS("blood", softAlpha, 0.45f, 0.08f, 0.22f, 3f, new Color(0.45f, 0.02f, 0.02f, 0.9f), 0.8f, false);
            fire = MakePS("fire", softAdd, 0.6f, 0.8f, 2.2f, 7f, new Color(1f, 0.55f, 0.15f), -0.1f, false);
            smoke = MakePS("smoke", softAlpha, 3.5f, 1.2f, 3.5f, 2f, new Color(0.2f, 0.2f, 0.2f, 0.55f), -0.05f, false);
            flash = MakePS("flash", softAdd, 0.06f, 0.18f, 0.38f, 0.5f, new Color(1f, 0.75f, 0.4f), 0f, false);
            shells = MakePS("shells", softAdd, 0.5f, 0.02f, 0.03f, 2.5f, new Color(1f, 0.85f, 0.4f, 0.8f), 1f, true);
        }

        void SetupParticleMat(Material m, bool additive)
        {
            m.mainTexture = soft;
            m.SetTexture("_BaseMap", soft);
            m.SetTexture("_MainTex", soft);
            m.SetColor("_BaseColor", Color.white);
            m.SetFloat("_Surface", 1);
            m.SetFloat("_Blend", additive ? 2 : 0);
            m.SetOverrideTag("RenderType", "Transparent");
            m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetInt("_DstBlend", (int)(additive ? UnityEngine.Rendering.BlendMode.One : UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha));
            m.SetInt("_ZWrite", 0);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = 3000;
        }

        ParticleSystem MakePS(string n, Material mat, float life, float sizeMin, float sizeMax, float speed, Color c, float gravity, bool stretch)
        {
            var go = new GameObject(n); go.transform.SetParent(transform);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = false; main.playOnAwake = false; main.maxParticles = 600;
            main.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.6f, life);
            main.startSize = new ParticleSystem.MinMaxCurve(sizeMin, sizeMax);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.3f, speed);
            main.startColor = c; main.gravityModifier = gravity;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = ps.emission; em.enabled = false;
            var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Cone; shape.angle = 35; shape.radius = 0.02f;
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(0, 1) });
            col.color = g;
            var sz = ps.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 0.6f, 1, 1.4f));
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = mat;
            if (stretch) { r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = 0.04f; r.lengthScale = 1.5f; }
            ps.Play();
            return ps;
        }

        static void Emit(ParticleSystem ps, Vector3 pos, Vector3 dir, int count)
        {
            var ep = new ParticleSystem.EmitParams { applyShapeToPosition = true };
            ps.transform.position = pos;
            ps.transform.rotation = Quaternion.LookRotation(dir.sqrMagnitude > 0.001f ? dir : Vector3.up);
            ps.Emit(ep, count);
        }

        public static void Impact(Vector3 pos, Vector3 normal, bool flesh, bool metal)
        {
            if (I == null || App.Headless) return;
            if (flesh) { Emit(I.blood, pos, normal, Low ? 5 : 10); return; }
            Emit(I.dust, pos, normal, Low ? 2 : 4);
            if (metal || Random.value < 0.5f) Emit(I.sparks, pos, normal, Low ? 3 : 7);
        }

        public static void Muzzle(Vector3 pos, Vector3 dir, bool silenced)
        {
            if (I == null || App.Headless) return;
            if (!silenced) { Emit(I.flash, pos + dir * 0.08f, dir, 2); I.Flash(pos, new Color(1f, 0.7f, 0.35f), 2.2f, 7f, 0.05f); }
            if (!Low && Random.value < 0.6f) Emit(I.shells, pos - dir * 0.3f, Vector3.up + Random.insideUnitSphere * 0.4f, 1);
        }

        public static void Explosion(Vector3 pos, float radius)
        {
            if (I == null || App.Headless) return;
            Emit(I.fire, pos, Vector3.up, Low ? 25 : 60);
            Emit(I.smoke, pos, Vector3.up, Low ? 10 : 25);
            Emit(I.sparks, pos, Vector3.up, Low ? 15 : 40);
            Emit(I.dust, pos, Vector3.up, 20);
            I.Flash(pos + Vector3.up, new Color(1f, 0.6f, 0.25f), 8f, radius * 3f, 0.35f);
        }

        public static void Tracer(Vector3 a, Vector3 b, Color c)
        {
            if (I == null || App.Headless) return;
            LineRenderer lr = null; int idx = -1;
            for (int i = 0; i < I.tracers.Count; i++) if (I.tracerLife[i] <= 0) { lr = I.tracers[i]; idx = i; break; }
            if (lr == null)
            {
                if (I.tracers.Count >= 64) return;
                var go = new GameObject("tracer"); go.transform.SetParent(I.transform);
                lr = go.AddComponent<LineRenderer>();
                lr.sharedMaterial = I.tracerMat; lr.positionCount = 2; lr.numCapVertices = 0;
                lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; lr.receiveShadows = false;
                I.tracers.Add(lr); I.tracerLife.Add(0); idx = I.tracers.Count - 1;
            }
            // Short streak along the path.
            Vector3 d = b - a; float len = d.magnitude;
            Vector3 start = a + d * Random.Range(0.05f, 0.3f);
            Vector3 end = start + d.normalized * Mathf.Min(len * 0.5f, 6f);
            lr.SetPosition(0, start); lr.SetPosition(1, end);
            lr.startWidth = 0.025f; lr.endWidth = 0.01f;
            lr.startColor = c; lr.endColor = new Color(c.r, c.g, c.b, 0);
            lr.enabled = true;
            I.tracerLife[idx] = 0.06f;
        }

        void Flash(Vector3 pos, Color c, float intensity, float range, float life)
        {
            if (Low && life < 0.1f) return;
            Light l = null; int idx = -1;
            for (int i = 0; i < flashes.Count; i++) if (flashLife[i] <= 0) { l = flashes[i]; idx = i; break; }
            if (l == null)
            {
                if (flashes.Count >= 6) return;
                var go = new GameObject("flash"); go.transform.SetParent(transform);
                l = go.AddComponent<Light>(); l.type = LightType.Point; l.shadows = LightShadows.None;
                flashes.Add(l); flashLife.Add(0); idx = flashes.Count - 1;
            }
            l.transform.position = pos; l.color = c; l.intensity = intensity; l.range = range; l.enabled = true;
            flashLife[idx] = life;
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            for (int i = 0; i < tracers.Count; i++)
                if (tracerLife[i] > 0) { tracerLife[i] -= dt; if (tracerLife[i] <= 0) tracers[i].enabled = false; }
            for (int i = 0; i < flashes.Count; i++)
                if (flashLife[i] > 0) { flashLife[i] -= dt; if (flashLife[i] <= 0) flashes[i].enabled = false; }
        }
    }
}
