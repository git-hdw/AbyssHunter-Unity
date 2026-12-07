using System.Collections.Generic;
using UnityEngine;

namespace AbyssHunter.Combat
{
    public sealed class HitImpactVfx : MonoBehaviour
    {
        private const int WarmSlots = 6;
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorProperty = Shader.PropertyToID("_Color");
        private static readonly GradientAlphaKey[] Fade = { new(1f, 0f), new(0f, 1f) };
        private static HitImpactVfx pool;

        private sealed class Impact
        {
            public readonly ParticleSystem Particles;
            public readonly ParticleSystemRenderer Renderer;
            public readonly Gradient LifetimeColor = new();
            public readonly GradientColorKey[] Tint = { new(Color.white, 0f), new(Color.white, 1f) };

            public Impact(ParticleSystem particles, ParticleSystemRenderer renderer)
            {
                Particles = particles;
                Renderer = renderer;
            }
        }

        private readonly List<Impact> slots = new(WarmSlots);
        private Material sharedMaterial;
        private MaterialPropertyBlock paint;
        private bool hasBaseColor, hasColor;

        internal static void Warmup()
        {
            var current = GetPool();
            while (current.slots.Count < WarmSlots) current.CreateImpact();
        }

        public static void Spawn(Vector3 position, Color color) => GetPool().PlayImpact(position, color);

        private static HitImpactVfx GetPool()
        {
            if (pool == null) pool = new GameObject("Hit impact pool").AddComponent<HitImpactVfx>();
            return pool;
        }

        private void Awake()
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            sharedMaterial = new Material(shader) { name = "Hit impact runtime material", color = Color.white };
            hasBaseColor = sharedMaterial.HasProperty(BaseColor);
            hasColor = sharedMaterial.HasProperty(ColorProperty);
            paint = new MaterialPropertyBlock();
        }

        private void OnDestroy()
        {
            if (pool == this) pool = null;
            Destroy(sharedMaterial);
        }

        private void PlayImpact(Vector3 position, Color color)
        {
            Impact impact = null;
            foreach (var candidate in slots)
            {
                if (candidate.Particles.gameObject.activeSelf) continue;
                impact = candidate;
                break;
            }
            if (impact == null) impact = CreateImpact();

            var system = impact.Particles;
            system.transform.position = position;
            var main = system.main;
            main.startColor = color;
            impact.Tint[0] = new GradientColorKey(color, 0f);
            impact.LifetimeColor.SetKeys(impact.Tint, Fade);
            var overLifetime = system.colorOverLifetime;
            overLifetime.color = impact.LifetimeColor;
            if (hasBaseColor) paint.SetColor(BaseColor, color);
            if (hasColor) paint.SetColor(ColorProperty, color);
            impact.Renderer.SetPropertyBlock(paint);

            system.gameObject.SetActive(true);
            system.Play(false);
        }

        private Impact CreateImpact()
        {
            var holder = new GameObject("HitImpact");
            holder.SetActive(false);
            holder.transform.SetParent(transform, false);
            var particles = holder.AddComponent<ParticleSystem>();
            var renderer = holder.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.sharedMaterial = sharedMaterial;

            var main = particles.main;
            main.playOnAwake = false;
            main.loop = false;
            main.stopAction = ParticleSystemStopAction.Disable;
            main.duration = .2f;
            main.startLifetime = .28f;
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.6f, 3.4f);
            main.startSize = new ParticleSystem.MinMaxCurve(.08f, .16f);
            main.gravityModifier = .6f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 24;

            var emission = particles.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 14, 18) });

            var shape = particles.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = .12f;

            var size = particles.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0f));

            var color = particles.colorOverLifetime;
            color.enabled = true;
            var impact = new Impact(particles, renderer);
            slots.Add(impact);
            return impact;
        }
    }
}
