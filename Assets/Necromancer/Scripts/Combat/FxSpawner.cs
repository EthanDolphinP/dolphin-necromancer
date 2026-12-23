using System.Collections.Generic;
using UnityEngine;

namespace Necro
{
    /// <summary>
    /// Spawns imported particle-effect prefabs into the 2D battle: fits their scale and facing,
    /// forces them to play once, draws them above the units, and cleans them up.
    /// A global cap keeps big fights from drowning in particles.
    /// </summary>
    public static class FxSpawner
    {
        public const int MaxLive = 70;
        public const int SortingBase = 40; // units draw at 8..20, bolts at 30

        static readonly List<GameObject> live = new List<GameObject>();

        public static int LiveCount
        {
            get
            {
                live.RemoveAll(g => g == null);
                return live.Count;
            }
        }

        /// <summary>Spawns the effect at a world position. Returns null when unassigned or over the cap.</summary>
        /// <param name="dir">Optional world direction (e.g. away from the attacker): the prefab's forward (+Z, where cone emitters point) is turned to face it.</param>
        public static GameObject Spawn(NecroAssets.Fx fx, Vector2 pos, float sizeMul = 1f, Transform parent = null, Color? tint = null, bool important = false, Vector2? dir = null)
        {
            if (fx == null || !fx.Valid) return null;
            int cap = important ? MaxLive + 20 : MaxLive;
            if (LiveCount >= cap) return null;

            var rot = fx.prefab.transform.rotation;
            if (dir.HasValue && dir.Value.sqrMagnitude > 0.0001f)
                rot = Quaternion.LookRotation(new Vector3(dir.Value.x, dir.Value.y, 0f), Vector3.back);
            else if (fx.faceCamera) rot = Quaternion.Euler(-90f, 0f, 0f) * rot;
            var go = Object.Instantiate(fx.prefab, new Vector3(pos.x, pos.y, -1f), rot, parent);
            float s = Mathf.Max(0.01f, fx.scale * sizeMul);
            go.transform.localScale = fx.prefab.transform.localScale * s;
            if (parent != null) go.transform.position = new Vector3(pos.x, pos.y, -1f);

            Color t = fx.tint;
            if (tint.HasValue) t *= tint.Value;
            float longest = Prepare(go, s, t, fx.speed, fx.particleSize, fx.recolor);

            var life = go.AddComponent<FxLife>();
            life.stopAt = Mathf.Max(0.05f, fx.life);
            life.destroyAt = life.stopAt + longest + 0.1f;
            live.Add(go);
            return go;
        }

        /// <summary>Makes every particle system one-shot, hierarchy-scaled and drawn above the units. Returns the longest particle lifetime.</summary>
        static float Prepare(GameObject go, float scale, Color tint, float speed, float particleSize, bool recolor)
        {
            float longest = 0.5f;
            foreach (var ps in go.GetComponentsInChildren<ParticleSystem>(true))
            {
                var main = ps.main;
                main.loop = false;
                main.playOnAwake = true;
                main.scalingMode = ParticleSystemScalingMode.Hierarchy;
                main.simulationSpeed = main.simulationSpeed * speed;
                if (main.simulationSpace == ParticleSystemSimulationSpace.World)
                {
                    main.startSpeedMultiplier *= scale;
                    main.gravityModifierMultiplier *= scale;
                }
                if (!Mathf.Approximately(particleSize, 1f))
                {
                    main.startSizeMultiplier *= particleSize;
                    if (main.startSize3D)
                    {
                        main.startSizeXMultiplier *= particleSize;
                        main.startSizeYMultiplier *= particleSize;
                        main.startSizeZMultiplier *= particleSize;
                    }
                }
                if (tint != Color.white)
                {
                    main.startColor = Tint(main.startColor, tint, recolor);
                    var col = ps.colorOverLifetime;
                    if (col.enabled) col.color = Tint(col.color, recolor ? Color.white : tint, recolor);
                }
                longest = Mathf.Max(longest, main.startLifetime.constantMax / Mathf.Max(0.05f, main.simulationSpeed));
                ps.Clear(false);
                ps.Play(false);
            }
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                r.sortingOrder = SortingBase + Mathf.Clamp(r.sortingOrder, -10, 20);
                // Ground-aligned billboards are edge-on to a 2D camera: in this top-down view "the ground" faces the camera.
                if (r is ParticleSystemRenderer pr && (pr.renderMode == ParticleSystemRenderMode.HorizontalBillboard || pr.renderMode == ParticleSystemRenderMode.VerticalBillboard))
                    pr.renderMode = ParticleSystemRenderMode.Billboard;
            }
            foreach (var l in go.GetComponentsInChildren<Light>(true)) l.enabled = false;
            foreach (var a in go.GetComponentsInChildren<AudioSource>(true)) a.enabled = false;
            return longest;
        }

        /// <summary>Multiplies colours by t, or with recolor replaces their hue with t's while keeping brightness and alpha.</summary>
        static Color Apply(Color c, Color t, bool recolor)
        {
            if (!recolor) return c * t;
            float v = Mathf.Max(c.r, Mathf.Max(c.g, c.b));
            return new Color(t.r * v, t.g * v, t.b * v, c.a * t.a);
        }

        static ParticleSystem.MinMaxGradient Tint(ParticleSystem.MinMaxGradient g, Color t, bool recolor)
        {
            switch (g.mode)
            {
                case ParticleSystemGradientMode.Color:
                    return new ParticleSystem.MinMaxGradient(Apply(g.color, t, recolor));
                case ParticleSystemGradientMode.TwoColors:
                    return new ParticleSystem.MinMaxGradient(Apply(g.colorMin, t, recolor), Apply(g.colorMax, t, recolor));
                case ParticleSystemGradientMode.Gradient:
                    return new ParticleSystem.MinMaxGradient(TintGradient(g.gradient, t, recolor));
                case ParticleSystemGradientMode.RandomColor:
                    return new ParticleSystem.MinMaxGradient(TintGradient(g.gradient, t, recolor)) { mode = ParticleSystemGradientMode.RandomColor };
                case ParticleSystemGradientMode.TwoGradients:
                    return new ParticleSystem.MinMaxGradient(TintGradient(g.gradientMin, t, recolor), TintGradient(g.gradientMax, t, recolor));
                default:
                    return g;
            }
        }

        static Gradient TintGradient(Gradient src, Color t, bool recolor)
        {
            if (src == null) return null;
            var keys = src.colorKeys;
            for (int i = 0; i < keys.Length; i++)
            {
                var c = Apply(keys[i].color, t, recolor);
                keys[i].color = new Color(c.r, c.g, c.b, 1f);
            }
            var g = new Gradient { mode = src.mode };
            g.SetKeys(keys, src.alphaKeys);
            return g;
        }
    }

    /// <summary>Stops an effect emitting after a while, then destroys it once its particles have died.</summary>
    public class FxLife : MonoBehaviour
    {
        public float stopAt, destroyAt;
        float t;
        bool stopped;

        void Update()
        {
            t += Time.deltaTime;
            if (!stopped && t >= stopAt)
            {
                stopped = true;
                foreach (var ps in GetComponentsInChildren<ParticleSystem>()) ps.Stop(false, ParticleSystemStopBehavior.StopEmitting);
            }
            if (t >= destroyAt) Destroy(gameObject);
        }
    }
}
