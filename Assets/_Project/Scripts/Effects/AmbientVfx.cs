using UnityEngine;

namespace Ecos.Effects
{
    /// <summary>
    /// Efeitos de ambiente em laço, montados por código: vapor saindo do bueiro, poeira dançando
    /// no facho de luz do galpão, fumaça baixa (névoa rasteira). Um componente, três receitas.
    /// </summary>
    public class AmbientVfx : MonoBehaviour
    {
        public enum Kind { ManholeSteam, DustMotes, GroundMist }

        [SerializeField] private Kind kind = Kind.ManholeSteam;
        [SerializeField] private Vector3 area = new(2f, 2f, 2f);

        public void Configure(Kind recipe, Vector3 size)
        {
            kind = recipe;
            area = size;
        }

        private void Start()
        {
            ParticleSystem ps;
            switch (kind)
            {
                case Kind.ManholeSteam:
                    ps = ParticleKit.Build(transform, new ParticleKit.Spec
                        { Name = "Vapor do bueiro", Material = FxAssets.SmokeMat, Gravity = -0.04f, Max = 120, Drag = 0.6f, SizeGrowth = 4f, FadeOut = true, Noise = 0.5f, Rotate = true });
                    Setup(ps, 7f, new Vector2(0.4f, 0.9f), new Vector2(2.5f, 4.5f), new Vector2(0.3f, 0.6f),
                        new Color(0.75f, 0.78f, 0.82f, 0.13f), ParticleSystemShapeType.Circle, new Vector3(0.35f, 0.35f, 0.35f), Quaternion.Euler(-90f, 0f, 0f));
                    break;
                case Kind.DustMotes:
                    ps = ParticleKit.Build(transform, new ParticleKit.Spec
                        { Name = "Poeira no facho", Material = FxAssets.GlowMat, Max = 300, Noise = 0.15f, FadeOut = true });
                    Setup(ps, 40f, new Vector2(0.01f, 0.05f), new Vector2(5f, 9f), new Vector2(0.008f, 0.018f),
                        new Color(1f, 0.85f, 0.6f, 0.35f), ParticleSystemShapeType.Box, area, Quaternion.identity);
                    break;
                default:
                    ps = ParticleKit.Build(transform, new ParticleKit.Spec
                        { Name = "Névoa rasteira", Material = FxAssets.SmokeMat, Max = 80, SizeGrowth = 1.6f, FadeOut = true, Noise = 0.2f, Rotate = true });
                    Setup(ps, 4f, new Vector2(0.05f, 0.2f), new Vector2(8f, 12f), new Vector2(2f, 3.5f),
                        new Color(0.55f, 0.6f, 0.68f, 0.07f), ParticleSystemShapeType.Box, area, Quaternion.identity);
                    break;
            }
        }

        private static void Setup(ParticleSystem ps, float rate, Vector2 speed, Vector2 life, Vector2 size, Color color,
            ParticleSystemShapeType shapeType, Vector3 scale, Quaternion shapeRotation)
        {
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed.x, speed.y);
            main.startLifetime = new ParticleSystem.MinMaxCurve(life.x, life.y);
            main.startSize = new ParticleSystem.MinMaxCurve(size.x, size.y);
            main.startColor = color;
            main.prewarm = true;
            var emission = ps.emission;
            emission.enabled = true;
            emission.rateOverTime = rate;
            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = shapeType;
            shape.scale = scale;
            shape.rotation = shapeRotation.eulerAngles;
            if (shapeType == ParticleSystemShapeType.Circle) shape.radius = scale.x;
            ps.Play();
        }
    }
}
