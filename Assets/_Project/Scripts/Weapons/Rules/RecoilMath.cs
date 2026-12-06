using System;

namespace Ecos.Weapons
{
    /// <summary>
    /// Recuo com padrão fixo, sem MonoBehaviour: os primeiros tiros sobem reto e depois a arma serpenteia
    /// para os lados, sempre na mesma ordem. Como é previsível, dá para aprender a puxar o mouse e compensar.
    /// A câmera devolve parte do recuo sozinha quando o dedo sai do gatilho.
    /// </summary>
    public static class RecoilMath
    {
        /// <summary>
        /// Chute do tiro de número <paramref name="shotIndex"/> (0 = primeiro) em graus.
        /// pitch positivo sobe a mira; yaw oscila entre esquerda e direita.
        /// </summary>
        public static (float pitch, float yaw) PatternKick(int shotIndex, float pitch, float yaw)
        {
            int i = Math.Max(0, shotIndex);
            // Sobe mais forte até o 6º tiro e depois estabiliza em 70%.
            float climb = i < 6 ? 1f + 0.08f * i : 0.7f;
            // Lado: quase nada nos três primeiros, depois um "S" lento.
            float side = (float)Math.Sin(i * 0.85f) * (i < 3 ? 0.25f : 1f);
            return (Math.Max(0f, pitch) * climb, Math.Abs(yaw) * side);
        }

        /// <summary>Volta o contador do padrão a zero se o jogador parou de atirar tempo bastante.</summary>
        public static int NextShotIndex(int previous, float sinceLastShot, float resetSeconds) =>
            sinceLastShot >= Math.Max(0.01f, resetSeconds) ? 0 : previous + 1;

        /// <summary>
        /// Quanto devolver neste quadro do recuo acumulado (sempre na direção de zero),
        /// sem passar do que falta.
        /// </summary>
        public static float RecoverStep(float debt, float perSecond, float delta)
        {
            float step = Math.Max(0f, perSecond) * Math.Max(0f, delta);
            if (debt > 0f) return Math.Min(debt, step);
            if (debt < 0f) return Math.Max(debt, -step);
            return 0f;
        }

        /// <summary>Parte do chute que a câmera devolve sozinha (o resto fica para o jogador).</summary>
        public static float Recoverable(float kick, float returnFraction) =>
            kick * Math.Max(0f, Math.Min(1f, returnFraction));
    }
}
