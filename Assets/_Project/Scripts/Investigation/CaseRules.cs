using System;
using System.Collections.Generic;

namespace Ecos.Investigation
{
    /// <summary>
    /// Objetivos do capítulo em etapas (questline → etapas), adaptado da estrutura QuestSO/StepSO
    /// do Unity Open Project 1 (Apache-2.0): só uma etapa ativa, concluir avança, opcionais à parte.
    /// </summary>
    public class ObjectiveTracker
    {
        public class Objective
        {
            public string Id, Text;
            public bool Optional, Done;
        }

        private readonly List<Objective> _main = new();
        private readonly List<Objective> _optional = new();
        public int Index { get; private set; }
        public event Action<Objective> Completed, Activated;

        public Objective Current => Index < _main.Count ? _main[Index] : null;
        public bool AllDone => Index >= _main.Count;
        public IReadOnlyList<Objective> Optional => _optional;
        public IReadOnlyList<Objective> Main => _main;

        public ObjectiveTracker Add(string id, string text, bool optional = false)
        {
            var o = new Objective { Id = id, Text = text, Optional = optional };
            (optional ? _optional : _main).Add(o);
            return this;
        }

        /// <summary>
        /// Conclui por id. Etapa principal fora de ordem fica marcada e é pulada quando a vez dela
        /// chegar (o jogador pode falar com o Silva antes de examinar o corpo).
        /// </summary>
        public bool Complete(string id)
        {
            foreach (var o in _optional)
                if (o.Id == id && !o.Done) { o.Done = true; Completed?.Invoke(o); return true; }
            Objective hit = null;
            foreach (var o in _main) if (o.Id == id && !o.Done) { hit = o; break; }
            if (hit == null) return false;
            hit.Done = true;
            Completed?.Invoke(hit);
            int before = Index;
            while (Current != null && Current.Done) Index++;
            if (Index != before && Current != null) Activated?.Invoke(Current);
            return true;
        }

        public float Progress => _main.Count == 0 ? 1f : (float)Index / _main.Count;
    }

    /// <summary>Diário do detetive: entradas em ordem, sem repetir o mesmo título.</summary>
    public class JournalLog
    {
        public struct Entry { public string Title, Body; public float Time; }
        private readonly List<Entry> _entries = new();
        private readonly HashSet<string> _titles = new();
        public IReadOnlyList<Entry> Entries => _entries;

        public bool Add(string title, string body, float time)
        {
            if (string.IsNullOrEmpty(title) || !_titles.Add(title)) return false;
            _entries.Add(new Entry { Title = title, Body = body, Time = time });
            return true;
        }
    }

    /// <summary>
    /// Monólogo interno (voz do Gabo): fila com prioridade; uma fala por vez; cada id só uma vez;
    /// um respiro entre falas para não virar narração contínua.
    /// </summary>
    public class MonologueQueue
    {
        public struct Line { public string Id, Text; public int Priority; public float Seconds; }

        private readonly List<Line> _queue = new();
        private readonly HashSet<string> _said = new();
        public float Gap = 1.5f;
        public Line? Current { get; private set; }
        private float _left, _gapLeft;

        public bool Enqueue(string id, string text, int priority = 0, float seconds = 4f)
        {
            if (_said.Contains(id)) return false;
            foreach (var l in _queue) if (l.Id == id) return false;
            _queue.Add(new Line { Id = id, Text = text, Priority = priority, Seconds = Math.Max(1f, seconds) });
            _queue.Sort((a, b) => b.Priority.CompareTo(a.Priority));
            return true;
        }

        public void Tick(float dt)
        {
            if (Current.HasValue)
            {
                _left -= dt;
                if (_left > 0f) return;
                Current = null;
                _gapLeft = Gap;
                return; // o respiro começa no próximo tick
            }
            if (_gapLeft > 0f) { _gapLeft -= dt; return; }
            if (_queue.Count == 0) return;
            var next = _queue[0];
            _queue.RemoveAt(0);
            _said.Add(next.Id);
            Current = next;
            _left = next.Seconds;
        }
    }

    /// <summary>Contas do modo detetive (onda que se expande e realça o que está perto).</summary>
    public static class DetectiveMath
    {
        /// <summary>Raio da onda depois de <paramref name="t"/> segundos (desacelera no fim).</summary>
        public static float PulseRadius(float t, float maxRadius, float seconds)
        {
            if (seconds <= 0f) return maxRadius;
            float k = Math.Clamp(t / seconds, 0f, 1f);
            return maxRadius * (1f - (1f - k) * (1f - k));
        }

        /// <summary>Realce de um objeto a uma distância: aparece quando a onda passa, some com o tempo.</summary>
        public static float Highlight(float distance, float pulseRadius, float timeSinceReveal, float hold = 6f)
        {
            if (distance > pulseRadius) return 0f;
            if (timeSinceReveal > hold) return 0f;
            float fade = timeSinceReveal < hold - 1f ? 1f : hold - timeSinceReveal;
            return Math.Clamp(fade, 0f, 1f);
        }

        /// <summary>Pegadas: só a próxima de uma trilha aparece, e só perto o bastante.</summary>
        public static int NextVisibleFootprint(int lastFollowed, int count, float distanceToNext, float sight = 6f) =>
            lastFollowed + 1 < count && distanceToNext <= sight ? lastFollowed + 1 : -1;

        /// <summary>
        /// Examinar objeto: o detalhe escondido aparece quando o lado certo está virado para a câmera
        /// (cosseno entre a normal do detalhe e a direção da câmera acima do limite).
        /// </summary>
        public static bool DetailFacing(float dot, float threshold = 0.85f) => dot >= threshold;
    }
}
