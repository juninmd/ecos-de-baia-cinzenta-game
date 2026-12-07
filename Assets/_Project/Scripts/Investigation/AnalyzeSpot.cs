using System.Collections.Generic;
using Ecos.Audio;
using Ecos.Gameplay;
using Ecos.UI;
using UnityEngine;

namespace Ecos.Investigation
{
    /// <summary>
    /// Ponto que pede análise demorada (mancha de sangue, cinzas de papel): E começa, segurar E
    /// enche a barra, soltar esvazia devagar. Pronto, a pista entra no dossiê.
    /// </summary>
    public class AnalyzeSpot : MonoBehaviour, IInteractable
    {
        [SerializeField] private ClueData clue;
        [SerializeField] private float seconds = 2.5f;
        [SerializeField] private string verb = "Analisar";
        private AnalysisProgress _progress;
        private bool _active;

        public void Configure(ClueData data, string action, float duration) { clue = data; verb = action; seconds = duration; }

        public float Progress => _progress != null ? _progress.Value : 0f;
        public bool Analyzing => _active;
        public string Prompt => clue != null ? $"{verb} (segure): {clue.title}" : verb;
        public bool CanInteract => clue != null && !_active && (CaseFile.Instance == null || !CaseFile.Instance.Has(clue));

        public void Interact(GameObject interactor)
        {
            _progress ??= new AnalysisProgress(seconds);
            _active = true;
        }

        private void Update()
        {
            if (!_active) return;
            var p = PlayerRef.Transform;
            bool near = p != null && Vector3.Distance(p.position, transform.position) < 2.5f;
            if (_progress.Tick(near && GameplayInput.InteractHeld(), Time.deltaTime))
            {
                _active = false;
                CaseFile.Instance?.Add(clue);
                SfxBank.Ui();
                return;
            }
            if (!near || _progress.Value <= 0f) _active = false;
        }

        private void OnGUI()
        {
            if (!_active || Event.current.type != EventType.Repaint) return;
            HudTheme.BeginScaled();
            var r = new Rect(HudTheme.W / 2f - 160, HudTheme.H * 0.62f, 320, 8);
            HudTheme.Line(r, _progress.Value, HudTheme.Accent);
            HudTheme.Text(new Rect(r.x, r.y - 28, r.width, 24), verb.ToUpperInvariant(), HudTheme.Style(14, HudTheme.Paper, FontStyle.Bold, TextAnchor.MiddleCenter));
            GUI.matrix = Matrix4x4.identity;
        }
    }
}
