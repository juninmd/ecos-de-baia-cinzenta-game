using System;
using System.Collections.Generic;

namespace Ecos.Gameplay
{
    /// <summary>
    /// Pool genérico de objetos (cápsulas, cacos de vidro, papéis voando): reaproveita em vez de
    /// criar e destruir. Padrão "Object Pool" do Unity-Programming-Patterns (Erik Nordeus, MIT).
    /// </summary>
    public class ObjectPool<T> where T : class
    {
        private readonly Stack<T> _free = new();
        private readonly Func<T> _create;
        private readonly Action<T> _onGet, _onRelease;
        public int MaxSize { get; }
        public int CountInactive => _free.Count;
        public int CountAll { get; private set; }

        public ObjectPool(Func<T> create, Action<T> onGet = null, Action<T> onRelease = null, int maxSize = 64)
        {
            _create = create ?? throw new ArgumentNullException(nameof(create));
            _onGet = onGet;
            _onRelease = onRelease;
            MaxSize = Math.Max(1, maxSize);
        }

        public T Get()
        {
            T item;
            if (_free.Count > 0) item = _free.Pop();
            else { item = _create(); CountAll++; }
            _onGet?.Invoke(item);
            return item;
        }

        /// <summary>Devolve. Se o pool estiver cheio, devolve falso (o dono destrói o objeto).</summary>
        public bool Release(T item)
        {
            if (item == null) return false;
            _onRelease?.Invoke(item);
            if (_free.Count >= MaxSize) { CountAll--; return false; }
            _free.Push(item);
            return true;
        }
    }

    /// <summary>
    /// Barramento de eventos tipado: quem publica não conhece quem ouve (pista achada, porta
    /// aberta, alarme). Inspirado nos "event channels" do Unity Open Project 1 (Apache-2.0).
    /// </summary>
    public static class EventBus<T>
    {
        private static readonly List<Action<T>> Listeners = new();

        public static void Subscribe(Action<T> a) { if (!Listeners.Contains(a)) Listeners.Add(a); }
        public static void Unsubscribe(Action<T> a) => Listeners.Remove(a);

        public static void Publish(T evt)
        {
            if (Listeners.Count == 0) return;
            var snapshot = Listeners.ToArray();
            for (int i = snapshot.Length - 1; i >= 0; i--)
                snapshot[i](evt);
        }

        public static void Clear() => Listeners.Clear();
    }

    /// <summary>Eventos de jogo publicados no <see cref="EventBus{T}"/>.</summary>
    public struct DoorOpened { public string Id; }
    public struct ItemCollected { public string Id; public int Count; }
    public struct PuzzleSolved { public string Id; }
    public struct NoteRead { public string Id; public string Title; }
    public struct EnemyTakenDown { public bool Silent; public bool Execution; }
    public struct ParryLanded { }
}
