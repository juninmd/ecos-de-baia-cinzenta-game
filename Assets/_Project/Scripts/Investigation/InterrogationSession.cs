using System.Collections.Generic;
using Ecos.Audio;
using Ecos.Gameplay;
using Ecos.UI;
using UnityEngine;

namespace Ecos.Investigation
{
    /// <summary>
    /// Interrogatório: E no suspeito abre. Escolha uma fala dele e reaja com Empatia (1),
    /// Pressão (2) ou Prova (3 + escolher a pista). Quebrar todas as mentiras arranca a confissão;
    /// pressão demais e ele se fecha. Q sai (dá para voltar depois, o estado fica).
    /// </summary>
    public class InterrogationSession : MonoBehaviour, IInteractable
    {
        [System.Serializable]
        public class Line { [TextArea(1, 3)] public string text; public bool lie; public string disprovedBy; }

        [SerializeField] private string suspect = "Suspeito";
        [SerializeField] private Line[] lines = new Line[0];
        [SerializeField, TextArea(2, 4)] private string confession = "Tá bom, tá bom... eu conto.";

        private Interrogation _i;
        private bool _open;
        private int _selected;
        private bool _choosingEvidence;
        private string _reply;

        public Interrogation State
        {
            get
            {
                if (_i != null) return _i;
                _i = new Interrogation();
                foreach (var l in lines) _i.Say(l.text, l.lie, l.disprovedBy);
                return _i;
            }
        }

        public void Configure(string name, Line[] statements, string confess) { suspect = name; lines = statements; confession = confess; _i = null; }

        public string Prompt => State.Confessed ? $"{suspect} (confessou)" : State.ClosedUp ? $"{suspect} (calado)" : $"Interrogar {suspect}";
        public bool CanInteract => !State.Confessed && !State.ClosedUp;

        public void Interact(GameObject interactor)
        {
            if (!CanInteract || !ModalPanel.TryOpen(this)) return;
            _open = true;
            _choosingEvidence = false;
            _reply = null;
        }

        private void Update()
        {
            if (!_open) return;
            if (GameplayInput.CancelPressed()) { Close(); return; }
            int d = GameplayInput.DigitPressed();
            if (_choosingEvidence || d < 1 || d > 3) return;
            if (d == 3) { _choosingEvidence = true; return; }
            Apply(d == 1 ? Approach.Empathy : Approach.Pressure, null);
        }

        private void Apply(Approach a, string evidence)
        {
            bool ok = State.Respond(_selected, a, evidence);
            _reply = State.Confessed ? confession
                : State.ClosedUp ? "Não falo mais nada. Quero meu advogado."
                : a == Approach.Evidence ? (ok ? "...De onde você tirou isso?" : "Isso não prova nada, detetive.")
                : a == Approach.Pressure ? "Tá me ameaçando?" : (ok ? "Olha... é verdade, juro." : "Hm.");
            SfxBank.Ui();
            if (State.Confessed) Journal.Instance?.Add($"Confissão de {suspect}", confession);
        }

        private void Close() { _open = false; ModalPanel.Close(this); }

        private void OnGUI()
        {
            if (!_open) return;
            HudTheme.BeginScaled();
            float w = 960f, h = 620f;
            var r = new Rect((HudTheme.W - w) / 2f, (HudTheme.H - h) / 2f, w, h);
            HudTheme.Panel(r, 0.92f);
            HudTheme.Text(new Rect(r.x + 32, r.y + 18, w, 34), HudTheme.Spaced("INTERROGATÓRIO") + "  ·  " + suspect, HudTheme.Style(20, HudTheme.Accent, FontStyle.Bold));
            HudTheme.Text(new Rect(r.x + 32, r.y + 58, 120, 20), "Tensão", HudTheme.Style(13, HudTheme.Dim));
            HudTheme.Line(new Rect(r.x + 110, r.y + 66, 260, 6), State.Stress, HudTheme.Danger);
            HudTheme.Text(new Rect(r.x + 400, r.y + 58, 120, 20), "Confiança", HudTheme.Style(13, HudTheme.Dim));
            HudTheme.Line(new Rect(r.x + 490, r.y + 66, 260, 6), State.Trust, HudTheme.Good);

            float y = r.y + 100;
            for (int i = 0; i < State.Statements.Count; i++)
            {
                var s = State.Statements[i];
                var lr = new Rect(r.x + 32, y, w - 64, 44);
                if (i == _selected) HudTheme.Fill(lr, new Color(1f, 1f, 1f, 0.08f));
                string mark = s.Broken ? "✗ " : "“ ";
                GUI.Label(lr, mark + s.Text, HudTheme.Style(16, s.Broken ? HudTheme.Dim : HudTheme.Paper, FontStyle.Normal, TextAnchor.MiddleLeft, true));
                if (GUI.Button(lr, GUIContent.none, GUIStyle.none)) { _selected = i; _choosingEvidence = false; }
                y += 48;
            }

            if (_choosingEvidence)
            {
                HudTheme.Text(new Rect(r.x + 32, y + 8, w, 24), "Mostrar qual prova?", HudTheme.Style(15, HudTheme.Accent, FontStyle.Bold));
                y += 40;
                var clues = CaseFile.Instance != null ? CaseFile.Instance.Clues : null;
                if (clues != null)
                    for (int i = 0; i < clues.Count; i++)
                    {
                        var br = new Rect(r.x + 32 + (i % 3) * 300, y + (i / 3) * 40, 290, 34);
                        if (GUI.Button(br, clues[i].title)) { _choosingEvidence = false; Apply(Approach.Evidence, clues[i].id); }
                    }
            }
            else
            {
                HudTheme.Text(new Rect(r.x + 32, r.yMax - 110, w, 24), "1 Empatia   ·   2 Pressão   ·   3 Mostrar prova   ·   clique numa fala para escolher   ·   Q sai",
                    HudTheme.Style(14, HudTheme.Dim));
            }
            if (!string.IsNullOrEmpty(_reply))
                HudTheme.Text(new Rect(r.x + 32, r.yMax - 70, w - 64, 50), $"{suspect}: {_reply}", HudTheme.Style(17, HudTheme.Paper, FontStyle.Italic, TextAnchor.MiddleLeft, true));
            GUI.matrix = Matrix4x4.identity;
        }
    }
}
