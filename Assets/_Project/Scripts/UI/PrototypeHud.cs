using Ecos.Audio;
using Ecos.Chapter;
using Ecos.Combat;
using Ecos.Core;
using Ecos.Fx;
using Ecos.Investigation;
using Ecos.Save;
using UnityEngine;

namespace Ecos.UI
{
    /// <summary>
    /// HUD do capítulo: vida, Foco, objetivo, pistas, alvo travado, barra do chefe,
    /// dossiê, pausa e telas de queda/fim. Desenhado com IMGUI e uma paleta noir própria.
    /// </summary>
    public partial class PrototypeHud : MonoBehaviour
    {
        [SerializeField] private Health playerHealth;
        [SerializeField] private FocusAbility focus;
        [SerializeField] private LockOnTargeting lockOn;
        [SerializeField] private Interactor interactor;
        [SerializeField] private Arsenal weapons;

        private bool _showCaseFile;
        private bool _showHelp = true;
        private float _helpUntil;
        private ClueData _toast;
        private float _toastAt;
        private float _toastUntil;
        private float _damageFlash;
        private float _startedAt;
        private float _hitMarkerUntil;
        private float _hitFromAngle;
        private float _hitAt;

        private GUIStyle _title, _body, _small, _tiny, _big, _center, _right, _numeric;

        /// <summary>Abre/fecha o dossiê (I). Público para o tour de prints.</summary>
        public bool ShowCaseFile { get => _showCaseFile; set => _showCaseFile = value; }

        public void Configure(Health health, FocusAbility focusAbility, LockOnTargeting lockOnTargeting,
            Interactor interactorComponent, Arsenal arsenal)
        {
            playerHealth = health;
            focus = focusAbility;
            lockOn = lockOnTargeting;
            interactor = interactorComponent;
            weapons = arsenal;
        }

        private void Start()
        {
            _startedAt = Time.unscaledTime;
            _helpUntil = _startedAt + 24f;
            if (CaseFile.Instance != null) CaseFile.Instance.ClueAdded += OnClue;
            if (playerHealth != null) playerHealth.Damaged += OnPlayerDamaged;
            if (weapons != null) weapons.Shot += OnShot;
            if (firstAid != null) firstAid.Changed += OnFirstAid;
            if (CheckpointManager.Instance != null) CheckpointManager.Instance.Recorded += OnCheckpoint;
        }

        private void OnDestroy()
        {
            if (CaseFile.Instance != null) CaseFile.Instance.ClueAdded -= OnClue;
            if (playerHealth != null) playerHealth.Damaged -= OnPlayerDamaged;
            if (weapons != null) weapons.Shot -= OnShot;
            if (firstAid != null) firstAid.Changed -= OnFirstAid;
            if (CheckpointManager.Instance != null) CheckpointManager.Instance.Recorded -= OnCheckpoint;
        }

        private void OnClue(ClueData clue)
        {
            _toast = clue;
            _toastAt = Time.unscaledTime;
            _toastUntil = _toastAt + 6.5f;
            SfxBank.Ui();
        }

        private void OnPlayerDamaged(DamageInfo info, float dealt)
        {
            _damageFlash = Mathf.Clamp01(0.45f + dealt / 30f);
            CameraShake.Shake(0.045f + Mathf.Clamp01(dealt / 40f) * 0.07f, 0.18f);
            SfxBank.HitTaken();

            if (info.Source == null || playerHealth == null) return;
            Vector3 to = info.Source.transform.position - playerHealth.transform.position;
            Transform view = Camera.main != null ? Camera.main.transform : playerHealth.transform;
            _hitFromAngle = DamageDirection.ScreenAngle(view.forward, to);
            _hitAt = Time.unscaledTime;
        }

