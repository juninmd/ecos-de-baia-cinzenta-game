using System.Collections;
using Ecos.Core;
using UnityEngine;

namespace Ecos.Combat
{
    /// <summary>
    /// IA simples de capanga: persegue, espera a vez (no máximo 2 atacam juntos),
    /// avisa o golpe (janela de contra-ataque), ataca, cambaleia ao apanhar.
    /// Anda com CharacterController; NavMesh entra quando houver cenário de verdade.
    /// </summary>
    [RequireComponent(typeof(CharacterController), typeof(Health), typeof(Combatant))]
    public class EnemyBrain : MonoBehaviour
    {
        public enum State { Idle, Chase, Wait, Telegraph, Attack, Stagger, Dead }

        [SerializeField] protected float moveSpeed = 2.6f;
        [SerializeField] protected float aggroRange = 12f;
        [SerializeField] protected float attackRange = 1.7f;
        [SerializeField] protected float waitRadius = 3.5f;
        [SerializeField] protected float damage = 10f;
        [SerializeField] protected float telegraphTime = 0.6f;
        [SerializeField] protected float attackCooldown = 1.2f;
        [SerializeField] protected float staggerTime = 0.5f;
        [SerializeField] protected float separationRadius = 1.5f;
        [SerializeField] protected Color telegraphColor = new(1f, 0.85f, 0.2f);

        protected CharacterController Controller;
        protected Health Health;
        protected Combatant Combatant;
        protected Transform Player;
        protected Health PlayerHealth;
        protected AnimatorBridge Anim;
        private Renderer[] _renderers;
        private MaterialPropertyBlock _mpb;
        private float _nextAttack;
        private float _vertical;
        /// <summary>Corrotina em andamento (ataque, cambaleio): o subclasse usa a mesma para poder ser interrompida.</summary>
        protected Coroutine Routine;

        public State Current { get; protected set; } = State.Idle;

        protected virtual void Awake()
        {
            Controller = GetComponent<CharacterController>();
            Health = GetComponent<Health>();
            Combatant = GetComponent<Combatant>();
            Anim = new AnimatorBridge(GetComponentInChildren<Animator>());
            _renderers = GetComponentsInChildren<Renderer>();
            _mpb = new MaterialPropertyBlock();
            Health.Damaged += OnDamaged;
            Health.Died += OnDied;
            Combatant.Countered += _ => Interrupt(staggerTime * 2f);
        }

        protected virtual void Start()
        {
            var p = GameObject.FindWithTag("Player");
            if (p != null)
            {
                PlayerHealth = p.GetComponentInParent<Health>();
                Player = PlayerHealth != null ? PlayerHealth.transform : p.transform;
            }
            _nextAttack = Time.time + Random.Range(0.5f, 1.5f);
            // A instalação automática só vê quem está ativo ao carregar a cena; capangas e chefe
            // entram depois, então pedem aqui o corpo físico (ragdoll, queda no contra-ataque).
            Ecos.Characters.CharacterPhysicsRig.Install(GetComponentInChildren<Animator>());
        }

        protected virtual bool UsesAttackTokens => true;

        private Ecos.AI.EnemyPerception _perception;
        private bool _perceptionChecked;

        /// <summary>
        /// Parado, quando o capanga entra na luta. Com <see cref="Ecos.AI.EnemyPerception"/> (capanga furtivo),
        /// só depois do alerta (visão, barulho, aliado); sem ela, pelo raio fixo de aggro de sempre.
        /// </summary>
        protected virtual bool NoticesPlayer(float dist)
        {
            if (!_perceptionChecked) { _perceptionChecked = true; _perception = GetComponent<Ecos.AI.EnemyPerception>(); }
            if (_perception != null && _perception.enabled) return _perception.Aware;
            return dist <= aggroRange;
        }

