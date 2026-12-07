using System.Collections;
using Ecos.Audio;
using Ecos.Core;
using Ecos.Fx;
using Ecos.Player;
using Ecos.Weapons;
using UnityEngine;

namespace Ecos.Combat
{
    /// <summary>
    /// Luta corpo a corpo do Gabo: golpe leve (combo de 3), golpe forte, defesa,
    /// esquiva com invencibilidade (Shift) e contra-ataque quando um inimigo avisa o golpe.
    /// Mirando a pistola, os golpes ficam com ela; a esquiva vira o mergulho do Max Payne.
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
        private Arsenal _weapons;
        private AnimatorBridge _anim;
        private MeleeWeaponHolder _gear; // arma branca na mão (Scripts/Weapons/Melee)
        private bool _busy;
        private int _comboStep;
        private float _comboExpires;
        private float _nextDodge;

        private Ecos.Gameplay.PlayerStamina _stamina;

        public bool Busy => _busy;
        public bool Blocking { get; private set; }
        public int ComboStep => _comboStep;

        private void Awake()
        {
            _mover = GetComponent<PlayerController>();
            _health = GetComponent<Health>();
            _lockOn = GetComponent<LockOnTargeting>();
            _focus = GetComponent<FocusAbility>();
            _weapons = GetComponent<Arsenal>();
            _anim = new AnimatorBridge(GetComponentInChildren<Animator>());
            _health.Modifier = ModifyIncoming;
            _stamina = GetComponent<Ecos.Gameplay.PlayerStamina>(); // opcional: sem ele, esquiva e golpe forte não custam
        }

        private float ModifyIncoming(DamageInfo info)
        {
            // Escudo é gesto de corpo a corpo: não defende bala (nem o que o design marca como imparável).
            bool canBlock = info.Kind is AttackKind.Light or AttackKind.Counter;
            if (!Blocking || !canBlock) return info.Amount;
            SfxBank.Blocked();
            return info.Amount * (1f - blockReduction);
        }

