using System;
using UnityEngine;

namespace Ecos.Combat
{
    public interface IDamageable
    {
        Team Team { get; }
        bool IsDead { get; }
        void TakeDamage(DamageInfo info);
    }

    /// <summary>
    /// Vida de qualquer lutador (Gabo, capangas, chefes). Outros componentes
    /// (defesa, chefe) podem alterar o dano antes de aplicar via <see cref="Modifier"/>.
    /// </summary>
    public class Health : MonoBehaviour, IDamageable
    {
        [SerializeField] private Team team = Team.Enemy;
        [SerializeField] private float maxHealth = 100f;
        [Tooltip("Tempo de invencibilidade após levar um golpe.")]
        [SerializeField] private float hitInvulnerability = 0.15f;

        private HealthPool _pool;
        private float _invulnerableUntil;

        /// <summary>Recebe o dano e devolve o dano final (ex.: defesa reduz, fraqueza aumenta).</summary>
        public Func<DamageInfo, float> Modifier;

        public event Action<DamageInfo, float> Damaged;
        public event Action Died;
        /// <summary>Renasceu (checkpoint): o corpo sai do ragdoll.</summary>
        public event Action Revived;

        public Team Team => team;
        public HealthPool Pool => _pool ??= new HealthPool(maxHealth);
        public bool IsDead => Pool.IsDead;
        public bool Invulnerable => Time.time < _invulnerableUntil;

        public void Configure(Team t, float max)
        {
            team = t;
            maxHealth = max;
            _pool = new HealthPool(max);
        }

        public void SetInvulnerable(float seconds) =>
            _invulnerableUntil = Mathf.Max(_invulnerableUntil, Time.time + seconds);

        public void TakeDamage(DamageInfo info)
        {
            if (IsDead || Invulnerable) return;
            float amount = Modifier != null ? Modifier(info) : info.Amount;
            float dealt = Pool.Damage(amount);
            if (dealt <= 0f) return;
            _invulnerableUntil = Time.time + hitInvulnerability;
            Damaged?.Invoke(info, dealt);
            if (IsDead) Died?.Invoke();
        }

        public void Revive()
        {
            Pool.Reset();
            _invulnerableUntil = Time.time + 1f;
            Revived?.Invoke();
        }
    }
}