        protected virtual void Update()
        {
            if (Current == State.Dead) return;
            ApplyGravity();
            if (Player == null || (PlayerHealth != null && PlayerHealth.IsDead)) { Current = State.Idle; ReleaseToken(); return; }
            if (GameManager.Instance != null && GameManager.Instance.WorldFrozen) return;
            if (Current is State.Telegraph or State.Attack or State.Stagger) return;

            float dist = FlatDistance();
            if (Current == State.Idle && !NoticesPlayer(dist)) return;

            FacePlayer();
            bool myTurn = !UsesAttackTokens || AttackCoordinator.TryAcquire(this);
            if (!myTurn)
            {
                Current = State.Wait;
                // Circula a uma distância segura esperando a vez.
                float gap = dist - waitRadius;
                Vector3 side = Vector3.Cross(Vector3.up, ToPlayer()).normalized * 0.4f;
                Move(Steer((ToPlayer().normalized * Mathf.Clamp(gap, -1f, 1f) + side) * (moveSpeed * 0.6f)));
                return;
            }

            if (dist > attackRange)
            {
                ReleaseToken(); // a vez é para atacar, não para andar: dois correndo travavam a onda
                Current = State.Chase;
                Move(Steer(ToPlayer().normalized * moveSpeed));
                return;
            }
            if (Time.time >= _nextAttack) Routine = StartCoroutine(AttackRoutine());
            else ReleaseToken(); // esperando a recarga: o lugar é de quem já pode atacar
        }

        /// <summary>Escolhe e executa um ataque. Chefes sobrescrevem.</summary>
        protected virtual IEnumerator AttackRoutine()
        {
            yield return Telegraph(telegraphTime);
            yield return Strike(damage, AttackKind.Light, attackRange + 0.3f);
            yield return Recover(attackCooldown);
        }

        protected IEnumerator Telegraph(float time)
        {
            Current = State.Telegraph;
            Combatant.IsTelegraphing = true;
            Anim.Trigger("Telegraph");
            SetTint(telegraphColor);
            yield return new WaitForSeconds(time);
            Combatant.IsTelegraphing = false;
            ClearTint();
        }

        protected IEnumerator Strike(float dmg, AttackKind kind, float range)
        {
            Current = State.Attack;
            Anim.Trigger(kind == AttackKind.Heavy || kind == AttackKind.Unblockable ? "Heavy" : "Attack");
            if (CanHit(range) && FacingPlayer())
                PlayerHealth.TakeDamage(new DamageInfo(dmg, kind, gameObject, ToPlayer().normalized));
            yield return new WaitForSeconds(0.25f);
        }

        protected IEnumerator Recover(float cooldown)
        {
            _nextAttack = Time.time + cooldown;
            ReleaseToken();
            Current = State.Chase;
            Routine = null;
            yield break;
        }

        protected virtual void OnDamaged(DamageInfo info, float dealt)
        {
            // Contra-ataque derruba o capanga (ragdoll de verdade) e ele levanta sozinho.
            if (info.Kind == AttackKind.Counter && !Health.IsDead
                && TryGetComponent(out Ecos.Characters.CharacterPhysicsRig rig) && rig.TryKnockdown(info, out float down))
            {
                Interrupt(down);
                return;
            }
            // Golpe forte: tranco para trás com root motion (Hit_Knockback_RM); leve: reação curta.
            Anim.Trigger(info.Kind == AttackKind.Heavy ? "Knockback" : "Hit");
            // Golpe leve não interrompe um ataque já lançado; forte e contra-ataque sim.
            bool interrupts = Current != State.Attack || info.Kind != AttackKind.Light;
            if (interrupts) Interrupt(staggerTime);
            Controller.Move(info.Direction * 0.35f);
        }

        protected void Interrupt(float time)
        {
            if (Current == State.Dead) return;
            if (Routine != null) StopCoroutine(Routine);
            Combatant.IsTelegraphing = false;
            Combatant.IsDangerous = false;
            ClearTint();
            Routine = StartCoroutine(StaggerRoutine(time));
        }

        private IEnumerator StaggerRoutine(float time)
        {
            Current = State.Stagger;
            ReleaseToken();
            yield return new WaitForSeconds(time);
            Current = State.Chase;
            Routine = null;
        }

