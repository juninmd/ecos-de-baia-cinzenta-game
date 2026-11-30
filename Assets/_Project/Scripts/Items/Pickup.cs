using Ecos.Investigation;
using UnityEngine;

namespace Ecos.Items
{
    /// <summary>Item no cenário (analgésico ou curativo) que o Gabo pega com E.</summary>
    public class Pickup : MonoBehaviour, IInteractable
    {
        [SerializeField] private FirstAidItem item;
        [SerializeField] private int amount = 1;

        public void Configure(FirstAidItem kind, int count)
        {
            item = kind;
            amount = Mathf.Max(1, count);
        }

        public string Prompt
        {
            get
            {
                string name = item == FirstAidItem.Painkiller ? "Pegar analgésico" : "Pegar curativo";
                return amount > 1 ? $"{name} ×{amount}" : name;
            }
        }

        public bool CanInteract => amount > 0;

        public void Interact(GameObject interactor)
        {
            if (!CanInteract || interactor == null || !interactor.TryGetComponent(out FirstAidKit kit)) return;
            amount -= kit.Collect(item, amount);
            if (amount <= 0) gameObject.SetActive(false); // bolso cheio: o que sobrou fica no chão
        }
    }
}
