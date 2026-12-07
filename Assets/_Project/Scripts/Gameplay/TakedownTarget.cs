using System.Collections;
using Ecos.AI;
using Ecos.Audio;
using Ecos.Combat;
using Ecos.Core;
using Ecos.Investigation;
using UnityEngine;

namespace Ecos.Gameplay
{
    /// <summary>
    /// Abate silencioso (por trás, sem ser notado) e execução (guarda quebrada). Aparece como
    /// interação no inimigo: o <see cref="Interactor"/> do Gabo já mostra o aviso e aciona com E.
    /// </summary>
    public class TakedownTarget : MonoBehaviour, IInteractable
    {
        [SerializeField] private float stealthDistance = 1.8f;

        private Health _health;
        private Combatant _combatant;
        private EnemyPerception _perception;
        private EnemyPoise _poise;
        private EnemyBrain _brain;

        public static event System.Action<TakedownTarget, bool> Performed; // alvo, foi silencioso

        private void Awake()
        {
            _health = GetComponent<Health>();
            _combatant = GetComponent<Combatant>();
            _perception = GetComponent<EnemyPerception>();
            _poise = GetComponent<EnemyPoise>();
            _brain = GetComponent<EnemyBrain>();
            _morale = GetComponent<EnemyMorale>();
        }

        private bool Aware => _perception != null ? _perception.Aware
            : _brain != null && _brain.Current != EnemyBrain.State.Idle;

        private bool Stealth(out float dist)
        {
            dist = float.MaxValue;
            var p = PlayerRef.Transform;
            if (p == null) return false;
            Vector3 to = p.position - transform.position;
            to.y = 0f;
            dist = to.magnitude;
            float fromBehind = Vector3.Angle(-transform.forward, to);
            return TakedownRules.CanStealthTakedown(fromBehind, dist, Aware, 70f, stealthDistance);
        }

        private bool Execution()
        {
            var p = PlayerRef.Transform;
            if (p == null || _poise == null) return false;
            return TakedownRules.CanExecute(_poise.Broken, Vector3.Distance(p.position, transform.position));
        }

        private EnemyMorale _morale;
        private bool CanCuff => _morale != null && _morale.CanCuff;

        public string Prompt => CanCuff ? "Algemar" : Execution() ? "Executar" : "Abate silencioso";

        public bool CanInteract => _health != null && !_health.IsDead && (CanCuff || Execution() || Stealth(out _));

        public void Interact(GameObject interactor)
        {
            if (!CanInteract) return;
            if (CanCuff) { _morale.Cuff(); return; }
            bool silent = !Execution();
            StartCoroutine(Perform(interactor, silent));
        }

        private IEnumerator Perform(GameObject interactor, bool silent)
        {
            var pc = PlayerRef.Controller;
            if (pc != null) { pc.FaceInstant(transform.position); pc.MovementLocked = true; }
            var anim = new AnimatorBridge(interactor.GetComponentInChildren<Animator>());
            anim.Trigger("Heavy");
            if (_brain != null) _brain.enabled = false;
            yield return new WaitForSeconds(0.25f);

            bool boss = _combatant != null && _combatant.IsBoss;
            if (TimeController.Instance != null) TimeController.Instance.HitStop(0.05f, silent ? 0.08f : 0.16f);
            if (!silent) SfxBank.Impact();
            float dmg = TakedownRules.Damage(boss, _health.Pool.Max, _health.Pool.Current);
            if (boss || dmg < _health.Pool.Current)
            {
                _health.TakeDamage(new DamageInfo(dmg, AttackKind.Unblockable, interactor, transform.position - interactor.transform.position));
                if (_brain != null) _brain.enabled = true;
            }
            else _health.Kill(); // sem evento de dano: abate silencioso não grita para os outros
            _poise?.Meter.Consume();
            if (!silent) NoiseSystem.Emit(transform.position, 6f, NoiseKind.Impact, interactor);
            EventBus<EnemyTakenDown>.Publish(new EnemyTakenDown { Silent = silent, Execution = !silent });
            Performed?.Invoke(this, silent);

            yield return new WaitForSeconds(0.35f);
            if (pc != null) pc.MovementLocked = false;
        }
    }
}
