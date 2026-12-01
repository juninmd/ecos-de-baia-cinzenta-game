using UnityEngine;

namespace Ecos.Combat
{
    /// <summary>
    /// Contas de tiro, sem MonoBehaviour: queda de dano por distância, dispersão que abre e fecha
    /// e o cone em metros. É o que separa escopeta de submetralhadora sem duplicar código.
    /// </summary>
    public static class WeaponStats
    {
        /// <summary>1 até <paramref name="start"/>; cai em linha reta até <paramref name="floor"/> em <paramref name="end"/>.</summary>
        public static float DamageMultiplier(float distance, float start, float end, float floor)
        {
            float bottom = Mathf.Clamp01(floor);
            if (distance <= start || end <= start) return 1f;
            if (distance >= end) return bottom;
            return Mathf.Lerp(1f, bottom, (distance - start) / (end - start));
        }

        public static float Damage(float baseDamage, float distance, float start, float end, float floor) =>
            Mathf.Max(0f, baseDamage) * DamageMultiplier(distance, start, end, floor);

        /// <summary>Dispersão acumulada depois de um tiro, sem passar do teto da arma.</summary>
        public static float Bloom(float current, float perShot, float maxSpread, float baseSpread) =>
            Mathf.Min(Mathf.Max(0f, maxSpread - baseSpread), Mathf.Max(0f, current) + Mathf.Max(0f, perShot));

        /// <summary>Dispersão que fecha com o tempo.</summary>
        public static float Recover(float current, float perSecond, float delta) =>
            Mathf.Max(0f, current - Mathf.Max(0f, perSecond) * Mathf.Max(0f, delta));

        /// <summary>Raio do cone, em metros por metro de distância: tan(graus).</summary>
        public static float ConeRadius(float degrees) => Mathf.Tan(Mathf.Max(0f, degrees) * Mathf.Deg2Rad);
    }
}