        protected virtual void OnDied()
        {
            if (Routine != null) StopCoroutine(Routine);
            Current = State.Dead;
            Combatant.IsTelegraphing = false;
            Combatant.IsDangerous = false;
            ReleaseToken();
            Anim.Trigger("Die");
            SetTint(new Color(0.3f, 0.3f, 0.3f));
            Controller.enabled = false;
            // Sem animação de morte ainda: deita o corpo.
            if (GetComponentInChildren<Animator>() == null) transform.rotation *= Quaternion.Euler(-80f, 0f, 0f);
        }

        private void OnDisable() => ReleaseToken();

        protected void ReleaseToken() => AttackCoordinator.Release(this);

        protected Vector3 ToPlayer() => Vector3.ProjectOnPlane(Player.position - transform.position, Vector3.up);
        protected float FlatDistance() => ToPlayer().magnitude;
        protected bool FacingPlayer() => Vector3.Angle(transform.forward, ToPlayer()) < 75f;

        /// <summary>
        /// O golpe só acerta perto, na mesma altura e com o mundo andando: um ataque já lançado
        /// não pode derrubar o Gabo no meio de uma cutscene ou conversa, nem acertar a passarela de baixo.
        /// </summary>
        protected bool CanHit(float range) =>
            PlayerHealth != null
            && !PlayerHealth.IsDead // rajada em voo não continua pintando o cadáver atrás da tela de morte
            && !(GameManager.Instance != null && GameManager.Instance.WorldFrozen)
            && FlatDistance() <= range
            && Mathf.Abs(Player.position.y - transform.position.y) < 1.6f;

        protected void FacePlayer()
        {
            Vector3 d = ToPlayer();
            if (d.sqrMagnitude < 0.01f) return;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(d), 540f * Time.deltaTime);
        }

        protected void Move(Vector3 velocity)
        {
            Anim.Float("Speed", velocity.magnitude);
            if (Controller.enabled) Controller.Move(velocity * Time.deltaTime);
        }

        /// <summary>
        /// Corrige a direção desejada: separa dos outros capangas e desvia de paredes/caixas.
        /// Sem NavMesh, é o suficiente para a arena não virar um amontoado no canto.
        /// </summary>
        protected Vector3 Steer(Vector3 desired)
        {
            float magnitude = desired.magnitude;
            if (magnitude < 0.001f) return desired;
            Vector3 dir = desired / magnitude;

            Vector3 push = Vector3.zero;
            foreach (var other in Ecos.Combat.Combatant.All)
            {
                if (other == Combatant || !other.Alive) continue;
                Vector3 away = transform.position - other.transform.position;
                away.y = 0f;
                float d = away.magnitude;
                if (d > 0.001f && d < separationRadius)
                    push += away / d * (1f - d / separationRadius);
            }

            Vector3 origin = transform.position + Vector3.up;
            if (Physics.SphereCast(origin, 0.35f, dir, out var hit, 1f, ~0, QueryTriggerInteraction.Ignore)
                && !hit.transform.CompareTag("Player"))
            {
                Vector3 side = Vector3.Cross(Vector3.up, dir);
                if (Vector3.Dot(side, hit.normal) < 0f) side = -side;
                dir = (dir + side * 0.9f).normalized;
            }

            return dir * magnitude + push * (moveSpeed * 0.7f);
        }

        protected void ApplyGravity()
        {
            if (!Controller.enabled) return;
            if (Controller.isGrounded && _vertical < 0f) _vertical = -2f;
            _vertical += -20f * Time.deltaTime;
            Controller.Move(Vector3.up * (_vertical * Time.deltaTime));
        }

        protected void ClearTint()
        {
            _mpb.Clear();
            foreach (var r in _renderers) r.SetPropertyBlock(_mpb);
        }

        protected void SetTint(Color c)
        {
            foreach (var r in _renderers)
            {
                r.GetPropertyBlock(_mpb);
                _mpb.SetColor("_BaseColor", c);
                r.SetPropertyBlock(_mpb);
            }
        }
    }
}
