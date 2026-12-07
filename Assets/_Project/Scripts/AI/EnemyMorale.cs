using Ecos.Combat;
using Ecos.Core;
using UnityEngine;

namespace Ecos.AI
{
    /// <summary>
    /// Moral do capanga (opcional): com medo ele foge do Gabo; acuado e sob a mira, larga a arma e
    /// se rende. Rendido, o Gabo pode algemá-lo (E, pelo <see cref="Ecos.Gameplay.TakedownTarget"/>, que é a
    /// única interação do capanga): sai da luta sem morrer, conta como neutralizado.
    /// </summary>
    public class EnemyMorale : MonoBehaviour
    {
        [SerializeField] private float fleeSpeed = 3.4f;
        [SerializeField] private float aimConeDegrees = 6f;

        private Health _health;
        private Combatant _combatant;
        private EnemyBrain _brain;
        private CharacterController _cc;
        private AnimatorBridge _anim;
        private Transform _player;
        private Arsenal _arsenal;
        private FocusAbility _focus;
        private int _startAllies;

        public float Morale { get; private set; } = 1f;
        public bool Fleeing { get; private set; }
        public bool Surrendered { get; private set; }
        public bool Cuffed { get; private set; }

        /// <summary>Alguém foi rendido/algemado (estatísticas e conquistas ouvem).</summary>
        public static event System.Action<EnemyMorale> Neutralized;

        private void Awake()
        {
            _health = GetComponent<Health>();
            _combatant = GetComponent<Combatant>();
            _brain = GetComponent<EnemyBrain>();
            _cc = GetComponent<CharacterController>();
            _anim = new AnimatorBridge(GetComponentInChildren<Animator>());
        }

        private void Start()
        {
            var p = GameObject.FindWithTag("Player");
            if (p != null)
            {
                _player = p.transform.root;
                _arsenal = _player.GetComponentInChildren<Arsenal>();
                _focus = _player.GetComponentInChildren<FocusAbility>();
            }
            _startAllies = CountAllies(out _);
        }

        private void Update()
        {
            if (_health == null || _health.IsDead || Cuffed || _player == null) return;
            if (GameManager.Instance != null && GameManager.Instance.WorldFrozen) return;
            if (_brain != null && _brain.Current == EnemyBrain.State.Idle && !Surrendered) return; // nem entrou na luta

            int alive = CountAllies(out int total);
            int dead = Mathf.Max(0, _startAllies - alive);
            Morale = MoraleMath.Morale(_health.Pool.Normalized, alive, dead,
                _focus != null && _focus.Active);
            bool boss = _combatant != null && _combatant.IsBoss;
            float dist = Vector3.Distance(transform.position, _player.position);

            if (!Surrendered && MoraleMath.ShouldSurrender(Morale, AimedAt(), dist, boss)) Surrender();
            else if (!Surrendered) Fleeing = MoraleMath.ShouldFlee(Morale, boss);

            if (Surrendered) { _anim.Float("Speed", 0f); return; }
            if (Fleeing)
            {
                if (_brain != null) _brain.enabled = false;
                Vector3 away = transform.position - _player.position;
                away.y = 0f;
                if (away.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(away);
                if (_cc != null && _cc.enabled) _cc.Move((away.normalized * fleeSpeed + Vector3.down * 4f) * Time.deltaTime);
                _anim.Float("Speed", fleeSpeed);
                if (dist > 30f) Fleeing = false;
            }
            else if (_brain != null && !_brain.enabled) _brain.enabled = true;
        }

        private bool AimedAt()
        {
            if (_arsenal == null || !_arsenal.Aiming) return false;
            var cam = UnityEngine.Camera.main;
            if (cam == null) return false;
            Vector3 to = (transform.position + Vector3.up * 0.5f) - cam.transform.position;
            return Vector3.Angle(cam.transform.forward, to) < aimConeDegrees;
        }

        private int CountAllies(out int total)
        {
            int alive = 0;
            total = 0;
            foreach (var c in Combatant.All)
            {
                if (c == null || c == _combatant) continue;
                if ((c.transform.position - transform.position).sqrMagnitude > 400f) continue;
                total++;
                if (c.Alive) alive++;
            }
            return alive;
        }

        private void Surrender()
        {
            Surrendered = true;
            Fleeing = false;
            if (_brain != null) _brain.enabled = false;
            AttackCoordinator.Release(_brain);
            if (_combatant != null) { _combatant.IsTelegraphing = false; _combatant.IsDangerous = false; }
            _anim.Trigger("Hit");
            Ecos.UI.TutorialHints.Instance?.Once("rendicao", "Ele se rendeu. Chegue perto e aperte E para algemar.");
        }

        public bool CanCuff => Surrendered && !Cuffed;

        public void Cuff()
        {
            if (!CanCuff) return;
            Cuffed = true;
            if (_combatant != null) _combatant.enabled = false;
            Neutralized?.Invoke(this);
            // Fora da luta: a onda conta como derrotado (Died) e o corpo cai algemado, sem tiro.
            _health.Kill();
        }
    }
}
