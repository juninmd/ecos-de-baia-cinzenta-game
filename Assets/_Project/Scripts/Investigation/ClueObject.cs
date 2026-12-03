using Ecos.Dialogue;
using UnityEngine;

namespace Ecos.Investigation
{
    /// <summary>
    /// Objeto no cenário que entrega uma pista ao ser examinado. Se tiver falas, o exame
    /// vira uma conversa (o Gabo pensa alto, o Silva responde) e a pista entra no dossiê no fim.
    /// </summary>
    public class ClueObject : MonoBehaviour, IInteractable
    {
        [SerializeField] private ClueData clue;
        [SerializeField] private string prompt = "Examinar";
        [SerializeField] private bool disableAfterUse = true;
        [SerializeField] private DialogueLine[] examination = new DialogueLine[0];

        private bool _examining;

        public void Configure(ClueData data, string verb, DialogueLine[] lines = null)
        {
            clue = data;
            prompt = verb;
            examination = lines ?? new DialogueLine[0];
        }

        public ClueData Clue => clue;

        public string Prompt => clue != null ? $"{prompt}: {clue.title}" : prompt;
        public bool CanInteract => clue != null && !_examining && (CaseFile.Instance == null || !CaseFile.Instance.Has(clue));

        public void Interact(GameObject interactor)
        {
            if (!CanInteract) return;
            var runner = DialogueRunner.Instance;
            if (runner == null || examination == null || examination.Length == 0) { Collect(); return; }
            _examining = true;
            runner.Play(examination, Collect);
        }

        private void Collect()
        {
            _examining = false;
            var caseFile = CaseFile.Instance;
            if (caseFile != null) caseFile.Add(clue);
            Debug.Log($"[Pista] {clue.title} - {clue.description}");
            if (disableAfterUse) enabled = false;
        }
    }
}
