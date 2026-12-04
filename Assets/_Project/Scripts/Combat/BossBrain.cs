using System.Collections;
using Ecos.Audio;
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

        [Header("Tiro (fase 2)")]
        [Tooltip("Primeiro ataque da fase 2 é sempre a rajada: o jogador aprende que agora tem tiro.")]
        [SerializeField] private float gunDamage = 9f;
        [SerializeField] private int gunShots = 3;
        [SerializeField] private float gunSpacing = 0.16f;
        [SerializeField] private float gunRange = 22f;

        private float _poiseUntil;
        private bool _usedGun;

        /// <summary>Tiros já disparados na rajada (o tour usa para fotografar no quadro do disparo).</summary>
        public int ShotsFired { get; private set; }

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
            // Fase 2 abre com a rajada: o corpo a corpo vira pressão, e a cobertura/shoustdodge passam a valer.
            // Depois da primeira, a rajada volta de vez em quando — sem isso ele atirava uma única vez.
            bool gun = Phase == 2 && (!_usedGun || Random.value < 0.35f);
            bool charge = !gun && Phase == 2 && Random.value < 0.4f;
            if (gun)
            {
                yield return GunBurst();
            }
            else if (charge)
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

        /// <summary>
        /// O Vigia saca a arma: avisa, atira três vezes e volta para o corpo a corpo. Mesmo erro dos
        /// capangas (<see cref="EnemyAim"/>), então dá para ler o aviso, esquivar ou se esconder.
        /// </summary>
        private IEnumerator GunBurst()
        {
            Debug.Log($"[Chefe] rajada em t={Time.time:0.00}s (fase {Phase})");
            Current = State.Telegraph;
            Combatant.IsTelegraphing = true;
            Anim.Trigger("Telegraph");
            SetTint(telegraphColor);
            yield return new WaitForSeconds(telegraphTime);
            Combatant.IsTelegraphing = false;
            ClearTint();

            Current = State.Attack;
            Anim.Trigger("Shoot");
            Vector3 eye = transform.position + Vector3.up * 1.45f;
            Vector3 chest = Player.position + Vector3.up * 0.9f;
            for (int i = 0; i < gunShots; i++)
            {
                if (CanHit(gunRange) && Ballistics.LineOfSight(eye, chest, Team.Player))
                {
                    Vector3 aim = Ballistics.Scatter(eye, chest, EnemyAim.MissRadius(FlatDistance(), i));
                    SfxBank.GunshotAt(eye);
                    Ballistics.Shot(eye, aim, gunDamage, gameObject, Team.Enemy);
                    ShotsFired++;
                    Debug.Log($"[Chefe] tiro {i + 1}/{gunShots} em t={Time.time:0.00}s");
                }
                yield return new WaitForSeconds(gunSpacing);
            }
            _usedGun = true;
            Current = State.Chase;
        }

        /// <summary>Dispara a rajada por código (tour de prints): não deixa o chefe preso em Attack.</summary>
        public void ForceGunBurst()
        {
            if (Current == State.Dead) return;
            if (Routine != null) StopCoroutine(Routine);
            Routine = StartCoroutine(GunBurst());
        }

        private IEnumerator ChargeAttack()
        {
            Debug.Log($"[Chefe] investida em t={Time.time:0.00}s (fase {Phase})");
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
