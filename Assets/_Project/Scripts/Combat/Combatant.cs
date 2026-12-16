using System.Collections.Generic;
using UnityEngine;

namespace Ecos.Combat
{
    /// <summary>
    /// Marca um alvo de luta (inimigo ou chefe) e mantém a lista dos vivos,
    /// usada pelo lock-on, pelo contra-ataque e pelo HUD.
    /// </summary>
    [RequireComponent(typeof(Health))]
    public class Combatant : MonoBehaviour
    {
        public static readonly List<Combatant> All = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatic() => All.Clear();

        [SerializeField] private string displayName = "Capanga";
        [SerializeField] private bool isBoss;
        [SerializeField] private Vector3 aimOffset = new(0f, 1.2f, 0f);

        public Health Health { get; private set; }
        public string DisplayName => displayName;
        public bool IsBoss => isBoss;
        public Vector3 AimPoint => transform.position + aimOffset;

        /// <summary>Verdadeiro enquanto o inimigo avisa que vai atacar (janela de contra-ataque).</summary>
        public bool IsTelegraphing { get; set; }

        /// <summary>Verdadeiro no aviso vermelho: golpe que só dá para esquivar.</summary>
        public bool IsDangerous { get; set; }

        /// <summary>Chamado quando o Gabo contra-ataca este inimigo.</summary>
        public System.Action<GameObject> Countered;

        public void Configure(string name, bool boss)
        {
            displayName = name;
            isBoss = boss;
        }

        private void Awake() => Health = GetComponent<Health>();
        private void OnEnable() => All.Add(this);
        private void OnDisable() => All.Remove(this);

        public bool Alive => Health != null && !Health.IsDead;
    }
}
