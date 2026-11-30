using System.Collections;
using Ecos.Core;
using Ecos.Player;
using UnityEngine;

namespace Ecos.Combat
{
    /// <summary>
    /// Luta corpo a corpo do Gabo: golpe leve (combo de 3), golpe forte, defesa,
    /// esquiva com invencibilidade e contra-ataque quando um inimigo avisa o golpe.
    /// O personagem avança sozinho até o alvo mais próximo, como no combate fluido.
    /// </summary>
    [RequireComponent(typeof(PlayerController), typeof(Health))]
    public class MeleeCombat : MonoBehaviour
    {
        [Header("Golpes")]
        [SerializeField] private float lightDamage = 12f;
        [SerializeField] private float heavyDamage = 28f;
        [SerializeField] private float counterDamage = 20f;
        [SerializeField] private float reach = 1.6f;
        [SerializeField] private float lungeRange = 4f;
        [SerializeField] private float lightWindup = 0.12f, lightRecover = 0.22f;
        [SerializeField] private float heavyWindup = 0.35f, heavyRecover = 0.4f;
        [SerializeField] private float comboWindow = 0.5f;

        [Header("Defesa e esquiva")]
        [SerializeField, Range(0f, 1f)] private float blockReduction = 0.75f;
        [SerializeField] private float dodgeDistance = 3.5f;
        [SerializeField] private float dodgeDuration = 0.3f;
        [SerializeField] private float dodgeCooldown = 0.5f;
        [SerializeField] private float counterRange = 3.5f;

        private PlayerController _mover;
        private Health _health;
        private LockOnTargeting _lockOn;
        private FocusAbility _focus;
        private AnimatorBridge _anim;
        private bool _busy;
        private int _comboStep;
        private float _comboExpires;
        private float _nextDodge;

        public bool Busy => _busy;
        public bool Blocking { get; private set; }
        public int ComboStep => _comboStep;

        private void Awake()
        {
            _mover = GetComponent<PlayerController>();
            _health = GetComponent<Health>();
            _lockOn = GetComponent<LockOnTargeting>();
            _focus = GetComponent<FocusAbility>();
            _anim = new AnimatorBridge(GetComponentInChildren<Animator>());
            _health.Modifier = ModifyIncoming;
        }

        private float ModifyIncoming(DamageInfo info)
        {
            bool canBlock = info.Kind != AttackKind.Unblockable && info.Kind != AttackKind.Heavy;
            return Blocking && canBlock ? info.Amount * (1f - blockReduction) : info.Amount;
        }

        private void Update()
        {
            bool canAct = (GameManager.Instance == null || GameManager.Instance.CanPlayerMove) && !_health.IsDead;
            Blocking = canAct && !_busy && GameInput.BlockHeld();
            _anim.Bool("Block", Blocking);
            _mover.MovementLocked = _busy || Blocking;
            if (!canAct || _busy) return;

            if (Time.time > _comboExpires) _comboStep = 0;

            if (GameInput.DodgePressed() && Time.time >= _nextDodge) StartCoroutine(Dodge());
            else if (GameInput.CounterPressed() && TryFindTelegraphing(out var attacker)) StartCoroutine(Counter(attacker));
            else if (Blocking) return;
            else if (GameInput.HeavyAttackPressed()) StartCoroutine(Attack(true));
            else if (GameInput.LightAttackPressed()) StartCoroutine(Attack(false));
        }

        private bool TryFindTelegraphing(out Combatant attacker)
        {
            attacker = null;
            float best = counterRange;
            foreach (var c in Combatant.All)
            {
                if (!c.Alive || !c.IsTelegraphing) continue;
                float d = Vector3.Distance(transform.position, c.transform.position);
                if (d <= best) { best = d; attacker = c; }
            }
            return attacker != null;
        }

