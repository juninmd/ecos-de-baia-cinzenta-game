using System.Collections.Generic;
using Ecos.Audio;
using Ecos.Investigation;
using Ecos.UI;
using UnityEngine;

namespace Ecos.Gameplay
{
    /// <summary>Colecionável (recorte de jornal sobre o caso antigo): conta no fim do capítulo.</summary>
    public class Collectible : MonoBehaviour, IInteractable
    {
        public static readonly List<Collectible> All = new();
        public static int Found { get; private set; }

        [SerializeField] private string collectibleId = "recorte_01";
        [SerializeField] private string title = "Recorte de jornal";
        [SerializeField] private float spin = 40f;
        public bool Taken { get; private set; }

        public void Configure(string id, string heading) { collectibleId = id; title = heading; }

        private void OnEnable() { if (!All.Contains(this)) All.Add(this); }
        private void OnDestroy() => All.Remove(this);

        private void Update() { if (!Taken) transform.Rotate(0f, spin * Time.deltaTime, 0f, Space.World); }

        public string Prompt => $"Pegar {title}";
        public bool CanInteract => !Taken;

        public void Interact(GameObject interactor)
        {
            if (Taken) return;
            Taken = true;
            Found++;
            SfxBank.Ui();
            EventBus<ItemCollected>.Publish(new ItemCollected { Id = collectibleId, Count = 1 });
            TutorialHints.Instance?.Once("colecionavel", $"{title} ({Found}/{All.Count}). Colecionáveis contam na nota do capítulo.");
            foreach (var r in GetComponentsInChildren<Renderer>()) r.enabled = false;
            foreach (var c in GetComponentsInChildren<Collider>()) c.enabled = false;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { All.Clear(); Found = 0; }
    }
}
