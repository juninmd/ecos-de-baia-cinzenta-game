using System;
using System.Collections.Generic;

namespace Ecos.Gameplay
{
    /// <summary>
    /// Arrombar fechadura: o grampo gira (0..180°), existe um ponto doce escondido. Girar a
    /// tranca perto dele abre; longe, a tranca trava e o grampo sofre. Grampo gasto quebra.
    /// </summary>
    public class LockpickState
    {
        public float SweetSpot { get; }
        public float Tolerance { get; }
        public float PickHealth { get; private set; } = 1f;
        public bool Open { get; private set; }
        public bool PickBroken => PickHealth <= 0f;

        public LockpickState(float sweetSpotDeg, float toleranceDeg)
        {
            SweetSpot = Math.Clamp(sweetSpotDeg, 0f, 180f);
            Tolerance = Math.Max(1f, toleranceDeg);
        }

        /// <summary>Quanto a tranca gira (0..1) com o grampo neste ângulo: 1 só no ponto doce.</summary>
        public float MaxTurn(float pickAngle)
        {
            float off = Math.Abs(pickAngle - SweetSpot);
            if (off <= Tolerance) return 1f;
            return Math.Max(0f, 1f - (off - Tolerance) / 60f);
        }

        /// <summary>Tenta girar a tranca até <paramref name="turn"/> (0..1). Forçar além do possível gasta o grampo.</summary>
        public void Apply(float pickAngle, float turn, float dt)
        {
            if (Open || PickBroken) return;
            float max = MaxTurn(pickAngle);
            if (turn >= 0.98f && max >= 1f) { Open = true; return; }
            if (turn > max + 0.02f) PickHealth = Math.Max(0f, PickHealth - dt * 0.9f);
        }

        /// <summary>Grampo novo (gastou um do inventário).</summary>
        public void NewPick() => PickHealth = 1f;
    }

    /// <summary>Teclado numérico de cofre/porta: digita, confere, bloqueia depois de 3 erros.</summary>
    public class KeypadCode
    {
        private readonly string _code;
        public string Entered { get; private set; } = "";
        public int Failures { get; private set; }
        public int MaxFailures = 3;
        public bool Unlocked { get; private set; }
        public bool LockedOut => Failures >= MaxFailures;
        public int Length => _code.Length;

        public KeypadCode(string code) => _code = code ?? "";

        /// <summary>Digita um número. Ao completar o tamanho, confere sozinho. Devolve verdadeiro se abriu.</summary>
        public bool Press(char digit)
        {
            if (Unlocked || LockedOut || !char.IsDigit(digit)) return Unlocked;
            Entered += digit;
            if (Entered.Length < _code.Length) return false;
            if (Entered == _code) Unlocked = true;
            else Failures++;
            Entered = "";
            return Unlocked;
        }

        public void Clear() => Entered = "";
        public void ResetFailures() => Failures = 0;
    }

    /// <summary>
    /// Quebra-cabeça de alavancas: cada alavanca inverte a si e às vizinhas indicadas
    /// (estilo "Lights Out"); resolve quando todas estiverem ligadas.
    /// </summary>
    public class SwitchPuzzle
    {
        private readonly bool[] _on;
        private readonly int[][] _links;
        public int Moves { get; private set; }
        public int Count => _on.Length;

        /// <param name="links">Para cada alavanca, as outras que ela também inverte.</param>
        public SwitchPuzzle(bool[] initial, int[][] links)
        {
            _on = (bool[])initial.Clone();
            _links = links ?? new int[initial.Length][];
        }

        public bool IsOn(int i) => _on[i];

        public bool Solved
        {
            get { foreach (var b in _on) if (!b) return false; return true; }
        }

        public void Toggle(int i)
        {
            if (i < 0 || i >= _on.Length || Solved) return;
            Moves++;
            _on[i] = !_on[i];
            if (i < _links.Length && _links[i] != null)
                foreach (var j in _links[i]) if (j >= 0 && j < _on.Length && j != i) _on[j] = !_on[j];
        }

        /// <summary>Cadeia simples: cada alavanca inverte as vizinhas da esquerda e da direita.</summary>
        public static int[][] ChainLinks(int count)
        {
            var l = new int[count][];
            for (int i = 0; i < count; i++)
            {
                var n = new List<int>();
                if (i > 0) n.Add(i - 1);
                if (i < count - 1) n.Add(i + 1);
                l[i] = n.ToArray();
            }
            return l;
        }
    }

    /// <summary>Sequência certa (ex.: girar válvulas na ordem do bilhete): errou, volta do zero.</summary>
    public class SequenceLock
    {
        private readonly int[] _sequence;
        public int Progress { get; private set; }
        public bool Solved => Progress >= _sequence.Length;
        public SequenceLock(params int[] sequence) => _sequence = sequence ?? Array.Empty<int>();

        public bool Input(int value)
        {
            if (Solved) return true;
            if (_sequence[Progress] == value) Progress++;
            else Progress = _sequence.Length > 0 && _sequence[0] == value ? 1 : 0;
            return Solved;
        }
    }
}
