using System;
using System.Collections.Generic;

namespace Ecos.AI
{
    /// <summary>
    /// Máquina de estados genérica, sem MonoBehaviour. Ideia adaptada do UnityHFSM (Inspiaaa, MIT):
    /// estados com entrar/atualizar/sair, transições com condição (de um estado ou de qualquer um)
    /// e tempo no estado. Reescrita enxuta em Ecos.*.
    /// </summary>
    public class StateMachine<TState> where TState : struct, Enum
    {
        private class StateDef
        {
            public Action Enter, Exit;
            public Action<float> Update;
        }

        private struct Edge
        {
            public bool Any;
            public TState From, To;
            public Func<bool> When;
        }

        private readonly Dictionary<TState, StateDef> _states = new();
        private readonly List<Edge> _transitions = new();

        public TState Current { get; private set; }
        public TState Previous { get; private set; }
        public float TimeInState { get; private set; }
        public bool Started { get; private set; }
        public event Action<TState, TState> Changed;

        public StateMachine<TState> State(TState s, Action enter = null, Action<float> update = null, Action exit = null)
        {
            _states[s] = new StateDef { Enter = enter, Update = update, Exit = exit };
            return this;
        }

        public StateMachine<TState> Transition(TState from, TState to, Func<bool> when)
        {
            _transitions.Add(new Edge { From = from, To = to, When = when });
            return this;
        }

        /// <summary>Transição que vale de qualquer estado (ex.: "morreu").</summary>
        public StateMachine<TState> AnyTransition(TState to, Func<bool> when)
        {
            _transitions.Add(new Edge { Any = true, To = to, When = when });
            return this;
        }

        public void Start(TState initial)
        {
            Started = true;
            Current = initial;
            Previous = initial;
            TimeInState = 0f;
            Get(initial)?.Enter?.Invoke();
        }

        public void Tick(float dt)
        {
            if (!Started) return;
            foreach (var t in _transitions)
            {
                if (!t.Any && !EqualityComparer<TState>.Default.Equals(t.From, Current)) continue;
                if (t.Any && EqualityComparer<TState>.Default.Equals(t.To, Current)) continue;
                if (t.When == null || !t.When()) continue;
                Set(t.To);
                break;
            }
            TimeInState += dt;
            Get(Current)?.Update?.Invoke(dt);
        }

        /// <summary>Troca de estado na hora (ignora as condições).</summary>
        public void Set(TState next)
        {
            if (Started && EqualityComparer<TState>.Default.Equals(next, Current)) return;
            Get(Current)?.Exit?.Invoke();
            Previous = Current;
            Current = next;
            TimeInState = 0f;
            Started = true;
            Get(next)?.Enter?.Invoke();
            Changed?.Invoke(Previous, Current);
        }

        private StateDef Get(TState s) => _states.TryGetValue(s, out var d) ? d : null;
    }
}