        private void Update()
        {
            bool talking = GameManager.Instance != null && GameManager.Instance.State == GameState.Dialogue;
            if (GameInput.CaseFilePressed() && !talking) _showCaseFile = !_showCaseFile;
            if (UnityEngine.InputSystem.Keyboard.current?.f1Key.wasPressedThisFrame ?? false)
            {
                _showHelp = !_showHelp;
                _helpUntil = Time.unscaledTime + 20f;
            }
            if (_showHelp && Time.unscaledTime > _helpUntil) _showHelp = false;

            _damageFlash = Mathf.MoveTowards(_damageFlash, 0f, Time.unscaledDeltaTime * 2.1f);
        }

        private void EnsureStyles()
        {
            if (_title != null) return;
            _title = HudTheme.Style(15, HudTheme.Paper, FontStyle.Bold);
            _body = HudTheme.Style(14, HudTheme.Paper);
            _small = HudTheme.Style(12, HudTheme.Dim);
            _tiny = HudTheme.Style(10, HudTheme.Dim, FontStyle.Bold);
            _big = HudTheme.Style(38, HudTheme.Paper, FontStyle.Bold, TextAnchor.MiddleCenter);
            _center = HudTheme.Style(14, HudTheme.Paper, FontStyle.Normal, TextAnchor.MiddleCenter);
            _right = HudTheme.Style(12, HudTheme.Dim, FontStyle.Normal, TextAnchor.MiddleRight);
            _numeric = HudTheme.Style(12, HudTheme.Paper, FontStyle.Bold, TextAnchor.MiddleRight);
        }

        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint) return;
            EnsureStyles();

            var state = GameManager.Instance != null ? GameManager.Instance.State : GameState.Exploring;
            if (state == GameState.Cutscene) return;
            if (state == GameState.ChapterEnd) { DrawChapterEnd(); return; }
            if (state == GameState.Paused) { DrawPause(); return; }
            if (state == GameState.Dead) { DrawDeath(); return; }

