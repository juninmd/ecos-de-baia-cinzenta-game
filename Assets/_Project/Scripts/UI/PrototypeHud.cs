using Ecos.Chapter;
using Ecos.Combat;
using Ecos.Core;
using Ecos.Investigation;
using UnityEngine;

namespace Ecos.UI
{
    /// <summary>
    /// HUD provisório desenhado com IMGUI: vida, Foco, alvo travado, barra do chefe,
    /// dossiê (Tab), pausa e tela de queda. Será trocado pela UI definitiva (UI Toolkit).
    /// </summary>
    public class PrototypeHud : MonoBehaviour
    {
        [SerializeField] private Health playerHealth;
        [SerializeField] private FocusAbility focus;
        [SerializeField] private LockOnTargeting lockOn;

        private bool _showCaseFile;
        private ClueData _toast;
        private float _toastUntil;

        /// <summary>Abre/fecha o dossiê (Tab). Público para o tour de prints.</summary>
        public bool ShowCaseFile { get => _showCaseFile; set => _showCaseFile = value; }
        private bool _showHelp = true;
        private GUIStyle _label, _big, _small;
        private Texture2D _white;

        public void Configure(Health health, FocusAbility focusAbility, LockOnTargeting lockOnTargeting)
        {
            playerHealth = health;
            focus = focusAbility;
            lockOn = lockOnTargeting;
        }

        private void Start()
        {
            if (CaseFile.Instance != null) CaseFile.Instance.ClueAdded += OnClue;
        }

        private void OnDestroy()
        {
            if (CaseFile.Instance != null) CaseFile.Instance.ClueAdded -= OnClue;
        }

        private void OnClue(ClueData clue)
        {
            _toast = clue;
            _toastUntil = Time.unscaledTime + 5f;
        }

        private void Update()
        {
            if (GameInput.CaseFilePressed()) _showCaseFile = !_showCaseFile;
            if (UnityEngine.InputSystem.Keyboard.current?.f1Key.wasPressedThisFrame ?? false) _showHelp = !_showHelp;
        }

