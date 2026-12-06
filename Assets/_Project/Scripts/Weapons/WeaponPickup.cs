using Ecos.Combat;
using Ecos.Investigation;
using UnityEngine;

namespace Ecos.Weapons
{
    /// <summary>
    /// Arma de fogo no cenário (E pega): entra no arsenal no próximo número livre (4 a 9) com
    /// <see cref="rounds"/> balas na reserva. Se o Gabo já tem a arma, vira munição.
    /// </summary>
    public class WeaponPickup : MonoBehaviour, IInteractable
    {
        [SerializeField] private WeaponData weapon;
        [SerializeField] private int rounds = 12;

        private bool _taken;

        public void Configure(WeaponData data, int reserveRounds)
        {
            weapon = data;
            rounds = Mathf.Max(0, reserveRounds);
        }

        public string Prompt => weapon != null ? $"Pegar {weapon.displayName}" : "Pegar arma";
        public bool CanInteract => weapon != null && !_taken;

        private void Start()
        {
            if (weapon == null || weapon.model == null || transform.Find("Visual") != null) return;
            var visual = Instantiate(weapon.model, transform, false);
            visual.name = "Visual";
            ModelFit.StripColliders(visual);
            visual.transform.localPosition = new Vector3(0f, 0.05f, 0f);
            visual.transform.localRotation = Quaternion.Euler(90f, 0f, 0f) * Quaternion.Euler(weapon.modelEuler);
            ModelFit.FitLength(visual, weapon.modelLength);
            var skin = WeaponSkinStore.Skin(weapon.Id);
            SkinApplier.Apply(visual, skin, WeaponSkinStore.Wear(weapon.Id, skin));
        }

        public void Interact(GameObject interactor)
        {
            if (!CanInteract || interactor == null || !interactor.TryGetComponent(out Arsenal arsenal)) return;
            if (arsenal.AddWeapon(weapon, rounds) < 0) return;
            _taken = true;
            gameObject.SetActive(false);
        }
    }
}