            DrawDamageAndGrain();
            DrawWaypoint(); // antes dos painéis: na borda da tela, eles ficam por cima
            DrawStatus();
            DrawObjective();
            if (state == GameState.Dialogue && DrawDialogue()) return; // conversa: o resto sai da frente
            DrawDossierHint();
            DrawChecklist();
            DrawSaveNotice();
            DrawInteraction();
            DrawLockOn();
            DrawBoss();
            DrawToast();
            DrawCrosshair();
            DrawLastStand();
            DrawAmmo();
            DrawFirstAid();
            DrawCombatPrompt();
            DrawHints();
            if (focus != null && focus.Active) DrawFocusBadge();
            if (_showCaseFile) DrawCaseFile();
            if (_showHelp) DrawHelp();
        }

        private void DrawDamageAndGrain()
        {
            float low = 0f;
            if (playerHealth != null && !playerHealth.IsDead)
            {
                float n = playerHealth.Pool.Normalized;
                if (n < 0.32f)
                {
                    float pulse = 0.55f + 0.45f * Mathf.Sin(Time.unscaledTime * 3.6f);
                    low = (1f - n / 0.32f) * 0.32f * pulse;
                }
            }
            HudTheme.VignetteOverlay(_damageFlash * 0.55f + low);
            HudTheme.GrainOverlay(0.04f);
        }

        private void DrawStatus()
        {
            var panel = new Rect(22f, 22f, 332f, 96f);
            HudTheme.Panel(panel, 0.8f);
            HudTheme.AccentTick(panel, HudTheme.Accent);

            GUI.Label(new Rect(panel.x + 16f, panel.y + 9f, 220f, 20f), "GABO MORETTI", _title);
            GUI.Label(new Rect(panel.x + 16f, panel.y + 28f, 260f, 16f), "DIVISÃO DE CASOS ESQUECIDOS · 04-117", _tiny);

            float hp = playerHealth != null ? playerHealth.Pool.Normalized : 0f;
            float current = playerHealth != null ? playerHealth.Pool.Current : 0f;
            float max = playerHealth != null ? playerHealth.Pool.Max : 0f;
            var hpBar = new Rect(panel.x + 16f, panel.y + 48f, 292f, 14f);
            HudTheme.Bar(hpBar, hp, hp < 0.3f ? HudTheme.Danger : new Color(0.72f, 0.2f, 0.22f), 5);
            GUI.Label(new Rect(hpBar.x, hpBar.y + 15f, 120f, 14f), "VIDA", _tiny);
            GUI.Label(new Rect(hpBar.xMax - 120f, hpBar.y - 15f, 120f, 14f),
                playerHealth != null ? $"{current:0} / {max:0}" : "—", _numeric);

            float focusValue = focus != null ? focus.Meter.Normalized : 0f;
            var focusBar = new Rect(panel.x + 16f, panel.y + 76f, 292f, 7f);
            HudTheme.Bar(focusBar, focusValue, focus != null && focus.Active ? HudTheme.Focus : new Color(0.24f, 0.52f, 0.63f), 0);
            GUI.Label(new Rect(focusBar.xMax - 120f, focusBar.y + 7f, 120f, 12f), "TAB · TEMPO", _tiny);
        }

        private void DrawObjective()
        {
            var d = Cap01Director.Instance;
            if (d == null || string.IsNullOrEmpty(d.Objective)) return;

            float width = Mathf.Max(320f, Mathf.Min(720f, Screen.width - 720f));
            float x = (Screen.width - width) * 0.5f;
            var panel = new Rect(x, 22f, width, 46f);
            HudTheme.Panel(panel, 0.7f);
            HudTheme.AccentTick(panel, HudTheme.Accent);

            var chip = new Rect(panel.x + 10f, panel.y + 11f, 62f, 24f);
            HudTheme.Fill(chip, new Color(HudTheme.Accent.r, HudTheme.Accent.g, HudTheme.Accent.b, 0.16f));
            HudTheme.Border(chip, new Color(HudTheme.Accent.r, HudTheme.Accent.g, HudTheme.Accent.b, 0.5f));
            GUI.Label(chip, "CAP. 1", HudTheme.Style(10, HudTheme.Accent, FontStyle.Bold, TextAnchor.MiddleCenter));

            GUI.Label(new Rect(panel.x + 84f, panel.y + 7f, width - 96f, 16f), "OLHOS DE VIDRO", _tiny);
            GUI.Label(new Rect(panel.x + 84f, panel.y + 21f, width - 96f, 20f), d.Objective, _body);
        }

        private void DrawDossierHint()
        {
            var panel = new Rect(Screen.width - 430f, 68f, 408f, 46f);
            HudTheme.Panel(panel, 0.55f);
            GUI.Label(new Rect(panel.x + 8f, panel.y + 5f, 392f, 16f), "I · DOSSIÊ", _right);
            GUI.Label(new Rect(panel.x + 8f, panel.y + 23f, 392f, 16f),
                "TAB · BULLET TIME      F1 · CONTROLES", _right);
        }

        private void DrawInteraction()
        {
            if (interactor == null || interactor.Current == null) return;
            if (GameManager.Instance != null && !GameManager.Instance.CanPlayerMove) return;

            string prompt = interactor.Current.Prompt;
            if (string.IsNullOrEmpty(prompt)) return;
            var style = HudTheme.Style(15, HudTheme.Paper);
            float textWidth = Mathf.Min(560f, style.CalcSize(new GUIContent(prompt)).x + 20f);
            var panel = new Rect((Screen.width - textWidth - 56f) * 0.5f, Screen.height - 176f, textWidth + 56f, 42f);
            HudTheme.Panel(panel, 0.78f);
            var key = new Rect(panel.x + 8f, panel.y + 8f, 26f, 26f);
            HudTheme.Fill(key, new Color(HudTheme.Accent.r, HudTheme.Accent.g, HudTheme.Accent.b, 0.9f));
            GUI.Label(key, "E", HudTheme.Style(13, HudTheme.Ink, FontStyle.Bold, TextAnchor.MiddleCenter));
            GUI.Label(new Rect(panel.x + 44f, panel.y + 8f, textWidth, 26f), prompt, style);
        }

        private void DrawToast()
        {
            if (_showCaseFile) return;
            if (_toast == null || Time.unscaledTime > _toastUntil) return;
            float since = Time.unscaledTime - _toastAt;
            float inK = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(since / 0.25f));
            float outK = Mathf.Clamp01((_toastUntil - Time.unscaledTime) / 0.6f);
            float alpha = Mathf.Min(inK, outK);

            float w = Mathf.Min(680f, Screen.width - 80f);
            var panel = new Rect((Screen.width - w) * 0.5f, 92f + (1f - inK) * -18f, w, 106f);
            HudTheme.Fill(panel, new Color(HudTheme.Ink.r, HudTheme.Ink.g, HudTheme.Ink.b, 0.86f * alpha));
            HudTheme.Border(panel, new Color(HudTheme.Accent.r, HudTheme.Accent.g, HudTheme.Accent.b, 0.35f * alpha));
            HudTheme.AccentTick(panel, new Color(HudTheme.Accent.r, HudTheme.Accent.g, HudTheme.Accent.b, alpha));

            var old = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, alpha);
            GUI.Label(new Rect(panel.x + 18f, panel.y + 10f, w - 36f, 16f), "NOVA PISTA", _tiny);
            GUI.Label(new Rect(panel.x + 18f, panel.y + 26f, w - 36f, 24f), _toast.title,
                HudTheme.Style(18, HudTheme.Accent, FontStyle.Bold));
            GUI.Label(new Rect(panel.x + 18f, panel.y + 52f, w - 36f, 44f), _toast.description,
                HudTheme.Style(13, HudTheme.Paper, FontStyle.Normal, TextAnchor.UpperLeft, true));
            GUI.color = old;

            float remain = Mathf.Clamp01((_toastUntil - Time.unscaledTime) / 6.5f);
            HudTheme.Fill(new Rect(panel.x + 18f, panel.yMax - 6f, (w - 36f) * remain, 2f),
                new Color(HudTheme.Accent.r, HudTheme.Accent.g, HudTheme.Accent.b, 0.5f * alpha));
        }

        private void DrawFocusBadge()
        {
            var r = new Rect(Screen.width * 0.5f - 118f, 82f, 236f, 24f);
            HudTheme.Fill(r, new Color(0.02f, 0.06f, 0.09f, 0.55f));
            HudTheme.Border(r, new Color(HudTheme.Focus.r, HudTheme.Focus.g, HudTheme.Focus.b, 0.35f));
            GUI.Label(r, "◄  B U L L E T   T I M E  ►", HudTheme.Style(12, HudTheme.Focus, FontStyle.Bold, TextAnchor.MiddleCenter));
        }

        private void DrawHelp()
        {
            var panel = new Rect(22f, Screen.height - 134f, 640f, 112f);
            HudTheme.Panel(panel, 0.6f);
            GUI.Label(new Rect(panel.x + 14f, panel.y + 8f, 400f, 16f), "CONTROLES", _tiny);
            GUI.Label(new Rect(panel.x + 470f, panel.y + 8f, 156f, 16f), "F1 ESCONDE", _right);
            const string help =
                "WASD andar · Ctrl correr · Espaço pular · Shift esquivar (mirando: shootdodge)\n" +
                "Botão dir. mirar · clique atirar · 1/2/3 trocar de arma · R recarregar · Tab bullet time\n" +
                "Clique esq. golpe · F forte · V contra-ataque · Q defender · E examinar · I dossiê\n" +
                "C analgésico (cura aos poucos) · B curativo (estanca o sangramento)";
            GUI.Label(new Rect(panel.x + 14f, panel.y + 26f, 610f, 76f),
                help, HudTheme.Style(12, HudTheme.Paper, FontStyle.Normal, TextAnchor.UpperLeft, true));
        }
    }
}
