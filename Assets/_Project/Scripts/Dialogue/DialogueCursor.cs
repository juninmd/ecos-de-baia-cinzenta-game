using System.Collections.Generic;
using UnityEngine;

namespace Ecos.Dialogue
{
    /// <summary>
    /// Posição dentro de uma conversa, sem MonoBehaviour (testável): qual fala está na tela
    /// e quantas letras já apareceram. O primeiro toque completa a fala; o segundo passa adiante.
    /// </summary>
    public class DialogueCursor
    {
        public const float CharsPerSecond = 48f;

        private readonly IReadOnlyList<DialogueLine> _lines;
        private float _shown;

        public DialogueCursor(IReadOnlyList<DialogueLine> lines) => _lines = lines;

        public int Index { get; private set; }
        public int Count => _lines?.Count ?? 0;
        public bool Finished => Index >= Count;
        public DialogueLine Current => Finished ? null : _lines[Index];
        public int VisibleChars => Mathf.Min(Length, (int)_shown);
        public bool LineComplete => _shown >= Length;

        private int Length => Current?.text?.Length ?? 0;

        public void Tick(float delta)
        {
            if (Finished || delta <= 0f) return;
            _shown = Mathf.Min(Length, _shown + delta * CharsPerSecond);
        }

        /// <summary>Completa a fala ou passa para a próxima. Devolve verdadeiro quando a conversa acaba.</summary>
        public bool Advance()
        {
            if (Finished) return true;
            if (!LineComplete)
            {
                _shown = Length;
                return false;
            }
            Index++;
            _shown = 0f;
            return Finished;
        }
    }
}
