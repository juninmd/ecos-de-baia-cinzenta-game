using System.Collections.Generic;
using Ecos.Audio;
using Ecos.Gameplay;
using Ecos.UI;
using UnityEngine;

namespace Ecos.Investigation
{
    /// <summary>
    /// Quadro de dedução (K): mostra as pistas do dossiê como cartões; clique em duas para ligar.
    /// Par certo vira conclusão (anotada no diário); par errado conta como erro.
    /// </summary>
    public class DeductionBoardScreen : MonoBehaviour
    {
        [System.Serializable]
        public class Link { public string id, clueA, clueB; [TextArea(2, 4)] public string conclusion; }

        [SerializeField] private Link[] links = new Link[0];

        private DeductionBoard _board;
        private bool _open;
        private string _first;
        private string _feedback;
        private float _feedbackAt;

        public DeductionBoard Board
        {
            get
            {
                if (_board != null) return _board;
                _board = new DeductionBoard();
                foreach (var l in links) _board.Add(l.id, l.clueA, l.clueB, l.conclusion);
                _board.Solved += d =>
                {
                    Journal.Instance?.Add("Dedução", d.Conclusion, unique: false);
                    Journal.Instance?.Objectives.Complete("deducao");
                };
                return _board;
            }
        }

        public void Configure(Link[] connections) { links = connections; _board = null; }

        private void Update()
        {
            if (!_open && GameplayInput.BoardPressed() && ModalPanel.TryOpen(this)) { _open = true; _first = null; return; }
            if (_open && (GameplayInput.BoardPressed() || GameplayInput.CancelPressed())) { _open = false; ModalPanel.Close(this); }
        }

        private void OnGUI()
        {
            if (!_open) return;
            HudTheme.BeginScaled();
            float w = 1100f, h = 720f;
            var r = new Rect((HudTheme.W - w) / 2f, (HudTheme.H - h) / 2f, w, h);
            HudTheme.Fill(r, new Color(0.23f, 0.17f, 0.12f, 0.96f)); // cortiça
            HudTheme.Border(r, HudTheme.Ink, 3f);
            HudTheme.Text(new Rect(r.x + 32, r.y + 18, w, 34), HudTheme.Spaced("QUADRO DE DEDUÇÃO"), HudTheme.Style(22, HudTheme.Accent, FontStyle.Bold));

            var clues = CaseFile.Instance != null ? CaseFile.Instance.Clues : (IReadOnlyList<ClueData>)new List<ClueData>();
            var ids = new HashSet<string>();
            foreach (var c in clues) ids.Add(c.id);
            HudTheme.Text(new Rect(r.x + 32, r.y + 54, w, 24),
                $"Deduções: {Board.SolvedCount}/{Board.All.Count} · possíveis agora: {Board.Available(ids)} · erros: {Board.WrongLinks}",
                HudTheme.Style(15, HudTheme.Paper));

            float cw = 240f, ch = 110f;
            for (int i = 0; i < clues.Count; i++)
            {
                var c = clues[i];
                var cr = new Rect(r.x + 32 + (i % 4) * (cw + 24), r.y + 100 + (i / 4) * (ch + 24), cw, ch);
                bool sel = _first == c.id;
                HudTheme.Fill(cr, sel ? new Color(0.98f, 0.92f, 0.7f) : new Color(0.92f, 0.9f, 0.82f));
                GUI.Label(new Rect(cr.x + 10, cr.y + 6, cw - 20, 24), c.title, HudTheme.Style(15, HudTheme.Ink, FontStyle.Bold));
                GUI.Label(new Rect(cr.x + 10, cr.y + 30, cw - 20, ch - 36), c.description, HudTheme.Style(11, HudTheme.Ink, FontStyle.Normal, TextAnchor.UpperLeft, true));
                if (GUI.Button(cr, GUIContent.none, GUIStyle.none)) Pick(c.id);
            }

            float y = r.yMax - 170f;
            foreach (var d in Board.All)
            {
                if (!Board.IsSolved(d.Id)) continue;
                HudTheme.Text(new Rect(r.x + 32, y, w - 64, 24), "✓ " + d.Conclusion, HudTheme.Style(14, HudTheme.Good));
                y += 24f;
            }
            if (_feedback != null && Time.unscaledTime - _feedbackAt < 3f)
                HudTheme.Text(new Rect(r.x + 32, r.yMax - 64, w - 64, 26), _feedback, HudTheme.Style(16, HudTheme.Accent, FontStyle.Bold));
            HudTheme.Text(new Rect(r.x + 32, r.yMax - 34, w, 24), "Clique em duas pistas para ligar · K ou Q fecha", HudTheme.Style(14, HudTheme.Dim));
            GUI.matrix = Matrix4x4.identity;
        }

        private void Pick(string id)
        {
            SfxBank.Ui();
            if (_first == null) { _first = id; return; }
            if (_first == id) { _first = null; return; }
            var d = Board.Link(_first, id);
            _feedback = d != null ? $"Faz sentido: {d.Conclusion}" : "Não se encaixa. O fio fica solto.";
            _feedbackAt = Time.unscaledTime;
            _first = null;
        }
    }
}
