using UnityEngine;

namespace Ecos.Player
{
    /// <summary>
    /// Contas do shootdodge, sem MonoBehaviour: com quanto empurrar, quanto tempo no ar e quanta
    /// distância isso dá. O mergulho é descrito por duas coisas que importam no controle —
    /// <b>distância</b> e <b>altura do ápice</b> — e o resto sai daí.
    /// </summary>
    public static class DiveMath
    {
        /// <summary>Tempo deitado no chão antes de levantar (segundos de jogo).</summary>
        public const float ProneSeconds = 0.45f;

        /// <summary>Abaixo disto não é mergulho, é tropeço.</summary>
        public const float MinSpeed = 1.5f;

        /// <summary>Velocidade horizontal que ainda resta depois de <paramref name="elapsed"/> segundos.</summary>
        public static float DragSpeed(float initial, float drag, float elapsed)
        {
            if (elapsed <= 0f) return initial;
            if (drag <= 0.0001f) return initial;
            return initial * Mathf.Exp(-drag * elapsed);
        }

        /// <summary>Distância total percorrida no ar com velocidade inicial e arrasto.</summary>
        public static float Distance(float initial, float drag, float duration)
        {
            if (duration <= 0f) return 0f;
            if (drag <= 0.0001f) return initial * duration;
            return initial / drag * (1f - Mathf.Exp(-drag * duration));
        }

        /// <summary>
        /// Velocidade inicial que percorre <paramref name="distance"/> em <paramref name="duration"/>
        /// com o arrasto dado. É o inverso de <see cref="Distance"/>.
        /// </summary>
        public static float InitialSpeedFor(float distance, float duration, float drag)
        {
            if (duration <= 0f || distance <= 0f) return 0f;
            if (drag <= 0.0001f) return distance / duration;
            float factor = 1f - Mathf.Exp(-drag * duration);
            return factor <= 0.0001f ? distance / duration : distance * drag / factor;
        }

        /// <summary>Impulso vertical para chegar a <paramref name="apex"/> metros acima do chão.</summary>
        public static float UpwardSpeed(float apex, float gravity) =>
            Mathf.Sqrt(2f * Mathf.Abs(gravity) * Mathf.Max(0f, apex));

        /// <summary>Tempo no ar de quem sobe e volta à mesma altura.</summary>
        public static float AirTime(float upwardSpeed, float gravity) =>
            2f * Mathf.Max(0f, upwardSpeed) / Mathf.Max(0.01f, Mathf.Abs(gravity));
    }
}
