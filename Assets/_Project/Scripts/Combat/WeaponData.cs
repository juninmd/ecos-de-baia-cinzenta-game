using Ecos.Weapons;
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

        [Header("Mecanismo (Scripts/Weapons)")]
        [Tooltip("Id estável para skins e estatísticas. Vazio = nome do asset.")]
        public string weaponId = "";
        public ActionType action = ActionType.SemiAuto;
        [Tooltip("Modos aceitos (T troca). Nenhum = usa o campo 'automatic'.")]
        public FireModeFlags fireModes = FireModeFlags.None;
        public int burstSize = 3;
        public float burstCooldown = 0.28f;
        [Tooltip("Armas do mesmo calibre dividem a reserva. Vazio = reserva só desta arma.")]
        public string caliber = "";
        [Tooltip("Bala na agulha: recarga tática fica com pente + 1.")]
        public bool chamberRound;
        [Tooltip("Recarga a seco demora isto vezes a tática.")]
        public float emptyReloadPenalty = 1f;
        [Tooltip("Recarrega cartucho a cartucho (atirar interrompe).")]
        public bool reloadPerShell;
        public float perShellSeconds = 0.42f;
        [Tooltip("Tempo para sacar a arma depois da troca.")]
        public float drawSeconds = 0.22f;

        [Header("Acerto")]
        public float headMultiplier = 2f;
        [Tooltip("Metros de madeira que a bala atravessa (0 = não atravessa).")]
        public float penetration;
        [Tooltip("Primeiro tiro depois de uma pausa, parado, sai quase no centro.")]
        public bool firstShotAccurate = true;
        [Tooltip("Recuo em padrão fixo (dá para aprender a compensar). Desligado = lado aleatório.")]
        public bool recoilPattern = true;
        [Range(0f, 1f), Tooltip("Parte do recuo que a câmera devolve sozinha.")]
        public float recoilReturn = 0.55f;

        [Header("Desgaste")]
        [Tooltip("Chance base de emperrar por tiro (0 = nunca).")]
        public float jamChance;
        public float wearPerShot = 0.0015f;
        [Range(0f, 1f)] public float startCondition = 1f;

        [Header("Modelo na mão")]
        public GameObject model;
        [Tooltip("Comprimento final do modelo, em metros (o modelo é escalado para caber).")]
        public float modelLength = 0.24f;
        public Vector3 modelOffset = Vector3.zero;
        public Vector3 modelEuler = new(0f, 90f, 0f);

        /// <summary>Intervalo entre tiros, em segundos.</summary>
        public float FireInterval => 60f / Mathf.Max(30f, roundsPerMinute);

        /// <summary>Id para skins e estatísticas.</summary>
        public string Id => string.IsNullOrEmpty(weaponId) ? name : weaponId;

        /// <summary>Modos aceitos, com o legado "automatic" para assets antigos.</summary>
        public FireModeFlags AllowedModes =>
            fireModes != FireModeFlags.None ? fireModes : automatic ? FireModeFlags.Auto : FireModeFlags.Semi;

        /// <summary>Balas que cabem com a bala na agulha.</summary>
        public int Capacity => ReloadMath.Capacity(magazineSize, chamberRound);
    }
}
