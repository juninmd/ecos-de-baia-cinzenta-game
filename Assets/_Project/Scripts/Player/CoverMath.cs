using UnityEngine;

namespace Ecos.Player
{
    /// <summary>
    /// Contas da cobertura contextual, sem MonoBehaviour: a superfície serve? onde o corpo encosta?
    /// para onde desliza? quanto a mira abre no tiro às cegas? Tudo testável fora do Play.
    /// </summary>
    public static class CoverMath
    {
        /// <summary>Altura mínima e máxima do obstáculo (relativa aos pés) para dar cobertura.</summary>
        public const float MinHeight = 0.5f;
        public const float MaxHeight = 1.75f;

        /// <summary>Quão vertical a superfície precisa ser: 1 = parede, 0 = chão.</summary>
        public const float MinVertical = 0.6f;

        /// <summary>O tiro às cegas abre a mira: sem isso, cobertura vira sniper de graça.</summary>
        public const float BlindFireSpread = 4.5f;

        /// <summary>Superfície alta o bastante para esconder, vertical o bastante para encostar.</summary>
        public static bool IsCover(Vector3 normal, float heightAboveFeet) =>
            Mathf.Abs(normal.y) <= 1f - MinVertical
            && heightAboveFeet >= MinHeight
            && heightAboveFeet <= MaxHeight;

        /// <summary>Onde o corpo fica: na frente da parede, afastado pela normal.</summary>
        public static Vector3 SnapPosition(Vector3 playerPosition, Vector3 hitPoint, Vector3 normal, float offset)
        {
            Vector3 flat = (hitPoint + normal * offset) - playerPosition;
            flat.y = 0f;
            return playerPosition + flat;
        }

        /// <summary>Direção de deslizar na parede: tangente horizontal, sempre unitária.</summary>
        public static Vector3 Tangent(Vector3 normal)
        {
            Vector3 t = Vector3.Cross(Vector3.up, new Vector3(normal.x, 0f, normal.z));
            return t.sqrMagnitude < 0.0001f ? Vector3.right : t.normalized;
        }

        /// <summary>Deslocamento do deslize, cortado para não passar do limite do canto.</summary>
        public static Vector3 Slide(Vector3 tangent, float input, float speed, float delta, float travelled, float maxTravel)
        {
            float room = Mathf.Max(0f, maxTravel - Mathf.Abs(travelled));
            float step = Mathf.Clamp(input, -1f, 1f) * Mathf.Max(0f, speed) * Mathf.Max(0f, delta);
            step = Mathf.Clamp(step, -room, room);
            return tangent * step;
        }

        /// <summary>Dispersão do tiro feito sem sair de trás da cobertura.</summary>
        public static float BlindSpread(float baseSpread) => Mathf.Max(0f, baseSpread) * BlindFireSpread;
    }
}
