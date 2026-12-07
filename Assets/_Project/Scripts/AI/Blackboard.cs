using System;
using System.Collections.Generic;

namespace Ecos.AI
{
    /// <summary>
    /// Quadro-negro da IA: memória compartilhada por chave (último ponto onde viu o Gabo, alvo,
    /// "ouviu tiro"...). Observadores são avisados quando um valor muda. Ideia adaptada do
    /// Blackboard do NPBehave (Nils Kübler, MIT); o quadro pode ter um pai (o do esquadrão).
    /// </summary>
    public class Blackboard
    {
        private readonly Dictionary<string, object> _data = new();
        private readonly Dictionary<string, List<Action<object>>> _observers = new();
        public Blackboard Parent { get; }

        public Blackboard(Blackboard parent = null) => Parent = parent;

        public void Set<T>(string key, T value)
        {
            if (_data.TryGetValue(key, out var old) && Equals(old, value)) return;
            _data[key] = value;
            if (_observers.TryGetValue(key, out var list))
                foreach (var cb in list.ToArray()) cb(value);
        }

        public T Get<T>(string key, T fallback = default)
        {
            if (_data.TryGetValue(key, out var v) && v is T t) return t;
            return Parent != null ? Parent.Get(key, fallback) : fallback;
        }

        public bool Has(string key) => _data.ContainsKey(key) || (Parent != null && Parent.Has(key));

        public void Unset(string key)
        {
            if (!_data.Remove(key)) return;
            if (_observers.TryGetValue(key, out var list))
                foreach (var cb in list.ToArray()) cb(null);
        }

        public void Observe(string key, Action<object> callback)
        {
            if (!_observers.TryGetValue(key, out var list)) _observers[key] = list = new List<Action<object>>();
            list.Add(callback);
        }

        public void StopObserving(string key, Action<object> callback)
        {
            if (_observers.TryGetValue(key, out var list)) list.Remove(callback);
        }
    }
}
