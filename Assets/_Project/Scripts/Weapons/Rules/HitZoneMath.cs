using System;

namespace Ecos.Weapons
{
    public enum HitZone { Legs, Torso, Head }

    /// <summary>
    /// Zona do corpo pela altura do acerto, sem MonoBehaviour. Os capangas usam uma cápsula só,
    /// então a altura relativa (0 nos pés, 1 no topo) basta para separar cabeça, tronco e pernas.
    /// </summary>
    public static class HitZoneMath
    {
        public const float HeadFrom = 0.84f;
        public const float TorsoFrom = 0.48f;

        public static float NormalizedHeight(float hitY, float feetY, float height) =>
            height <= 0.01f ? 0.5f : Math.Max(0f, Math.Min(1f, (hitY - feetY) / height));

        public static HitZone Classify(float normalizedHeight)
        {
            if (normalizedHeight >= HeadFrom) return HitZone.Head;
            if (normalizedHeight >= TorsoFrom) return HitZone.Torso;
            return HitZone.Legs;
        }

        /// <summary>Multiplicador de dano: cabeça usa o da arma (fuzil mata de um tiro), pernas 70%.</summary>
        public static float Multiplier(HitZone zone, float headMultiplier) => zone switch
        {
            HitZone.Head => Math.Max(1f, headMultiplier),
            HitZone.Legs => 0.7f,
            _ => 1f
        };
    }

    /// <summary>
    /// Bala atravessando parede fina, sem MonoBehaviour. "Poder" é quantos metros de madeira a bala fura;
    /// cada centímetro gasto tira dano na mesma proporção. Metal conta o dobro, concreto o quádruplo.
    /// </summary>
    public static class PenetrationMath
    {
        public static float SurfaceFactor(string surfaceName)
        {
            if (string.IsNullOrEmpty(surfaceName)) return 1f;
            string n = surfaceName.ToLowerInvariant();
            if (n.Contains("concre") || n.Contains("tijolo") || n.Contains("brick") || n.Contains("asphalt") || n.Contains("facade")) return 4f;
            if (n.Contains("metal") || n.Contains("steel") || n.Contains("aço") || n.Contains("container") || n.Contains("car")) return 2f;
            if (n.Contains("vidro") || n.Contains("glass") || n.Contains("cardboard") || n.Contains("papel")) return 0.3f;
            return 1f;
        }

        /// <summary>Dano que sobra do outro lado; 0 se a parede segurou.</summary>
        public static float DamageAfter(float damage, float thickness, float power, float surfaceFactor)
        {
            if (power <= 0f || damage <= 0f) return 0f;
            float cost = Math.Max(0f, thickness) * Math.Max(0.05f, surfaceFactor);
            if (cost >= power) return 0f;
            return damage * (1f - cost / power);
        }
    }
}
