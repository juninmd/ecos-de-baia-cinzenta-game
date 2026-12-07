using System.Collections;
using Ecos.Audio;
using Ecos.Investigation;
using UnityEngine;

namespace Ecos.Gameplay
{
    /// <summary>Item solto no cenário (chave, grampo, bateria): E pega e guarda no inventário.</summary>
    public class InventoryPickup : MonoBehaviour, IInteractable
    {
        [SerializeField] private string itemId = "chave";
        [SerializeField] private string displayName = "Chave";
        [SerializeField] private int count = 1;
        private bool _taken;

        public void Configure(string id, string name, int amount) { itemId = id; displayName = name; count = amount; }

        public string Prompt => $"Pegar {displayName}";
        public bool CanInteract => !_taken && PlayerInventory.Instance != null;

        public void Interact(GameObject interactor)
        {
            if (!CanInteract) return;
            if (PlayerInventory.Instance.Give(itemId, count, displayName) <= 0) return; // mão cheia
            _taken = true;
            SfxBank.Ui();
            gameObject.SetActive(false);
        }
    }
}
