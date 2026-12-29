using System.Collections.Generic;
using System.Linq;
using Ecos.Combat;
using Ecos.Core;
using Ecos.Investigation;
using Ecos.Player;
using UnityEngine;

namespace Ecos.Save
{
    /// <summary>
    /// Guarda o último checkpoint, carrega o save ao abrir a cena e revive o Gabo
    /// no checkpoint quando ele cai (as pistas nunca se perdem).
    /// </summary>
    public class CheckpointManager : MonoBehaviour
    {
        public static CheckpointManager Instance { get; private set; }

        [SerializeField] private bool loadOnStart = true;

        private PlayerController _player;
        private Health _playerHealth;
        private SaveData _last;

        /// <summary>Checkpoint gravado em disco (o HUD avisa o jogador).</summary>
        public event System.Action<string> Recorded;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(this); return; }
            Instance = this;
        }

        private void Start()
        {
            FindPlayer();
            if (_last != null) return; // o roteiro já continuou um save
            _last = loadOnStart ? SaveSystem.Read() : null;
            if (_last != null) Apply(_last, restoreHealth: true);
            else Record("inicio", save: false);
        }

        /// <summary>
        /// Continua o save em disco se <paramref name="accepts"/> reconhecer o checkpoint. O Gabo volta com a
        /// vida cheia: um checkpoint com 5 de vida prenderia o jogador.
        /// </summary>
        public bool TryContinue(System.Func<string, bool> accepts)
        {
            var data = SaveSystem.Read();
            if (data == null || !accepts(data.checkpointId)) return false;
            FindPlayer();
            _last = data;
            Apply(data, restoreHealth: false);
            return true;
        }

        private void FindPlayer()
        {
            if (_player != null) return;
            var go = GameObject.FindWithTag("Player");
            if (go != null)
            {
                _player = go.GetComponentInParent<PlayerController>();
                _playerHealth = go.GetComponentInParent<Health>();
                if (_playerHealth != null) _playerHealth.Died += OnPlayerDied;
            }
        }

        private void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null) return;
            // Se outro sistema trocou o estado por cima da queda, a tela de queda volta: sem ela não há como retornar.
            if (gm.State == GameState.Exploring && _playerHealth != null && _playerHealth.IsDead) gm.SetState(GameState.Dead);
            if (gm.State == GameState.Dead && GameInput.RetryPressed()) Respawn();
        }

        /// <param name="announce">Falso grava em silêncio (sem aviso no HUD nem contar como trecho vencido).</param>
        public void Record(string checkpointId, bool save = true, bool announce = true)
        {
            if (_player == null) return;
            _last = new SaveData
            {
                chapter = GameManager.Instance != null ? GameManager.Instance.CurrentChapter : 1,
                checkpointId = checkpointId,
                position = _player.transform.position,
                rotationY = _player.transform.eulerAngles.y,
                health = _playerHealth != null ? _playerHealth.Pool.Current : -1f,
                clueIds = CaseFile.Instance != null ? CaseFile.Instance.ClueIds.ToList() : new List<string>(),
            };
            if (!save) return;
            try { SaveSystem.Write(_last); }
            catch (System.Exception e)
            {
                Debug.LogWarning($"[Save] Não foi possível salvar: {e.Message}");
                return;
            }
            if (announce) Recorded?.Invoke(checkpointId);
        }

        private void OnPlayerDied()
        {
            GameManager.Instance?.SetState(GameState.Dead);
            AttackCoordinator.Clear();
        }

        public void Respawn()
        {
            if (_last != null) Apply(_last, restoreHealth: false);
            if (_playerHealth != null) _playerHealth.Revive();
            GameManager.Instance?.SetState(GameState.Exploring);
        }

        private void OnDestroy()
        {
            if (_playerHealth != null) _playerHealth.Died -= OnPlayerDied;
            if (Instance == this) Instance = null;
        }

        private void Apply(SaveData data, bool restoreHealth)
        {
            var caseFile = CaseFile.Instance;
            if (caseFile != null) caseFile.RestoreIds(data.clueIds);
            if (_player != null) _player.Teleport(data.position, Quaternion.Euler(0f, data.rotationY, 0f));
            if (restoreHealth && _playerHealth != null && data.health > 0f) _playerHealth.Pool.Set(data.health);
        }
    }
}
