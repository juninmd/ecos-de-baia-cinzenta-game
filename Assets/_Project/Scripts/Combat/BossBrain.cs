using System.Collections;
using Ecos.Investigation;
using UnityEngine;

namespace Ecos.Combat
{
    /// <summary>
    /// Chefe com fases. Fase 1: sequência de golpes que dá para defender ou contra-atacar.
    /// Fase 2 (abaixo de 50% de vida): mais rápido e ganha uma investida que não dá para
    /// defender, só esquivar (aviso vermelho). Se o Gabo tiver a pista da fraqueza,
    /// o chefe leva mais dano: investigar bem facilita a luta.
    /// </summary>
    public class BossBrain : EnemyBrain
    {
        [Header("Chefe")]
        [SerializeField] private string weaknessClueId = "corpo_lentes";
        [SerializeField] private float weaknessMultiplier = 1.5f;
        [SerializeField, Range(0f, 1f)] private float phaseTwoAt = 0.5f;
        [SerializeField] private float chargeDamage = 30f;
        [SerializeField] private float chargeDistance = 8f;
        [SerializeField] private Color dangerColor = new(1f, 0.15f, 0.1f);
        [Tooltip("Depois de cambalear, o chefe fica este tempo sem cambalear de novo.")]
        [SerializeField] private float poiseSeconds = 1.5f;

        private float _poiseUntil;

        public int Phase { get; private set; } = 1;
        public bool WeaknessKnown => CaseFile.Instance != null && CaseFile.Instance.HasId(weaknessClueId);

        protected override bool UsesAttackTokens => false;

        protected override void Awake()
        {
            base.Awake();
            Health.Modifier = info => WeaknessKnown ? info.Amount * weaknessMultiplier : info.Amount;
        }

        protected override void OnDamaged(DamageInfo info, float dealt)
        {
            if (Current == State.Idle) Current = State.Chase; // tiro de longe acorda o chefe
            if (Phase == 1 && Health.Pool.Normalized <= phaseTwoAt)
            {
                Phase = 2;
                moveSpeed *= 1.3f;
                telegraphTime *= 0.75f;
                attackCooldown *= 0.7f;
                Interrupt(1f); // ruge e muda de postura
                return;
            }
            // Chefe só cambaleia com golpe forte ou contra-ataque, e não duas vezes seguidas:
            // sem essa folga, golpe forte em sequência cancelava todos os ataques dele.
            if (info.Kind != AttackKind.Heavy && info.Kind != AttackKind.Counter) return;
            if (Time.time < _poiseUntil) return;
            _poiseUntil = Time.time + staggerTime + poiseSeconds;
            Interrupt(staggerTime);
        }

        protected override IEnumerator AttackRoutine()
        {
            bool charge = Phase == 2 && Random.value < 0.4f;
            if (charge)
            {
                yield return ChargeAttack();
            }
            else
            {
                int hits = Phase == 1 ? 2 : 3;
                for (int i = 0; i < hits; i++)
                {
                    yield return Telegraph(i == 0 ? telegraphTime : telegraphTime * 0.6f);
                    yield return Strike(damage, i == hits - 1 ? AttackKind.Heavy : AttackKind.Light, attackRange + 0.4f);
                }
            }
            yield return Recover(attackCooldown);
        }

        private IEnumerator ChargeAttack()
        {
            Current = State.Telegraph;
            Combatant.IsDangerous = true;
            SetTint(dangerColor); // vermelho = não dá para defender nem contra-atacar
            Anim.Trigger("Telegraph");
            yield return new WaitForSeconds(telegraphTime * 1.4f);

            Current = State.Attack;
            Vector3 dir = ToPlayer().normalized;
            bool hit = false;
            for (float d = 0f; d < chargeDistance; d += moveSpeed * 4f * Time.deltaTime)
            {
                Move(dir * moveSpeed * 4f);
                if (!hit && CanHit(1.4f))
                {
                    PlayerHealth.TakeDamage(new DamageInfo(chargeDamage, AttackKind.Unblockable, gameObject, dir));
                    hit = true;
                }
                yield return null;
            }
            Combatant.IsDangerous = false;
            ClearTint();
        }
    }
}
