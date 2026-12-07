using System;
using System.Collections.Generic;

namespace Ecos.Gameplay
{
    /// <summary>Uma pilha de itens no inventário (ex.: 3 garrafas, 1 chave do galpão).</summary>
    [Serializable]
    public class ItemStack
    {
        public string id;
        public int count;
        public ItemStack(string id, int count) { this.id = id; this.count = count; }
    }

    /// <summary>
    /// Inventário por id de item com pilhas e limite por item, sem MonoBehaviour (testável).
    /// Estrutura adaptada do InventorySO/ItemStack do Unity Open Project 1 (Apache-2.0):
    /// adicionar/remover por quantidade, contar, saber se tem. Itens de chave não empilham.
    /// </summary>
    public class Inventory
    {
        private readonly List<ItemStack> _stacks = new();
        private readonly Dictionary<string, int> _limits = new();
        public IReadOnlyList<ItemStack> Stacks => _stacks;
        public event Action<string, int> Changed; // id, quantidade nova

        /// <summary>Limite de um item (ex.: no máximo 3 garrafas na mão). 0 = sem limite.</summary>
        public void SetLimit(string id, int max) => _limits[id] = Math.Max(0, max);

        public int Count(string id)
        {
            foreach (var s in _stacks) if (s.id == id) return s.count;
            return 0;
        }

        public bool Has(string id, int amount = 1) => Count(id) >= amount;

        /// <summary>Adiciona até o limite e devolve quantos entraram de fato.</summary>
        public int Add(string id, int amount = 1)
        {
            if (string.IsNullOrEmpty(id) || amount <= 0) return 0;
            int have = Count(id);
            int room = _limits.TryGetValue(id, out var max) && max > 0 ? Math.Max(0, max - have) : amount;
            int added = Math.Min(room, amount);
            if (added <= 0) return 0;
            var stack = Find(id);
            if (stack == null) _stacks.Add(new ItemStack(id, added));
            else stack.count += added;
            Changed?.Invoke(id, have + added);
            return added;
        }

        public bool Remove(string id, int amount = 1)
        {
            var stack = Find(id);
            if (stack == null || stack.count < amount || amount <= 0) return false;
            stack.count -= amount;
            if (stack.count == 0) _stacks.Remove(stack);
            Changed?.Invoke(id, stack.count);
            return true;
        }

        /// <summary>Para o save: lista "id:quantidade".</summary>
        public List<string> Serialize()
        {
            var list = new List<string>();
            foreach (var s in _stacks) list.Add($"{s.id}:{s.count}");
            return list;
        }

        public void Restore(IEnumerable<string> entries)
        {
            _stacks.Clear();
            foreach (var e in entries)
            {
                int i = e.LastIndexOf(':');
                if (i <= 0 || !int.TryParse(e.Substring(i + 1), out int n)) continue;
                Add(e.Substring(0, i), n);
            }
        }

        private ItemStack Find(string id)
        {
            foreach (var s in _stacks) if (s.id == id) return s;
            return null;
        }
    }
}
