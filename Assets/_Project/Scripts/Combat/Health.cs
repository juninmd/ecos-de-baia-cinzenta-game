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
        [Tooltip("Tempo de invencibilidade após levar um golpe. Curto: só evita dois danos no mesmo quadro.")]
        [SerializeField] private float hitInvulnerability = 0.05f;

        private HealthPool _pool;
        private float _invulnerableUntil;

        /// <summary>Recebe o dano e devolve o dano final (ex.: defesa reduz, fraqueza aumenta).</summary>
        public Func<DamageInfo, float> Modifier;

        /// <summary>
        /// Chamado só quando o dano aplicado zeraria a vida. Devolver verdadeiro segura a vida em 1
        /// e deixa a decisão para outro sistema (Último Recurso); falso deixa a morte acontecer.
        /// </summary>
        public Func<DamageInfo, bool> LethalGuard;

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
            if (amount <= 0f) return;

            if (amount >= Pool.Current && LethalGuard != null && LethalGuard(info))
            {
                float before = Pool.Current;
                Pool.Set(1f);
                // O guarda pode ter pedido uma janela longa (Último Recurso): não a encurte.
                _invulnerableUntil = Mathf.Max(_invulnerableUntil, Time.time + hitInvulnerability);
                Damaged?.Invoke(info, Mathf.Max(0f, before - 1f));
                return;
            }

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

        /// <summary>
        /// Morte decidida por outro sistema (Último Recurso falhou): zera a vida e avisa o
        /// <see cref="Died"/>, que o dano normal dispara em <see cref="TakeDamage"/>.
        /// </summary>
        public void Kill()
        {
            if (IsDead) return;
            Pool.Set(0f);
            Died?.Invoke();
        }
    }
}
