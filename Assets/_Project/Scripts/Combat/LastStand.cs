using System;
using Ecos.Audio;
using Ecos.CameraRig;
using Ecos.Core;
using Ecos.Items;
using Ecos.Player;
using UnityEngine;

namespace Ecos.Combat
{
    /// <summary>
    /// Último Recurso (o "last man standing" de Max Payne 3): o tiro que levaria o Gabo a zero
    /// abre uma janela em câmera lenta. Derrubar quem atirou gasta um analgésico e devolve parte
    /// da vida; deixar a janela passar é morte. As contas ficam em <see cref="LastStandMath"/>.
    /// </summary>
    [RequireComponent(typeof(Health), typeof(FirstAidKit))]
    public class LastStand : MonoBehaviour
    {
        private enum Phase { Idle, Down, Survived, Died }

        [SerializeField] private float slowScale = 0.22f;

        private Health _health;
        private FirstAidKit _kit;
        private PlayerController _mover;
        private Arsenal _weapons;
        private CameraTargetRig _camera;
        private Phase _phase;
        private float _elapsed;
        private Health _target;

        /// <summary>Verdadeiro enquanto o Gabo está no chão esperando o tiro certeiro.</summary>
        public bool Down => _phase == Phase.Down;

        /// <summary>Quem derrubou o Gabo: é ele que precisa cair para o Gabo levantar.</summary>
        public Health Target => _target;

        public string TargetName
        {
            get
            {
                if (_target == null || !_target.TryGetComponent(out Combatant c)) return "o atirador";
                string name = c.DisplayName;
                bool hasArticle = name.StartsWith("O ") || name.StartsWith("A ")
                    || name.StartsWith("Os ") || name.StartsWith("As ");
                return hasArticle ? name : "o " + name;
            }
        }

        public float TimeLeft => LastStandMath.TimeLeft(_elapsed);
        public float Normalized => LastStandMath.Normalized(_elapsed);

        /// <summary>Começou a queda (o HUD abre o aviso).</summary>
        public event Action<Health> Started;

        /// <summary>Acabou: verdadeiro se o Gabo levantou.</summary>
        public event Action<bool> Resolved;

        private void Awake()
        {
            _health = GetComponent<Health>();
            _kit = GetComponent<FirstAidKit>();
            _mover = GetComponent<PlayerController>();
            _weapons = GetComponent<Arsenal>();
            _camera = GetComponent<CameraTargetRig>();
            _health.LethalGuard = Guard;
        }

        private void OnDestroy()
        {
            if (_health != null && _health.LethalGuard == (Func<DamageInfo, bool>)Guard) _health.LethalGuard = null;
            Cleanup();
        }

        private void OnDisable() => Cleanup();

        /// <summary>
        /// Chamado por <see cref="Health"/> quando o dano aplicado zeraria a vida. Devolve verdadeiro
        /// para segurar o Gabo em 1 de vida e abrir a janela; falso deixa a morte acontecer.
        /// </summary>
        private bool Guard(DamageInfo info)
        {
            Health attacker = info.Source != null ? info.Source.GetComponentInParent<Health>() : null;
            bool canStart = LastStandMath.CanStart(
                lethal: true,
                alreadyDown: _phase != Phase.Idle,
                dead: _health.IsDead,
                painkillers: _kit != null ? _kit.Rules.Painkillers : 0);

            if (!canStart || attacker == null || attacker == _health || attacker.IsDead) return false;

            _phase = Phase.Down;
            _elapsed = 0f;
            _target = attacker;
            _target.Died += OnTargetDied;

            // O resto da rajada não mata durante a queda: a conta é só com quem deu o tiro fatal.
            _health.SetInvulnerable(LastStandMath.WindowSeconds);
            if (_mover != null) _mover.Downed = true;
            if (_weapons != null) _weapons.AimLocked = true;
            if (_camera != null)
            {
                _camera.Downed = true;
                _camera.FocusTarget = attacker.transform;
            }
            TimeController.Instance?.SetCinematicSlow(slowScale);
            SfxBank.HitTaken();
            Started?.Invoke(attacker);
            return true;
        }

        private void Update()
        {
            if (_phase != Phase.Down)
            {
                // Uma queda por vez, não uma por partida: resolvida a anterior e com o Gabo de pé,
                // a próxima pode abrir outra janela (cada uma custa um analgésico).
                if (_phase != Phase.Idle && !_health.IsDead) _phase = Phase.Idle;
                return;
            }
            // Pausa e dossiê não gastam a janela: ela é curta justamente para o jogador decidir,
            // e quem abriu o menu voltava para "O GABO CAIU" sem ter atirado.
            if (GameManager.Instance != null && GameManager.Instance.WorldFrozen) return;
            _elapsed += Time.unscaledDeltaTime; // a janela corre em tempo real, não no bullet time
            if (LastStandMath.TimedOut(_elapsed)) Resolve(false);
        }

        private void OnTargetDied() => Resolve(true);

        private void Resolve(bool survived)
        {
            if (_phase != Phase.Down) return;
            _phase = survived ? Phase.Survived : Phase.Died;
            bool paid = survived && _kit != null && _kit.SpendPainkiller();

            Cleanup();
            if (survived && paid)
            {
                _health.Pool.Set(LastStandMath.ReviveHealth(_health.Pool.Max));
                _health.SetInvulnerable(LastStandMath.GraceSeconds);
                SfxBank.Ui();
            }
            else
            {
                // Sem analgésico (ou sem alvo): a queda vira morte de verdade, avisando os sistemas
                // que escutam Died (ragdoll, câmera, checkpoint).
                _health.Kill();
                if (GameManager.Instance != null && GameManager.Instance.State == GameState.Exploring)
                    GameManager.Instance.SetState(GameState.Dead);
            }

            Resolved?.Invoke(survived && paid);
        }

        /// <summary>Devolve controle, câmera e tempo ao normal, aconteça o que acontecer.</summary>
        private void Cleanup()
        {
            if (_target != null) _target.Died -= OnTargetDied;
            _target = null;
            _elapsed = 0f;
            if (_mover != null) _mover.Downed = false;
            if (_weapons != null) _weapons.AimLocked = false;
            if (_camera != null)
            {
                _camera.Downed = false;
                _camera.FocusTarget = null;
            }
            TimeController.Instance?.ClearCinematicSlow();
        }
    }
}
