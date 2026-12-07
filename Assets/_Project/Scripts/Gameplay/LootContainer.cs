using System.Collections;
using Ecos.Audio;
using Ecos.Investigation;
using UnityEngine;

namespace Ecos.Gameplay
{
    /// <summary>Gaveta, armário, mala de carro: abre uma vez e entrega o que tem dentro.</summary>
    public class LootContainer : MonoBehaviour, IInteractable
    {
        [SerializeField] private string title = "Gaveta";
        [SerializeField] private string[] itemIds = { "grampo" };
        [SerializeField] private string[] itemNames = { "Grampo" };
        [SerializeField] private int[] counts = { 2 };
        [SerializeField] private Transform lid;
        [SerializeField] private Vector3 openOffset = new(0f, 0f, 0.35f);
        private bool _opened;

        public void Configure(string name, string[] ids, string[] names, int[] amounts, Transform lidTransform)
        {
            title = name; itemIds = ids; itemNames = names; counts = amounts; lid = lidTransform;
        }

        public string Prompt => $"Revistar {title}";
        public bool CanInteract => !_opened;

        public void Interact(GameObject interactor)
        {
            if (_opened) return;
            _opened = true;
            SfxBank.Ui();
            if (lid != null) lid.localPosition += openOffset;
            var inv = PlayerInventory.Instance;
            if (inv == null) return;
            for (int i = 0; i < itemIds.Length; i++)
                inv.Give(itemIds[i], i < counts.Length ? counts[i] : 1, i < itemNames.Length ? itemNames[i] : itemIds[i]);
        }
    }
}
