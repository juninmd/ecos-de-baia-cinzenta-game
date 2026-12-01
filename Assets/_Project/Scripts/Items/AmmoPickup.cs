using Ecos.Combat;
using Ecos.Investigation;
using UnityEngine;

namespace Ecos.Items
{
    /// <summary>Caixa de munição no cenário: enche a reserva de uma arma do arsenal.</summary>
    public class AmmoPickup : MonoBehaviour, IInteractable
    {
        [SerializeField] private int slot;
        [SerializeField] private int rounds = 24;

        public void Configure(int weaponSlot, int amount)
        {
            slot = weaponSlot;
            rounds = Mathf.Max(1, amount);
        }

        public string Prompt => $"{rounds} balas";

        public bool CanInteract => rounds > 0;

        public void Interact(GameObject interactor)
        {
            if (!CanInteract || interactor == null || !interactor.TryGetComponent(out Arsenal arsenal)) return;
            if (arsenal.AddAmmo(slot, rounds) <= 0) return;
            rounds = 0;
            gameObject.SetActive(false);
        }
    }
}
