using UnityEngine;

namespace Ecos.Combat
{
    /// <summary>
    /// Uma arma do arsenal em asset: dano, cadência, dispersão, recuo e reserva.
    /// Ajustar número não exige recompilar nem mexer na cena.
    /// </summary>
    [CreateAssetMenu(menuName = "Ecos/Arma", fileName = "Arma")]
    public class WeaponData : ScriptableObject
    {
        [Header("Identidade")]
        public string displayName = "Pistola .45";
        [Tooltip("Três letras para o HUD e para o pulso de armas.")]
        public string shortName = "PST";

        [Header("Tiro")]
        public float damage = 26f;
        [Tooltip("Bagos por tiro. 1 = bala única; 8 = escopeta.")]
        public int pellets = 1;
        public float range = 60f;
        [Tooltip("Tiros por minuto.")]
        public float roundsPerMinute = 270f;
        public bool automatic;
        public int magazineSize = 12;
        public float reloadSeconds = 1.35f;
        public int startReserve = 60;

        [Header("Dispersão e recuo")]
        [Tooltip("Dispersão parado, em graus de cone.")]
        public float baseSpreadDegrees = 0.7f;
        [Tooltip("Quanto a dispersão abre a cada tiro.")]
        public float spreadPerShot = 0.9f;
        public float maxSpreadDegrees = 6f;
        public float spreadRecoveryPerSecond = 8f;
        public float recoilPitch = 1.4f;
        public float recoilYaw = 0.35f;
        public float impactForce = 5f;
        public float shake = 0.045f;

        [Header("Dano por distância")]
        public float falloffStart = 25f;
        public float falloffEnd = 60f;
        [Range(0.05f, 1f)] public float falloffFloor = 0.75f;

        /// <summary>Intervalo entre tiros, em segundos.</summary>
        public float FireInterval => 60f / Mathf.Max(30f, roundsPerMinute);
    }
}
