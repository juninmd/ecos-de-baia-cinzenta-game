using System;
using System.Collections.Generic;

namespace Ecos.AI
{
    /// <summary>Resultado de um nó da árvore de comportamento.</summary>
    public enum BtStatus { Success, Failure, Running }

    /// <summary>
    /// Árvore de comportamento mínima, sem MonoBehaviour (testável). Ideia e nomes adaptados de
    /// fluid-behavior-tree (Ash Blue, MIT) e NPBehave (Nils Kübler, MIT): nós compostos
    /// (sequência, seletor, paralelo), decoradores (inverter, repetir, cooldown) e folhas
    /// (condição, ação, espera). Reescrita em Ecos.*; o tempo entra por parâmetro.
    /// </summary>
    public abstract class BtNode
    {
        public string Name { get; set; }
        public BtStatus LastStatus { get; private set; } = BtStatus.Failure;

        public BtStatus Tick(float dt)
        {
            LastStatus = OnTick(dt);
            return LastStatus;
        }

        protected abstract BtStatus OnTick(float dt);

        /// <summary>Volta ao estado inicial (ex.: quando um ramo de cima foi interrompido).</summary>
        public virtual void Reset() { }
    }

    /// <summary>Roda os filhos em ordem; falha no primeiro que falhar (E lógico).</summary>
    public class BtSequence : BtNode
    {
        private readonly List<BtNode> _children = new();
        private int _index;
        public BtSequence(params BtNode[] children) => _children.AddRange(children);
        public BtSequence Add(BtNode n) { _children.Add(n); return this; }

        protected override BtStatus OnTick(float dt)
        {
            while (_index < _children.Count)
            {
                var s = _children[_index].Tick(dt);
                if (s == BtStatus.Running) return s;
                if (s == BtStatus.Failure) { Reset(); return s; }
                _index++;
            }
            Reset();
            return BtStatus.Success;
        }

        public override void Reset()
        {
            _index = 0;
            foreach (var c in _children) c.Reset();
        }
    }

    /// <summary>Tenta os filhos em ordem até um dar certo (OU lógico, "fallback").</summary>
    public class BtSelector : BtNode
    {
        private readonly List<BtNode> _children = new();
        private int _index;
        public BtSelector(params BtNode[] children) => _children.AddRange(children);
        public BtSelector Add(BtNode n) { _children.Add(n); return this; }

        protected override BtStatus OnTick(float dt)
        {
            while (_index < _children.Count)
            {
                var s = _children[_index].Tick(dt);
                if (s == BtStatus.Running) return s;
                if (s == BtStatus.Success) { Reset(); return s; }
                _index++;
            }
            Reset();
            return BtStatus.Failure;
        }

        public override void Reset()
        {
            _index = 0;
            foreach (var c in _children) c.Reset();
        }
    }

    /// <summary>
    /// Seletor reativo: reavalia do primeiro filho a cada tick, então um ramo de prioridade alta
    /// (ex.: "vi o Gabo") interrompe um de prioridade baixa ("patrulhar") no meio.
    /// </summary>
    public class BtPrioritySelector : BtNode
    {
        private readonly List<BtNode> _children = new();
        private int _running = -1;
        public BtPrioritySelector(params BtNode[] children) => _children.AddRange(children);

        protected override BtStatus OnTick(float dt)
        {
            for (int i = 0; i < _children.Count; i++)
            {
                var s = _children[i].Tick(dt);
                if (s == BtStatus.Failure) continue;
                if (_running >= 0 && _running != i) _children[_running].Reset();
                _running = s == BtStatus.Running ? i : -1;
                return s;
            }
            _running = -1;
            return BtStatus.Failure;
        }

        public override void Reset()
        {
            _running = -1;
            foreach (var c in _children) c.Reset();
        }
    }

    /// <summary>Roda todos os filhos juntos. Sucesso quando <c>successNeeded</c> derem certo.</summary>
    public class BtParallel : BtNode
    {
        private readonly List<BtNode> _children = new();
        private readonly int _successNeeded;
        public BtParallel(int successNeeded, params BtNode[] children)
        {
            _children.AddRange(children);
            _successNeeded = Math.Max(1, successNeeded);
        }

        protected override BtStatus OnTick(float dt)
        {
            int ok = 0, fail = 0;
            foreach (var c in _children)
            {
                var s = c.Tick(dt);
                if (s == BtStatus.Success) ok++;
                else if (s == BtStatus.Failure) fail++;
            }
            if (ok >= _successNeeded) { Reset(); return BtStatus.Success; }
            if (_children.Count - fail < _successNeeded) { Reset(); return BtStatus.Failure; }
            return BtStatus.Running;
        }

        public override void Reset() { foreach (var c in _children) c.Reset(); }
    }

    public class BtCondition : BtNode
    {
        private readonly Func<bool> _test;
        public BtCondition(Func<bool> test) => _test = test;
        protected override BtStatus OnTick(float dt) => _test() ? BtStatus.Success : BtStatus.Failure;
    }

    public class BtAction : BtNode
    {
        private readonly Func<float, BtStatus> _run;
        public BtAction(Func<float, BtStatus> run) => _run = run;
        public BtAction(Action run) => _run = _ => { run(); return BtStatus.Success; };
        protected override BtStatus OnTick(float dt) => _run(dt);
    }

    /// <summary>Espera um tempo (em segundos) devolvendo Running e depois Success.</summary>
    public class BtWait : BtNode
    {
        private readonly float _seconds;
        private float _elapsed;
        public BtWait(float seconds) => _seconds = seconds;
        protected override BtStatus OnTick(float dt)
        {
            _elapsed += dt;
            if (_elapsed < _seconds) return BtStatus.Running;
            _elapsed = 0f;
            return BtStatus.Success;
        }
        public override void Reset() => _elapsed = 0f;
    }

    public class BtInverter : BtNode
    {
        private readonly BtNode _child;
        public BtInverter(BtNode child) => _child = child;
        protected override BtStatus OnTick(float dt) => _child.Tick(dt) switch
        {
            BtStatus.Success => BtStatus.Failure,
            BtStatus.Failure => BtStatus.Success,
            _ => BtStatus.Running,
        };
        public override void Reset() => _child.Reset();
    }

    /// <summary>Repete o filho N vezes (N &lt;= 0: para sempre). Para no primeiro fracasso.</summary>
    public class BtRepeat : BtNode
    {
        private readonly BtNode _child;
        private readonly int _times;
        private int _done;
        public BtRepeat(BtNode child, int times = 0) { _child = child; _times = times; }
        protected override BtStatus OnTick(float dt)
        {
            var s = _child.Tick(dt);
            if (s == BtStatus.Failure) { _done = 0; return s; }
            if (s == BtStatus.Running) return s;
            _done++;
            if (_times > 0 && _done >= _times) { _done = 0; return BtStatus.Success; }
            return BtStatus.Running;
        }
        public override void Reset() { _done = 0; _child.Reset(); }
    }

    /// <summary>Depois de um sucesso, falha direto por <c>seconds</c> (ex.: não gritar "ali!" toda hora).</summary>
    public class BtCooldown : BtNode
    {
        private readonly BtNode _child;
        private readonly float _seconds;
        private float _left;
        public BtCooldown(BtNode child, float seconds) { _child = child; _seconds = seconds; }
        protected override BtStatus OnTick(float dt)
        {
            if (_left > 0f) { _left -= dt; return BtStatus.Failure; }
            var s = _child.Tick(dt);
            if (s == BtStatus.Success) _left = _seconds;
            return s;
        }
        public override void Reset() => _child.Reset();
    }
}
