using System.Collections;
using Ecos.Audio;
using Ecos.Investigation;
using UnityEngine;

namespace Ecos.Gameplay
{
    /// <summary>Inventário do Gabo (chaves, grampos, garrafas, baterias). Wrapper do <see cref="Inventory"/>.</summary>
    public class PlayerInventory : MonoBehaviour
    {
        public static PlayerInventory Instance { get; private set; }
        public Inventory Items { get; } = new Inventory();

        /// <summary>Último item recebido (o HUD mostra um aviso curto).</summary>
        public string LastAdded { get; private set; }
        public float LastAddedAt { get; private set; } = -99f;

        private void Awake()
        {
            Instance = this;
            Items.SetLimit("garrafa", 3);
            Items.SetLimit("grampo", 5);
        }

        private void OnDestroy() { if (Instance == this) Instance = null; }

        public int Give(string id, int count, string displayName = null)
        {
            int n = Items.Add(id, count);
            if (n > 0)
            {
                LastAdded = $"{displayName ?? id} ×{n}";
                LastAddedAt = Time.unscaledTime;
                EventBus<ItemCollected>.Publish(new ItemCollected { Id = id, Count = n });
            }
            return n;
        }
    }
}
