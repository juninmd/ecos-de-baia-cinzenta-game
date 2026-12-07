using UnityEngine;

namespace Ecos.Weapons
{
    /// <summary>Forma montada com primitivas quando a arma branca não tem modelo CC0.</summary>
    public enum MeleeShape { Model, Pipe, Bat, Bottle, Knuckles, Plank }

    /// <summary>
    /// Arma branca em asset: cano, faca, taco, pé de cabra, garrafa, soco-inglês.
    /// Multiplica o soco do <see cref="Ecos.Combat.MeleeCombat"/>, aumenta o alcance e gasta com o uso.
    /// </summary>
    [CreateAssetMenu(menuName = "Ecos/Arma branca", fileName = "ArmaBranca")]
    public class MeleeWeaponData : ScriptableObject
    {
        public string displayName = "Cano de ferro";
        [Tooltip("Multiplica o dano do soco e do golpe forte.")]
        public float damageMultiplier = 1.8f;
        [Tooltip("Metros a mais de alcance.")]
        public float reachBonus = 0.5f;
        [Tooltip("Menor que 1 = golpe mais rápido; maior = mais lento.")]
        public float windupMultiplier = 1.15f;
        [Tooltip("Golpes até quebrar (0 = não quebra). Golpe forte gasta 2.")]
        public int durability = 20;
        [Tooltip("Lâmina: o golpe leve corta e ganha 20% de dano.")]
        public bool edged;

        [Header("Modelo")]
        public GameObject model;
        public MeleeShape shape = MeleeShape.Pipe;
        public float modelLength = 0.8f;
        public Vector3 modelEuler = new(0f, 0f, 90f);
        public Color tint = new(0.35f, 0.35f, 0.37f);
    }
}
