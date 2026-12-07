using Ecos.Player;
using UnityEngine;

namespace Ecos.Gameplay
{
    /// <summary>
    /// Fôlego do Gabo: correr drena, esquiva e golpe forte custam. Sem fôlego, ele não corre nem rola
    /// até recuperar um pouco. O <see cref="PlayerController"/> e o <see cref="Ecos.Combat.MeleeCombat"/> consultam.
    /// </summary>
    public class PlayerStamina : MonoBehaviour
    {
        [SerializeField] private float max = 100f;
        [SerializeField] private float sprintPerSecond = 14f;
        [SerializeField] private float dodgeCost = 22f;
        [SerializeField] private float heavyCost = 18f;
        [SerializeField] private float sprintSpeed = 5.5f;

        private StaminaPool _pool;
        private PlayerController _pc;

        public StaminaPool Pool => _pool ??= new StaminaPool(max);
        public bool CanSprint => !Pool.Exhausted;
        /// <summary>Mostra a barra só quando não está cheia (o HUD lê).</summary>
        public bool Visible => Pool.Normalized < 0.999f;

        private void Awake() => _pc = GetComponent<PlayerController>();

        private void Update()
        {
            if (_pc != null && _pc.IsGrounded && _pc.CurrentSpeed > sprintSpeed) Pool.Drain(sprintPerSecond, Time.deltaTime);
            else Pool.Tick(Time.deltaTime);
        }

        public bool TryDodge() => Pool.TrySpend(dodgeCost);
        public bool TryHeavy() => Pool.TrySpend(heavyCost);
    }
}