        private void Update()
        {
            bool canAct = (GameManager.Instance == null || GameManager.Instance.CanPlayerMove) && !_health.IsDead && !_mover.Downed
                          && !_mover.Traversing && !_mover.Sliding; // pulando obstáculo ou deslizando, sem golpe
            bool aiming = (_weapons != null && _weapons.Aiming) || GameInput.AimHeld();
            Blocking = canAct && !_busy && !aiming && GameInput.BlockHeld();
            _anim.Bool("Block", Blocking);
            _mover.MovementLocked = _busy || Blocking;
            if (!canAct || _busy) return;

            if (Time.time > _comboExpires) _comboStep = 0;

            // Mirando, Shift mergulha na hora (shootdodge); sem mirar, o toque rápido rola e segurar corre.
            bool dodge = aiming ? GameInput.EvadePressedNow() : GameInput.DodgePressed();
            if (dodge && Time.time >= _nextDodge && (_stamina == null || _stamina.TryDodge())) StartCoroutine(Dodge());
            else if (GameInput.CounterPressed() && TryFindTelegraphing(out var attacker)) StartCoroutine(Counter(attacker));
            else if (Blocking) return;
            else if (aiming || (_weapons != null && _weapons.Covered)) return; // clique na mira/cobertura é tiro, não soco
            else if (Ecos.Gameplay.ObjectCarrier.Instance != null && Ecos.Gameplay.ObjectCarrier.Instance.Carrying) return; // clique arremessa o que está na mão
            else if (GameInput.HeavyAttackPressed() && (_stamina == null || _stamina.TryHeavy())) StartCoroutine(Attack(true));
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
            SfxBank.Swing();

            var target = _lockOn != null ? _lockOn.BestAttackTarget(lungeRange) : null;
            if (target != null) yield return Lunge(target);

            if (_gear == null) _gear = GetComponent<MeleeWeaponHolder>();
            float pace = _gear != null ? _gear.WindupMultiplier : 1f;
            yield return new WaitForSeconds((heavy ? heavyWindup : lightWindup) * pace);

            float dmg = heavy ? heavyDamage : lightDamage * (_comboStep == 3 ? 1.5f : 1f);
            if (_gear != null) dmg *= _gear.DamageMultiplier * (!heavy && _gear.Edged ? 1.2f : 1f);
            bool landed = HitInFront(dmg, heavy ? AttackKind.Heavy : AttackKind.Light);
            if (landed && _gear != null) _gear.RegisterHit(heavy);

            yield return new WaitForSeconds((heavy ? heavyRecover : lightRecover) * pace);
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

        /// <summary>Dispara a esquiva por código (tour de prints).</summary>
        public void ForceDodge()
        {
            if (!_busy) StartCoroutine(Dodge());
        }

        /// <summary>Provoca a esquiva por código, na direção pedida (tour de prints).</summary>
        public void RequestDodge(Vector3 worldDirection)
        {
            if (!isActiveAndEnabled || Time.time < _nextDodge) return;
            StartCoroutine(Dodge(worldDirection));
        }

        private IEnumerator Dodge(Vector3? forcedDirection = null)
        {
            _busy = true;
            bool dive = _weapons != null && _weapons.Aiming;
            _nextDodge = dive
                ? Time.time + dodgeCooldown + 0.75f
                : Time.time + dodgeDuration + dodgeCooldown;
            SfxBank.Dodged();

            Vector2 input = GameInput.Move();
            Transform cam = Camera.main != null ? Camera.main.transform : transform;
            Vector3 dir = forcedDirection ?? (Vector3.ProjectOnPlane(cam.forward, Vector3.up).normalized * input.y
                        + Vector3.ProjectOnPlane(cam.right, Vector3.up).normalized * input.x);
            dir = Vector3.ProjectOnPlane(dir, Vector3.up);
            if (dir.sqrMagnitude < 0.01f) dir = -transform.forward; // sem direção: pula para trás
            dir.Normalize();

            if (dive)
            {
                // Shootdodge: invulnerável só no voo; no chão o corpo fica exposto.
                _mover.StartDive(dir);
                _health.SetInvulnerable(_mover.LastDiveAirTime);
                // Mergulhar em câmera lenta custa Foco; sem medidor, o mergulho continua normal.
                _focus?.DiveBurst(_mover.LastDiveAirTime);
                while (_mover.Diving || _mover.Prone) yield return null;
            }
            else
            {
                _anim.Trigger("Dodge");
                _health.SetInvulnerable(dodgeDuration);
                _mover.FaceInstant(transform.position + dir);
                for (float t = 0f; t < dodgeDuration; t += Time.deltaTime)
                {
                    _mover.AddMotion(dir * (dodgeDistance * Time.deltaTime / dodgeDuration));
                    yield return null;
                }
            }
            _busy = false;
        }

        /// <summary>Acerta quem estiver na frente. Devolve verdadeiro se pegou alguém.</summary>
        private bool HitInFront(float damage, AttackKind kind)
        {
            float r = reach + (_gear != null ? _gear.ReachBonus : 0f);
            Vector3 center = transform.position + Vector3.up + transform.forward * (r * 0.6f);
            var hits = Physics.OverlapSphere(center, r * 0.6f, ~0, QueryTriggerInteraction.Ignore);
            var done = new System.Collections.Generic.HashSet<Health>();
            foreach (var h in hits)
            {
                var hp = h.GetComponentInParent<Health>();
                if (hp == null || hp == _health || hp.Team == _health.Team || !done.Add(hp)) continue;
                Deal(hp, damage, kind);
            }
            return done.Count > 0;
        }

        private void Deal(Health target, float damage, AttackKind kind)
        {
            if (target == null || target.IsDead) return;
            Vector3 dir = Vector3.ProjectOnPlane(target.transform.position - transform.position, Vector3.up).normalized;
            // Ponto do impacto: altura do peito (ou do rosto no golpe forte), do lado de quem bate.
            Vector3 point = target.transform.position + Vector3.up * (kind == AttackKind.Light ? 0.45f : 0.65f) - dir * 0.2f;
            target.TakeDamage(new DamageInfo(damage, kind, gameObject, dir) { Point = point });
            SfxBank.Impact();
            // O hit-stop e o tranco vêm do CharacterPhysicsRig; a câmera só reforça o golpe pesado.
            if (kind is AttackKind.Heavy or AttackKind.Counter) CameraShake.Shake(0.06f, 0.14f);
            if (_focus != null) _focus.OnHitLanded();
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(transform.position + Vector3.up + transform.forward * (reach * 0.6f), reach * 0.6f);
        }
    }
}
