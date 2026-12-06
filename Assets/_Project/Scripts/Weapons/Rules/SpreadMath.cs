using System;

namespace Ecos.Weapons
{
    /// <summary>O que o corpo está fazendo na hora do tiro.</summary>
    public struct ShooterState
    {
        /// <summary>Velocidade no chão de 0 (parado) a 1 (correndo).</summary>
        public float Speed01;
        public bool Airborne;
        public bool Diving;
        public bool Crouched;
        public bool Focus;
        /// <summary>Segundos desde o último tiro.</summary>
        public float SinceLastShot;
    }

    /// <summary>
    /// Dispersão que depende do corpo, sem MonoBehaviour. Andando abre, pulando abre muito, agachado fecha.
    /// O mergulho do Max Payne é a exceção: voar de lado mirando é preciso de propósito.
    /// Primeiro tiro depois de uma pausa sai no centro (precisão do primeiro tiro).
    /// </summary>
    public static class SpreadMath
    {
        public const float FirstShotRest = 0.45f;

        public static float Multiplier(ShooterState s)
        {
            float m = 1f + 0.6f * Clamp01(s.Speed01);
            if (s.Diving) m = 0.75f;
            else if (s.Airborne) m *= 1.9f;
            if (s.Crouched && !s.Diving) m *= 0.7f;
            if (s.Focus) m *= 0.6f;
            return m;
        }

        /// <summary>Cone final em graus.</summary>
        public static float Effective(float baseSpread, float bloom, ShooterState s, bool firstShotAccurate)
        {
            float cone = (Math.Max(0f, baseSpread) + Math.Max(0f, bloom)) * Multiplier(s);
            bool rested = s.SinceLastShot >= FirstShotRest && !s.Airborne && Clamp01(s.Speed01) < 0.2f;
            return firstShotAccurate && rested ? cone * 0.2f : cone;
        }

        private static float Clamp01(float v) => v < 0f ? 0f : v > 1f ? 1f : v;
    }
}
