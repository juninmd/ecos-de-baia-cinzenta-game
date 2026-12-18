using Ecos.Gameplay;
using Ecos.UI;
using UnityEngine;

namespace Ecos.Investigation
{
    /// <summary>
    /// Diário do detetive (J): objetivos do capítulo e anotações automáticas (pistas, bilhetes,
    /// deduções, confissões). Também guarda o <see cref="ObjectiveTracker"/> do capítulo.
    /// </summary>
    public class Journal : MonoBehaviour
    {
        public static Journal Instance { get; private set; }

        public JournalLog Log { get; } = new JournalLog();
        public ObjectiveTracker Objectives { get; } = new ObjectiveTracker();
        private bool _open;
        private Vector2 _scroll;
        public bool IsOpen => _open;

        private void Awake()
        {
            Instance = this;
            Objectives
                .Add("examinar_corpo", "Examinar o corpo na cena do crime")
                .Add("falar_silva", "Falar com o Oficial Silva")
                .Add("seguir_rastro", "Seguir o rastro até o beco")
                .Add("sobreviver_beco", "Sobreviver à emboscada")
                .Add("galpao", "Entrar no galpão")
                .Add("recortes", "Achar os recortes de jornal sobre o caso antigo", optional: true)
                .Add("deducao", "Fazer uma dedução no quadro (K)", optional: true)
                .Add("furtivo", "Passar por um capanga sem ser visto", optional: true);
            Objectives.Completed += o => Add("Objetivo concluído", o.Text, unique: false);
        }

        private void OnDestroy() { if (Instance == this) Instance = null; }

        private void Start()
        {
            if (CaseFile.Instance != null) CaseFile.Instance.ClueAdded += OnClue;
        }

        private void OnClue(ClueData c)
        {
            Add(c.title, c.description);
            if (c.id == "corpo_lentes") Objectives.Complete("examinar_corpo");
            if (c.id == "foto_parque") Objectives.Complete("falar_silva");
        }

        /// <summary>Anota no diário. Por padrão não repete o mesmo título.</summary>
        public void Add(string title, string body, bool unique = true)
        {
            string t = unique ? title : $"{title}: {body}";
            if (Log.Add(t, body, Time.time) && !_open)
                TutorialHints.Instance?.Once("diario", "Anotado no diário. Aperte J para ler.");
        }

        private void Update()
        {
            var gm = Ecos.Core.GameManager.Instance;
            if (!_open && GameplayInput.JournalPressed() && ModalPanel.TryOpen(this)) { _open = true; return; }
            if (_open && (GameplayInput.JournalPressed() || GameplayInput.CancelPressed())) { _open = false; ModalPanel.Close(this); }
            if (_open && gm != null && gm.State != Ecos.Core.GameState.Investigating)
            {
                _open = false;
                ModalPanel.Close(this); // não deixa o diário preso como dono do modal
            }
        }

        private void OnGUI()
        {
            if (!_open) return;
            HudTheme.BeginScaled();
            float w = 900f, h = 760f;
            var r = new Rect((HudTheme.W - w) / 2f, (HudTheme.H - h) / 2f, w, h);
            HudTheme.Panel(r, 0.9f);
            HudTheme.Text(new Rect(r.x + 32, r.y + 20, w, 34), HudTheme.Spaced("DIÁRIO"), HudTheme.Style(22, HudTheme.Accent, FontStyle.Bold));
            float y = r.y + 70;
            var cur = Objectives.Current;
            HudTheme.Text(new Rect(r.x + 32, y, w - 64, 28), cur != null ? $"▸ {cur.Text}" : "▸ Capítulo concluído", HudTheme.Style(18, HudTheme.Paper, FontStyle.Bold));
            y += 32;
            foreach (var o in Objectives.Optional)
            {
                HudTheme.Text(new Rect(r.x + 48, y, w - 96, 24), (o.Done ? "✓ " : "○ ") + o.Text, HudTheme.Style(15, o.Done ? HudTheme.Good : HudTheme.Dim));
                y += 24;
            }
            y += 12;
            var view = new Rect(r.x + 32, y, w - 64, r.yMax - y - 50);
            float contentH = Log.Entries.Count * 92f;
            _scroll = GUI.BeginScrollView(view, _scroll, new Rect(0, 0, view.width - 20, contentH));
            float ey = 0f;
            for (int i = Log.Entries.Count - 1; i >= 0; i--)
            {
                var e = Log.Entries[i];
                GUI.Label(new Rect(0, ey, view.width - 20, 24), e.Title, HudTheme.Style(16, HudTheme.Accent, FontStyle.Bold));
                GUI.Label(new Rect(0, ey + 24, view.width - 20, 64), e.Body, HudTheme.Style(14, HudTheme.Paper, FontStyle.Normal, TextAnchor.UpperLeft, true));
                ey += 92f;
            }
            GUI.EndScrollView();
            HudTheme.Text(new Rect(r.x + 32, r.yMax - 40, w, 26), "J ou Q fecha · K abre o quadro de dedução", HudTheme.Style(14, HudTheme.Dim));
            GUI.matrix = Matrix4x4.identity;
        }
    }
}
