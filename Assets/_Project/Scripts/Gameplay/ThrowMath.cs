using System;

namespace Ecos.Gameplay
{
    /// <summary>
    /// Arremesso balístico (garrafa, tijolo): velocidade para acertar um ponto e alcance máximo.
    /// Fórmulas clássicas do lançamento oblíquo, no plano (distância horizontal, altura).
    /// </summary>
    public static class ThrowMath
    {
        /// <summary>
        /// Ângulo (graus) para acertar um alvo a <paramref name="horizontal"/> m e <paramref name="height"/> m
        /// de altura com velocidade <paramref name="speed"/>. Usa o ângulo baixo (tiro direto).
        /// Falso se o alvo está fora do alcance com essa velocidade.
        /// </summary>
        public static bool LaunchAngle(float horizontal, float height, float speed, float gravity, out float degrees)
        {
            degrees = 0f;
            float g = Math.Abs(gravity);
            if (horizontal <= 1e-4f || speed <= 0f || g <= 0f) return false;
            float v2 = speed * speed;
            float disc = v2 * v2 - g * (g * horizontal * horizontal + 2f * height * v2);
            if (disc < 0f) return false;
            float tan = (v2 - MathF.Sqrt(disc)) / (g * horizontal);
            degrees = MathF.Atan(tan) * 180f / MathF.PI;
            return true;
        }

        /// <summary>Alcance no chão plano (45° dá o máximo).</summary>
        public static float Range(float speed, float degrees, float gravity)
        {
            float g = Math.Abs(gravity);
            if (g <= 0f) return float.PositiveInfinity;
            float r = degrees * MathF.PI / 180f;
            return speed * speed * MathF.Sin(2f * r) / g;
        }

        /// <summary>Altura do projétil depois de andar <paramref name="x"/> m na horizontal.</summary>
        public static float HeightAt(float x, float speed, float degrees, float gravity)
        {
            float r = degrees * MathF.PI / 180f;
            float vx = speed * MathF.Cos(r), vy = speed * MathF.Sin(r);
            if (vx <= 1e-4f) return 0f;
            float t = x / vx;
            return vy * t - 0.5f * Math.Abs(gravity) * t * t;
        }

        /// <summary>Dano do objeto arremessado: cresce com a velocidade do impacto e a massa.</summary>
        public static float ImpactDamage(float impactSpeed, float mass, float baseDamage = 6f)
        {
            if (impactSpeed < 3f) return 0f;
            return baseDamage + (impactSpeed - 3f) * 1.5f * Math.Clamp(mass, 0.2f, 5f);
        }
    }
}
