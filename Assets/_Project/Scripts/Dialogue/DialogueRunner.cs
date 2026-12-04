using System;
using System.Collections.Generic;
using Ecos.Core;
using UnityEngine;

namespace Ecos.Dialogue
{
    /// <summary>
    /// Toca uma conversa por vez: põe o jogo em <see cref="GameState.Dialogue"/> (mundo parado),
    /// avança com E / clique / Enter e devolve o controle no fim. A caixa de texto é do HUD.
    /// </summary>
    public class DialogueRunner : MonoBehaviour
    {
        public static DialogueRunner Instance { get; private set; }

        private DialogueCursor _cursor;
        private Action _onDone;
        private int _startFrame;
        private int _closeFrame = -1;

        /// <summary>Conversa na tela, ou null.</summary>
        public DialogueCursor Cursor => _cursor;
        public bool Active => _cursor != null || _closeFrame >= 0;

        /// <summary>Pula as conversas sem mostrar (o tour de prints não aperta botões).</summary>
        public bool Instant { get; set; }

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(this); return; }
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        /// <summary>Começa a conversa. Sem falas, já ocupado ou no modo instantâneo, chama <paramref name="onDone"/> na hora.</summary>
        public void Play(IReadOnlyList<DialogueLine> lines, Action onDone = null)
        {
            if (Instant || Active || lines == null || lines.Count == 0)
            {
                onDone?.Invoke();
                return;
            }
            _cursor = new DialogueCursor(lines);
            _onDone = onDone;
            _startFrame = Time.frameCount;
            GameManager.Instance?.SetState(GameState.Dialogue);
        }

        /// <summary>Encerra a conversa agora (tour de prints).</summary>
        public void SkipAll()
        {
            if (Active) Close();
        }

        private void Update()
        {
            var gm = GameManager.Instance;
            // Pausado: nada anda, nem o fechamento. Fechar aqui deixaria a pausa voltar para uma conversa que já acabou.
            if (gm != null && gm.State == GameState.Paused) return;

            // Fecha um quadro depois da última fala: o mesmo toque não reabre a conversa.
            if (_closeFrame >= 0)
            {
                if (Time.frameCount > _closeFrame) Close();
                return;
            }
            if (_cursor == null) return;

            // Outro sistema tirou o jogo da conversa (cutscene, queda): encerra e entrega o que ela guardava.
            if (gm != null && gm.State != GameState.Dialogue) { Close(); return; }

            // O input vem antes do relógio da máquina de escrever: no quadro em que a fala termina
            // de digitar, o mesmo toque completava e passava adiante (o texto nunca era lido).
            if (Time.frameCount != _startFrame && GameInput.DialogueAdvancePressed())
            {
                if (!_cursor.Advance()) { _cursor.Tick(Time.unscaledDeltaTime); return; }
                _cursor = null;
                _closeFrame = Time.frameCount;
                return;
            }
            _cursor.Tick(Time.unscaledDeltaTime);
        }

        private void Close()
        {
            _cursor = null;
            _closeFrame = -1;
            var gm = GameManager.Instance;
            if (gm != null && gm.State == GameState.Dialogue) gm.SetState(GameState.Exploring);
            var done = _onDone;
            _onDone = null;
            done?.Invoke();
        }
    }
}
