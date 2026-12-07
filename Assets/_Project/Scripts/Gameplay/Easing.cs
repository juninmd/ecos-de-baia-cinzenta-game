using System;

namespace Ecos.Gameplay
{
    public enum Ease { Linear, InQuad, OutQuad, InOutQuad, InCubic, OutCubic, InOutCubic, OutBack, OutBounce, InOutSine }

    /// <summary>
    /// Funções de suavização (porta abrindo, elevador, câmera). Fórmulas de Robert Penner,
    /// na forma usada pelo unity-tweens de Jeffrey Lanters (MIT). t de 0 a 1 → 0 a 1.
    /// </summary>
    public static class Easing
    {
        public static float Evaluate(Ease ease, float t)
        {
            t = t < 0f ? 0f : t > 1f ? 1f : t;
            switch (ease)
            {
                case Ease.InQuad: return t * t;
                case Ease.OutQuad: return t * (2f - t);
                case Ease.InOutQuad: return t < 0.5f ? 2f * t * t : -1f + (4f - 2f * t) * t;
                case Ease.InCubic: return t * t * t;
                case Ease.OutCubic: { float f = t - 1f; return f * f * f + 1f; }
                case Ease.InOutCubic: return t < 0.5f ? 4f * t * t * t : (t - 1f) * (2f * t - 2f) * (2f * t - 2f) + 1f;
                case Ease.OutBack: { const float c1 = 1.70158f, c3 = c1 + 1f; float f = t - 1f; return 1f + c3 * f * f * f + c1 * f * f; }
                case Ease.OutBounce: return Bounce(t);
                case Ease.InOutSine: return -(MathF.Cos(MathF.PI * t) - 1f) / 2f;
                default: return t;
            }
        }

        private static float Bounce(float t)
        {
            const float n1 = 7.5625f, d1 = 2.75f;
            if (t < 1f / d1) return n1 * t * t;
            if (t < 2f / d1) { t -= 1.5f / d1; return n1 * t * t + 0.75f; }
            if (t < 2.5f / d1) { t -= 2.25f / d1; return n1 * t * t + 0.9375f; }
            t -= 2.625f / d1;
            return n1 * t * t + 0.984375f;
        }

        /// <summary>Vai e volta entre 0 e 1 (plataforma, elevador) com pausa nas pontas.</summary>
        public static float PingPong(float time, float travelSeconds, float pauseSeconds)
        {
            float leg = Math.Max(0.01f, travelSeconds) + Math.Max(0f, pauseSeconds);
            float cycle = leg * 2f;
            float t = ((time % cycle) + cycle) % cycle;
            if (t < leg) return Math.Min(1f, t / Math.Max(0.01f, travelSeconds));
            t -= leg;
            return 1f - Math.Min(1f, t / Math.Max(0.01f, travelSeconds));
        }
    }
}
