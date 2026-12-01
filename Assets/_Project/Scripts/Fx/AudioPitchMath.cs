using UnityEngine;

namespace Ecos.Fx
{
    /// <summary>Tom do áudio pela velocidade do mundo, sem MonoBehaviour (testável).</summary>
    public static class AudioPitchMath
    {
        /// <summary>Tom mínimo no bullet time mais forte.</summary>
        public const float MinPitch = 0.55f;

        /// <summary>
        /// 1 = tempo normal (tom normal); 0,3 de tempo vira ~0,68. Nunca desce abaixo de
        /// <paramref name="minPitch"/>: áudio muito grave vira ruído.
        /// </summary>
        public static float PitchFor(float timeScale, float minPitch = MinPitch) =>
            Mathf.Lerp(Mathf.Clamp01(minPitch), 1f, Mathf.Clamp01(timeScale));
    }
}
