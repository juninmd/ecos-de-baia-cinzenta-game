using UnityEngine;

namespace Ecos.Investigation
{
    /// <summary>
    /// Objeto no cenário que entrega uma pista ao ser examinado.
    /// </summary>
    public class ClueObject : MonoBehaviour, IInteractable
    {
        [SerializeField] private ClueData clue;
        [SerializeField] private string prompt = "Examinar";
        [SerializeField] private bool disableAfterUse = true;

        public void Configure(ClueData data, string verb)
        {
            clue = data;
            prompt = verb;
        }

        public ClueData Clue => clue;

        public string Prompt => clue != null ? $"{prompt}: {clue.title}" : prompt;
        public bool CanInteract => clue != null && (CaseFile.Instance == null || !CaseFile.Instance.Has(clue));

        public void Interact(GameObject interactor)
        {
            if (!CanInteract) return;
            CaseFile.Instance?.Add(clue);
            Debug.Log($"[Pista] {clue.title} — {clue.description}");
            if (disableAfterUse) enabled = false;
        }
    }
}
