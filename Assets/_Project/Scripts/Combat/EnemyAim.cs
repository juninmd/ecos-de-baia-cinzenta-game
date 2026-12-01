using UnityEngine;

namespace Ecos.Combat
{
    /// <summary>
    /// Mira de quem atira de longe, sem MonoBehaviour: a rajada aperta o grupo, a distância abre.
    /// Erra-se mais no primeiro tiro e cada tiro seguinte fecha o cerco — é o que dá ao jogador
    /// tempo de ler o aviso, mergulhar ou se esconder.
    /// </summary>
    public static class EnemyAim
    {
        public const float BaseSpreadDegrees = 3.2f;
        public const float TightenPerShot = 0.7f;
        public const float MinSpreadDegrees = 1.2f;
        /// <summary>Cada metro longe abre a mira em 4%.</summary>
        public const float DistancePenalty = 0.04f;

        /// <summary>Erro do tiro <paramref name="shotIndex"/> da rajada, em graus.</summary>
        public static float SpreadDegrees(float distance, int shotIndex,
            float baseSpread = BaseSpreadDegrees, float tightenPerShot = TightenPerShot,
            float minSpread = MinSpreadDegrees)
        {
            float burst = Mathf.Max(minSpread, baseSpread - tightenPerShot * Mathf.Max(0, shotIndex));
            return burst * (1f + Mathf.Max(0f, distance) * DistancePenalty);
        }

        /// <summary>Raio do erro, em metros, no ponto mirado.</summary>
        public static float MissRadius(float distance, int shotIndex,
            float baseSpread = BaseSpreadDegrees, float tightenPerShot = TightenPerShot,
            float minSpread = MinSpreadDegrees) =>
            Mathf.Tan(SpreadDegrees(distance, shotIndex, baseSpread, tightenPerShot, minSpread) * Mathf.Deg2Rad)
            * Mathf.Max(0.1f, distance);
    }
}
