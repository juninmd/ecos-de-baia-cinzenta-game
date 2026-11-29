using System;
using UnityEngine;

namespace Ecos.Core
{
    /// <summary>
    /// Ponto central do jogo: estado atual, pausa e capítulo em andamento.
    /// Persiste entre cenas.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Tooltip("Capítulo do livro que esta sessão adapta (Parte I · A Chuva = 1).")]
        [SerializeField] private int currentChapter = 1;

        public GameState State { get; private set; } = GameState.Boot;
        public int CurrentChapter => currentChapter;

        public event Action<GameState, GameState> StateChanged;

        private GameState _stateBeforePause = GameState.Exploring;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        private void Start() => SetState(GameState.Exploring);

        private void Update()
        {
            if (GameInput.PausePressed() && State != GameState.Dead)
                TogglePause();
        }

        public void SetState(GameState next)
        {
            if (next == State) return;
            var previous = State;
            State = next;

            if (TimeController.Instance != null) TimeController.Instance.SetPaused(next == GameState.Paused);
            else Time.timeScale = next == GameState.Paused ? 0f : 1f;
            bool freeCursor = next is GameState.Paused or GameState.Dialogue or GameState.Investigating or GameState.Dead;
            Cursor.lockState = freeCursor ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = freeCursor;

            StateChanged?.Invoke(previous, next);
        }

        public void TogglePause()
        {
            if (State == GameState.Paused)
                SetState(_stateBeforePause);
            else
            {
                _stateBeforePause = State;
                SetState(GameState.Paused);
            }
        }

        public bool CanPlayerMove => State == GameState.Exploring;
    }
}