        private IEnumerator Attack(bool heavy)
        {
            _busy = true;
            _comboStep = heavy ? 0 : (_comboStep % 3) + 1;
            _anim.Trigger(heavy ? "Heavy" : "Attack");

            var target = _lockOn != null ? _lockOn.BestAttackTarget(lungeRange) : null;
            if (target != null) yield return Lunge(target);

            yield return new WaitForSeconds(heavy ? heavyWindup : lightWindup);

            float dmg = heavy ? heavyDamage : lightDamage * (_comboStep == 3 ? 1.5f : 1f);
            HitInFront(dmg, heavy ? AttackKind.Heavy : AttackKind.Light);

            yield return new WaitForSeconds(heavy ? heavyRecover : lightRecover);
            _comboExpires = Time.time + comboWindow;
            _busy = false;
        }

        private IEnumerator Lunge(Combatant target)
        {
            _mover.FaceInstant(target.transform.position);
            Vector3 to = Vector3.ProjectOnPlane(target.transform.position - transform.position, Vector3.up);
            float gap = to.magnitude - reach * 0.8f;
            if (gap <= 0f) yield break;
            const float duration = 0.12f;
            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                _mover.AddMotion(to.normalized * (gap * Time.deltaTime / duration));
                yield return null;
            }
        }

        private IEnumerator Counter(Combatant attacker)
        {
            _busy = true;
            _anim.Trigger("Counter");
            _health.SetInvulnerable(0.6f);
            _mover.FaceInstant(attacker.transform.position);
            attacker.IsTelegraphing = false;
            attacker.Countered?.Invoke(gameObject);
            yield return new WaitForSeconds(0.1f);
            Deal(attacker.Health, counterDamage, AttackKind.Counter);
            yield return new WaitForSeconds(0.3f);
            _busy = false;
        }

        private IEnumerator Dodge()
        {
            _busy = true;
            _nextDodge = Time.time + dodgeDuration + dodgeCooldown;
            _anim.Trigger("Dodge");
            _health.SetInvulnerable(dodgeDuration);

            Vector2 input = GameInput.Move();
            Transform cam = Camera.main != null ? Camera.main.transform : transform;
            Vector3 dir = Vector3.ProjectOnPlane(cam.forward, Vector3.up).normalized * input.y
                        + Vector3.ProjectOnPlane(cam.right, Vector3.up).normalized * input.x;
            if (dir.sqrMagnitude < 0.01f) dir = -transform.forward; // sem direção: pula para trás
            dir.Normalize();

            for (float t = 0f; t < dodgeDuration; t += Time.deltaTime)
            {
                _mover.AddMotion(dir * (dodgeDistance * Time.deltaTime / dodgeDuration));
                yield return null;
            }
            _busy = false;
        }

        private void HitInFront(float damage, AttackKind kind)
        {
            Vector3 center = transform.position + Vector3.up + transform.forward * (reach * 0.6f);
            var hits = Physics.OverlapSphere(center, reach * 0.6f, ~0, QueryTriggerInteraction.Ignore);
            var done = new System.Collections.Generic.HashSet<Health>();
            foreach (var h in hits)
            {
                var hp = h.GetComponentInParent<Health>();
                if (hp == null || hp == _health || hp.Team == _health.Team || !done.Add(hp)) continue;
                Deal(hp, damage, kind);
            }
        }

        private void Deal(Health target, float damage, AttackKind kind)
        {
            if (target == null || target.IsDead) return;
            Vector3 dir = Vector3.ProjectOnPlane(target.transform.position - transform.position, Vector3.up).normalized;
            // Ponto do impacto: altura do peito (ou do rosto no golpe forte), do lado de quem bate.
            Vector3 point = target.transform.position + Vector3.up * (kind == AttackKind.Light ? 0.45f : 0.65f) - dir * 0.2f;
            target.TakeDamage(new DamageInfo(damage, kind, gameObject, dir) { Point = point });
            if (_focus != null) _focus.OnHitLanded();
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(transform.position + Vector3.up + transform.forward * (reach * 0.6f), reach * 0.6f);
        }
    }
}
