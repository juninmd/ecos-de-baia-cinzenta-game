using System;
using System.Collections.Generic;

namespace Ecos.AI
{
    /// <summary>Uma ação que o planejador pode encadear: precisa de fatos, produz fatos, tem custo.</summary>
    public class GoapAction
    {
        public string Name;
        public float Cost = 1f;
        public readonly Dictionary<string, bool> Preconditions = new();
        public readonly Dictionary<string, bool> Effects = new();

        public GoapAction(string name, float cost = 1f) { Name = name; Cost = cost; }
        public GoapAction Needs(string fact, bool value = true) { Preconditions[fact] = value; return this; }
        public GoapAction Gives(string fact, bool value = true) { Effects[fact] = value; return this; }
    }

    /// <summary>
    /// Planejador GOAP (Goal-Oriented Action Planning): acha a sequência de ações mais barata que
    /// leva o mundo do estado atual até o objetivo. Algoritmo adaptado de sploreg/goap
    /// (Brent Anthony Owens, MIT): busca em grafo com cada ação usada no máximo uma vez, escolhendo
    /// a folha de menor custo. Aqui com fatos booleanos e sem GameObject (testável).
    /// Uso no Ecos: chefe decide "pegar arma → recarregar → atirar" ou "procurar cobertura".
    /// </summary>
    public static class GoapPlanner
    {
        private class Node
        {
            public Node Parent;
            public float Cost;
            public Dictionary<string, bool> State;
            public GoapAction Action;
        }

        /// <summary>Devolve a lista de ações em ordem, ou null se não há plano.</summary>
        public static List<GoapAction> Plan(IReadOnlyDictionary<string, bool> world,
            IReadOnlyDictionary<string, bool> goal, IEnumerable<GoapAction> actions, int maxDepth = 8)
        {
            if (Satisfies(world, goal)) return new List<GoapAction>();
            var start = new Node { State = new Dictionary<string, bool>(Copy(world)) };
            var leaves = new List<Node>();
            Build(start, leaves, new List<GoapAction>(actions), goal, maxDepth);
            if (leaves.Count == 0) return null;
            Node best = leaves[0];
            foreach (var l in leaves) if (l.Cost < best.Cost) best = l;
            var plan = new List<GoapAction>();
            for (var n = best; n != null; n = n.Parent) if (n.Action != null) plan.Insert(0, n.Action);
            return plan;
        }

        private static void Build(Node parent, List<Node> leaves, List<GoapAction> usable,
            IReadOnlyDictionary<string, bool> goal, int depth)
        {
            if (depth <= 0) return;
            foreach (var a in usable)
            {
                if (!Satisfies(parent.State, a.Preconditions)) continue;
                var state = new Dictionary<string, bool>(parent.State);
                foreach (var e in a.Effects) state[e.Key] = e.Value;
                var node = new Node { Parent = parent, Cost = parent.Cost + a.Cost, State = state, Action = a };
                if (Satisfies(state, goal)) { leaves.Add(node); continue; }
                var rest = new List<GoapAction>(usable);
                rest.Remove(a);
                Build(node, leaves, rest, goal, depth - 1);
            }
        }

        public static bool Satisfies(IReadOnlyDictionary<string, bool> state, IReadOnlyDictionary<string, bool> test)
        {
            foreach (var t in test)
            {
                bool have = state.TryGetValue(t.Key, out var v) && v;
                if (have != t.Value) return false;
            }
            return true;
        }

        private static IEnumerable<KeyValuePair<string, bool>> Copy(IReadOnlyDictionary<string, bool> d) => d;
    }
}
