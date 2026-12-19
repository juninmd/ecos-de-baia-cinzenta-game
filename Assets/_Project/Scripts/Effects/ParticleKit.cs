using UnityEngine;

namespace Ecos.Effects
{
    /// <summary>
    /// Fábrica de sistemas de partículas "só emitir" (sem emissão contínua): um por tipo de efeito,
    /// no espaço do mundo, emitidos com <see cref="ParticleSystem.Emit(ParticleSystem.EmitParams,int)"/>.
    /// Nenhum objeto por tiro, nenhum prefab.
    /// </summary>
    public static class ParticleKit
    {
        public struct Spec
        {
            public string Name;
            public Material Material;
            public float Gravity;
            public int Max;
            public bool Stretch;
            public float LengthScale;
            public float VelocityScale;
            public bool Collide;
            public float Bounce;
            public float Drag;
            public float SizeGrowth;   // 1 = mantém; 3 = triplica até o fim (fumaça)
            public bool FadeOut;
            public bool Horizontal;    // deitado no chão (anel de onda)
            public float Noise;
            public bool Rotate;
        }

        public static ParticleSystem Build(Transform parent, Spec spec)
        {
            var go = new GameObject(spec.Name);
            go.transform.SetParent(parent, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.loop = true;
            main.playOnAwake = true;
            main.duration = 1f;
            main.startSpeed = 0f;
            main.startLifetime = 1f;
            main.startSize = 0.1f;
            main.gravityModifier = spec.Gravity;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = Mathf.Max(16, spec.Max);
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            if (spec.Rotate) main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);

            var emission = ps.emission;
            emission.enabled = false;
            var shape = ps.shape;
            shape.enabled = false;

            if (spec.Drag > 0f)
            {
                var limit = ps.limitVelocityOverLifetime;
                limit.enabled = true;
                limit.drag = spec.Drag;
                limit.multiplyDragByParticleSize = false;
                limit.multiplyDragByParticleVelocity = true;
            }

            if (spec.SizeGrowth > 0f && !Mathf.Approximately(spec.SizeGrowth, 1f))
            {
                var size = ps.sizeOverLifetime;
                size.enabled = true;
                size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, spec.SizeGrowth));
            }

            if (spec.FadeOut)
            {
                var col = ps.colorOverLifetime;
                col.enabled = true;
                var g = new Gradient();
                g.SetKeys(
                    new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                    new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.8f, 0.4f), new GradientAlphaKey(0f, 1f) });
                col.color = g;
            }

            if (spec.Noise > 0f)
            {
                var noise = ps.noise;
                noise.enabled = true;
                noise.strength = spec.Noise;
                noise.frequency = 0.6f;
                noise.scrollSpeed = 0.4f;
                noise.quality = ParticleSystemNoiseQuality.Low;
            }

            if (spec.Collide)
            {
                var collision = ps.collision;
                collision.enabled = true;
                collision.type = ParticleSystemCollisionType.World;
                collision.mode = ParticleSystemCollisionMode.Collision3D;
                collision.quality = ParticleSystemCollisionQuality.Low;
                collision.bounce = spec.Bounce;
                collision.dampen = 0.5f;
                collision.lifetimeLoss = 0.1f;
                collision.collidesWith = ~0;
                collision.enableDynamicColliders = false;
            }

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            if (spec.Material != null) renderer.sharedMaterial = spec.Material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            if (spec.Stretch)
            {
                renderer.renderMode = ParticleSystemRenderMode.Stretch;
                renderer.lengthScale = spec.LengthScale <= 0f ? 1.5f : spec.LengthScale;
                renderer.velocityScale = spec.VelocityScale <= 0f ? 0.04f : spec.VelocityScale;
            }
            else if (spec.Horizontal)
            {
                renderer.renderMode = ParticleSystemRenderMode.HorizontalBillboard;
            }
            else
            {
                renderer.renderMode = ParticleSystemRenderMode.Billboard;
            }

            ps.Play();
            return ps;
        }

        /// <summary>Emite <paramref name="count"/> partículas num cone ao redor de <paramref name="dir"/>.</summary>
        public static void Burst(ParticleSystem ps, int count, Vector3 at, Vector3 dir, float spreadDeg,
            Vector2 speed, Vector2 life, Vector2 size, Color color, Color? color2 = null)
        {
            if (ps == null || count <= 0) return;
            var emit = new ParticleSystem.EmitParams { applyShapeToPosition = false };
            Vector3 n = dir.sqrMagnitude > 0.0001f ? dir.normalized : Vector3.up;
            bool sphere = spreadDeg >= 179f;
            Quaternion rot = sphere ? default : Quaternion.LookRotation(n);
            for (int i = 0; i < count; i++)
            {
                Vector3 d = sphere ? Random.onUnitSphere : ConeWith(rot, spreadDeg);
                emit.position = at;
                emit.velocity = d * Random.Range(speed.x, speed.y);
                emit.startLifetime = Random.Range(life.x, life.y);
                emit.startSize = Random.Range(size.x, size.y);
                emit.startColor = color2.HasValue ? Color.Lerp(color, color2.Value, Random.value) : color;
                emit.rotation = Random.Range(0f, 360f);
                ps.Emit(emit, 1);
            }
        }

        /// <summary>Direção aleatória dentro de um cone de <paramref name="spreadDeg"/> graus.</summary>
        public static Vector3 Cone(Vector3 axis, float spreadDeg) =>
            spreadDeg >= 179f ? Random.onUnitSphere : ConeWith(Quaternion.LookRotation(axis), spreadDeg);

        private static Vector3 ConeWith(Quaternion rot, float spreadDeg)
        {
            float angle = Random.Range(0f, spreadDeg * 0.5f) * Mathf.Deg2Rad;
            float spin = Random.Range(0f, Mathf.PI * 2f);
            var local = new Vector3(Mathf.Sin(angle) * Mathf.Cos(spin), Mathf.Sin(angle) * Mathf.Sin(spin), Mathf.Cos(angle));
            return rot * local;
        }
    }
}
