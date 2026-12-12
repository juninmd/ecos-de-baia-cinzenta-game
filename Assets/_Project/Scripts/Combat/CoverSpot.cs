using System.Collections.Generic;
using UnityEngine;

namespace Ecos.Combat
{
    /// <summary>
    /// Ponto de cobertura atrás de caixa, coluna ou barreira. Um capanga por vez ocupa; quem morre
    /// libera. O gerador de cena cria os pontos junto com a geometria, então a cobertura é o cenário.
    /// </summary>
    public class CoverSpot : MonoBehaviour
    {
        public static readonly List<CoverSpot> All = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatic() => All.Clear();

        public bool Occupied { get; private set; }

        /// <summary>Onde o corpo fica (na altura do peito, atrás do obstáculo).</summary>
        public Vector3 Position => transform.position + Vector3.up * 0.9f;

        public bool TryClaim()
        {
            if (Occupied) return false;
            Occupied = true;
            return true;
        }

        public void Release() => Occupied = false;

        private void OnEnable() => All.Add(this);

        private void OnDisable()
        {
            All.Remove(this);
            Occupied = false;
        }

        /// <summary>Ponto livre mais perto de <paramref name="from"/>, a até <paramref name="maxDistance"/> metros.</summary>
        public static CoverSpot Nearest(Vector3 from, float maxDistance)
        {
            CoverSpot best = null;
            float bestDistance = maxDistance * maxDistance;
            foreach (var spot in All)
            {
                if (spot == null || spot.Occupied) continue;
                float d = (spot.transform.position - from).sqrMagnitude;
                if (d >= bestDistance) continue;
                bestDistance = d;
                best = spot;
            }
            return best;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Occupied ? new Color(0.9f, 0.3f, 0.2f) : new Color(0.3f, 0.9f, 0.5f);
            Gizmos.DrawWireSphere(Position, 0.35f);
        }
    }
}