        private void EnsureStyles()
        {
            if (_label != null) return;
            _white = Texture2D.whiteTexture;
            _label = new GUIStyle(GUI.skin.label) { fontSize = 16, normal = { textColor = new Color(0.9f, 0.9f, 0.85f) } };
            _big = new GUIStyle(_label) { fontSize = 40, alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            _small = new GUIStyle(_label) { fontSize = 13 };
        }

        private void OnGUI()
        {
            EnsureStyles();
            var state = GameManager.Instance != null ? GameManager.Instance.State : GameState.Exploring;
            if (state == GameState.Cutscene) return; // a cutscene desenha as próprias legendas
            if (state == GameState.ChapterEnd) { DrawChapterEnd(); return; }

            if (playerHealth != null)
                Bar(new Rect(20, 20, 260, 16), playerHealth.Pool.Normalized, new Color(0.75f, 0.15f, 0.15f), "Vida");
            if (focus != null)
                Bar(new Rect(20, 42, 260, 10), focus.Meter.Normalized, focus.Active ? new Color(0.4f, 0.9f, 1f) : new Color(0.25f, 0.55f, 0.7f), "Foco");

            DrawObjective();
            DrawToast();
            DrawTarget();
            DrawBoss();
            if (_showCaseFile) DrawCaseFile();
            if (_showHelp) DrawHelp();

            if (state == GameState.Paused) Overlay("PAUSA", "Esc / Start para voltar");
            if (state == GameState.Dead) Overlay("O GABO CAIU", "[R] / A para voltar ao último checkpoint");
            if (focus != null && focus.Active) GUI.Label(new Rect(Screen.width / 2f - 60, 20, 120, 24), "— FOCO —", _label);
        }

        private void DrawObjective()
        {
            var d = Cap01Director.Instance;
            if (d == null || string.IsNullOrEmpty(d.Objective)) return;
            Fill(new Rect(14, 62, 520, 30), new Color(0f, 0f, 0f, 0.45f));
            GUI.Label(new Rect(22, 66, 510, 24), "▸ " + d.Objective, _label);
        }

        private void DrawToast()
        {
            if (_toast == null || Time.unscaledTime > _toastUntil) return;
            float w = Mathf.Min(620, Screen.width - 80);
            var r = new Rect((Screen.width - w) / 2f, 70, w, 96);
            Fill(r, new Color(0.05f, 0.04f, 0.02f, 0.8f));
            Fill(new Rect(r.x, r.y, 4, r.height), new Color(0.95f, 0.75f, 0.35f));
            GUI.Label(new Rect(r.x + 16, r.y + 8, w - 24, 24), "NOVA PISTA · " + _toast.title, new GUIStyle(_label) { fontStyle = FontStyle.Bold, normal = { textColor = new Color(0.95f, 0.75f, 0.35f) } });
            GUI.Label(new Rect(r.x + 16, r.y + 34, w - 24, 60), _toast.description, new GUIStyle(_small) { wordWrap = true, fontSize = 14 });
        }

        private void DrawChapterEnd()
        {
            Fill(new Rect(0, 0, Screen.width, Screen.height), Color.black);
            GUI.Label(new Rect(0, Screen.height / 2f - 110, Screen.width, 60), "FIM DO CAPÍTULO 1", _big);
            GUI.Label(new Rect(0, Screen.height / 2f - 50, Screen.width, 30), "Olhos de Vidro", new GUIStyle(_label) { alignment = TextAnchor.MiddleCenter, fontSize = 22, fontStyle = FontStyle.Italic });
            int n = CaseFile.Instance != null ? CaseFile.Instance.Clues.Count : 0;
            GUI.Label(new Rect(0, Screen.height / 2f, Screen.width, 30), $"Pistas no dossiê: {n}", new GUIStyle(_label) { alignment = TextAnchor.MiddleCenter });
            GUI.Label(new Rect(0, Screen.height / 2f + 60, Screen.width, 30), "[R] jogar de novo   ·   [Esc] sair", new GUIStyle(_small) { alignment = TextAnchor.MiddleCenter, fontSize = 15 });
            GUI.Label(new Rect(0, Screen.height - 40, Screen.width, 24), "Ecos de Baía Cinzenta · POC", new GUIStyle(_small) { alignment = TextAnchor.MiddleCenter });
        }

        private void DrawTarget()
        {
            var t = lockOn != null ? lockOn.Current : null;
            if (t == null || Camera.main == null) return;
            Vector3 sp = Camera.main.WorldToScreenPoint(t.AimPoint + Vector3.up * 0.9f);
            if (sp.z < 0f) return;
            var r = new Rect(sp.x - 50, Screen.height - sp.y, 100, 8);
            Bar(r, t.Health.Pool.Normalized, t.IsTelegraphing ? new Color(1f, 0.85f, 0.2f) : new Color(0.8f, 0.8f, 0.8f), null);
            GUI.Label(new Rect(r.x, r.y - 22, 200, 20), t.DisplayName, _small);
        }

        private void DrawBoss()
        {
            foreach (var c in Combatant.All)
            {
                if (!c.IsBoss || !c.Alive) continue;
                if (playerHealth != null && Vector3.Distance(c.transform.position, playerHealth.transform.position) > 18f) continue;
                float w = Mathf.Min(600, Screen.width - 80);
                var r = new Rect((Screen.width - w) / 2f, Screen.height - 50, w, 14);
                Bar(r, c.Health.Pool.Normalized, new Color(0.6f, 0.1f, 0.25f), null);
                string extra = c.TryGetComponent(out BossBrain b) && b.WeaknessKnown ? "  (fraqueza conhecida)" : "";
                GUI.Label(new Rect(r.x, r.y - 24, w, 22), c.DisplayName + extra, _label);
                break;
            }
        }

        private void DrawCaseFile()
        {
            var r = new Rect(Screen.width - 400, 20, 380, 440);
            Fill(r, new Color(0f, 0f, 0f, 0.75f));
            GUILayout.BeginArea(new RectOffset(12, 12, 10, 10).Remove(r));
            GUILayout.Label("DOSSIÊ DO CASO", _label);
            var cf = CaseFile.Instance;
            if (cf == null || cf.Clues.Count == 0) GUILayout.Label("Nenhuma pista ainda. Examine a cena [E].", _small);
            else foreach (var clue in cf.Clues)
            {
                GUILayout.Label("• " + clue.title, _label);
                GUILayout.Label(clue.description, new GUIStyle(_small) { wordWrap = true });
            }
            GUILayout.EndArea();
        }

        private void DrawHelp()
        {
            const string help = "WASD andar · Shift correr · Mouse câmera · E examinar · Tab dossiê\n" +
                                "Clique esq. golpe · F forte · Clique dir. contra-ataque (aviso amarelo) · Q defender\n" +
                                "Espaço esquivar (aviso vermelho) · Botão do meio travar alvo · V Foco · Esc pausa · F1 esconder";
            GUI.Label(new Rect(20, Screen.height - 70, Screen.width - 40, 60), help, _small);
        }

        private void Overlay(string title, string subtitle)
        {
            Fill(new Rect(0, 0, Screen.width, Screen.height), new Color(0f, 0f, 0f, 0.6f));
            GUI.Label(new Rect(0, Screen.height / 2f - 60, Screen.width, 60), title, _big);
            GUI.Label(new Rect(0, Screen.height / 2f, Screen.width, 30), subtitle, new GUIStyle(_label) { alignment = TextAnchor.MiddleCenter });
        }

        private void Bar(Rect r, float value, Color color, string label)
        {
            Fill(r, new Color(0f, 0f, 0f, 0.6f));
            Fill(new Rect(r.x + 1, r.y + 1, (r.width - 2) * Mathf.Clamp01(value), r.height - 2), color);
            if (label != null) GUI.Label(new Rect(r.xMax + 8, r.y - 3, 80, 22), label, _small);
        }

        private void Fill(Rect r, Color c)
        {
            var old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, _white);
            GUI.color = old;
        }
    }
}
