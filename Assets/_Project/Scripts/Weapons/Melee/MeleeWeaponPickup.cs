using Ecos.Investigation;
using UnityEngine;

namespace Ecos.Weapons
{
    /// <summary>Arma branca no chão (E pega). Também é o que fica quando o Gabo larga uma arma.</summary>
    public class MeleeWeaponPickup : MonoBehaviour, IInteractable
    {
        [SerializeField] private MeleeWeaponData weapon;
        [Tooltip("Golpes restantes (-1 = cheia).")]
        [SerializeField] private int hits = -1;

        private bool _taken;

        public void Configure(MeleeWeaponData data, int hitsLeft = -1)
        {
            weapon = data;
            hits = hitsLeft;
        }

        public string Prompt => weapon != null ? $"Pegar {weapon.displayName}" : "Pegar";
        public bool CanInteract => weapon != null && !_taken;

        private void Start()
        {
            if (weapon == null || transform.Find("Visual") != null) return;
            var visual = BuildVisual(weapon);
            visual.name = "Visual";
            visual.transform.SetParent(transform, false);
            visual.transform.localPosition = new Vector3(0f, 0.04f, 0f);
            // Deitada no chão: o eixo comprido (Y) vira horizontal.
            visual.transform.localRotation = Quaternion.Euler(0f, 0f, 90f) * Quaternion.Euler(weapon.model != null ? weapon.modelEuler : Vector3.zero);
        }

        public void Interact(GameObject interactor)
        {
            if (!CanInteract || interactor == null || !interactor.TryGetComponent(out MeleeWeaponHolder holder)) return;
            _taken = true;
            holder.Equip(weapon, hits);
            Destroy(gameObject);
        }

        /// <summary>Modelo da arma branca: o CC0 se houver, senão o montado com primitivas.</summary>
        public static GameObject BuildVisual(MeleeWeaponData data)
        {
            GameObject go;
            if (data.model != null)
            {
                go = Instantiate(data.model);
                ModelFit.StripColliders(go);
                ModelFit.FitLength(go, data.modelLength);
            }
            else go = ProceduralMeleeModel.Build(data.shape, data.modelLength, data.tint);
            return go;
        }

        /// <summary>Cria a arma no chão em tempo de jogo (largada ao trocar).</summary>
        public static MeleeWeaponPickup Spawn(MeleeWeaponData data, int hitsLeft, Vector3 position)
        {
            var go = new GameObject($"Arma branca: {data.displayName}");
            go.transform.position = position;
            var trigger = go.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.center = new Vector3(0f, 0.3f, 0f);
            trigger.size = new Vector3(1.1f, 0.8f, 1.1f);
            var pickup = go.AddComponent<MeleeWeaponPickup>();
            pickup.Configure(data, hitsLeft);
            return pickup;
        }
    }
}
