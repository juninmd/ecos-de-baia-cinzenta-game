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
    /// Estética: sem caixas fixas na tela. Texto com sombra nos cantos, barras finas, e o que
    /// não importa agora some (munição só mirando, vida esmaece quando cheia e fora de luta).
    /// Coordenadas numa tela virtual de 1080 de altura (W × H), escalada para qualquer resolução.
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
        private float _hpGhost = 1f;      // rastro do dano na barra de vida
        private float _vitalsAlpha = 1f;  // vida/Foco esmaecem quando não importam
        private float _vitalsSeenAt;      // última vez que vida/Foco importaram
        private float _damagedAt = -10f;
        private float _letterbox;         // faixas de cinema no bullet time
        private float _hitFromAngle;
        private float _hitAt;

        private static float W => HudTheme.W;
        private static float H => HudTheme.H;
        private const float Margin = 48f;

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
            _helpUntil = _startedAt + 22f;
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
            _damagedAt = Time.unscaledTime;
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
            bool otherModalOpen = Ecos.Gameplay.ModalPanel.Open;
            bool canOpenCaseFile = !otherModalOpen && (GameManager.Instance == null
                || GameManager.Instance.State == GameState.Exploring
                || (_showCaseFile && GameManager.Instance.State == GameState.Investigating));
            if (GameInput.CaseFilePressed() && !talking && canOpenCaseFile)
            {
                _showCaseFile = !_showCaseFile;
                // O dossiê é tela cheia: com o mundo correndo, o jogador andava e levava tiro às cegas
                // por baixo dele (e ainda colhia pista escondida). Investigating congela e solta o cursor.
                GameManager.Instance?.SetState(_showCaseFile ? GameState.Investigating : GameState.Exploring);
            }
            // Morrer ou acabar o capítulo com o dossiê aberto não pode deixá-lo preso na volta.
            if (_showCaseFile && GameManager.Instance != null
                && GameManager.Instance.State is GameState.Dead or GameState.ChapterEnd or GameState.Cutscene)
                _showCaseFile = false;
            if (UnityEngine.InputSystem.Keyboard.current?.f1Key.wasPressedThisFrame ?? false)
            {
                _showHelp = !_showHelp;
                _helpUntil = Time.unscaledTime + 20f;
            }
            if (_showHelp && Time.unscaledTime > _helpUntil) _showHelp = false;
            // Cutscene não desenha o HUD: sem isto a legenda de controles e o aviso de pista
            // venciam escondidos (o intro dura 31,5 s e a legenda expirava em 22 s).
            if (GameManager.Instance != null && GameManager.Instance.State == GameState.Cutscene)
            {
                _helpUntil += Time.unscaledDeltaTime;
                _toastUntil += Time.unscaledDeltaTime;
            }

            _damageFlash = Mathf.MoveTowards(_damageFlash, 0f, Time.unscaledDeltaTime * 2.1f);
            UpdatePauseOptions();

            // Rastro do dano: espera um instante e desce devagar até a vida atual.
            float hp = playerHealth != null ? playerHealth.Pool.Normalized : 1f;
            if (hp >= _hpGhost) _hpGhost = hp;
            else if (Time.unscaledTime - _damagedAt > 0.45f)
                _hpGhost = Mathf.MoveTowards(_hpGhost, hp, Time.unscaledDeltaTime * 0.6f);

            // Vida esmaece quando está cheia, fora de luta e sem nada acontecendo há alguns segundos.
            bool matters = hp < 0.999f || (focus != null && focus.Active) || InCombat()
                           || (firstAid != null && (firstAid.Rules.Bleeding || firstAid.Rules.PendingHeal > 0f));
            if (matters) _vitalsSeenAt = Time.unscaledTime;
            float goal = matters || Time.unscaledTime - _vitalsSeenAt < 5f || Time.unscaledTime - _startedAt < 8f ? 1f : 0.35f;
            _vitalsAlpha = Mathf.MoveTowards(_vitalsAlpha, goal, Time.unscaledDeltaTime * 1.5f);

            _letterbox = Mathf.MoveTowards(_letterbox, focus != null && focus.Active ? 1f : 0f, Time.unscaledDeltaTime * 4f);
        }

        private bool InCombat()
        {
            if (playerHealth == null) return false;
            Vector3 p = playerHealth.transform.position;
            foreach (var c in Combatant.All)
                if (c.Alive && (c.transform.position - p).sqrMagnitude < 10f * 10f) return true;
            return false;
        }

        private void EnsureStyles()
        {
            if (_title != null) return;
            _title = HudTheme.Style(20, HudTheme.Paper, FontStyle.Bold);
            _body = HudTheme.Style(19, HudTheme.Paper);
            _small = HudTheme.Style(15, HudTheme.Dim);
            _tiny = HudTheme.Style(12, HudTheme.Dim, FontStyle.Bold);
            _big = HudTheme.Style(48, HudTheme.Paper, FontStyle.Bold, TextAnchor.MiddleCenter);
            _center = HudTheme.Style(18, HudTheme.Paper, FontStyle.Normal, TextAnchor.MiddleCenter);
            _right = HudTheme.Style(14, HudTheme.Dim, FontStyle.Normal, TextAnchor.MiddleRight);
            _numeric = HudTheme.Style(14, HudTheme.Paper, FontStyle.Bold, TextAnchor.MiddleRight);
        }

        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint) return;
            EnsureStyles();
            HudTheme.BeginScaled();
            DrawHud();
            GUI.matrix = Matrix4x4.identity; // outros OnGUI (legendas da cutscene) desenham em pixels reais
        }

        private void DrawHud()
        {
            var state = GameManager.Instance != null ? GameManager.Instance.State : GameState.Exploring;
            if (state == GameState.Cutscene) return;
            if (state == GameState.ChapterEnd) { DrawChapterEnd(); return; }
            if (state == GameState.Paused) { DrawPause(); return; }
            if (state == GameState.Dead) { DrawDeath(); return; }

            DrawDamageAndGrain();
            DrawLetterbox();
            DrawWaypoint(); // antes do resto: na borda da tela, os textos ficam por cima
            DrawObjective();
            if (state == GameState.Dialogue && DrawDialogue()) return; // conversa: o resto sai da frente
            DrawVitals();
            DrawChecklist();
            DrawSaveNotice();
            DrawInteraction();
            DrawCover();
            DrawGrenadeWarning();
            DrawGrenadePouch();
            DrawLockOn();
            DrawBoss();
            DrawToast();
            DrawCrosshair();
            DrawLastStand();
            DrawAmmo();
            DrawCombatPrompt();
            DrawHints();
            if (_showCaseFile) DrawCaseFile();
            else if (_showHelp) DrawHelp();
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

        /// <summary>Faixas pretas de cinema enquanto o bullet time está ligado.</summary>
        private void DrawLetterbox()
        {
            if (_letterbox <= 0.001f) return;
            float k = Mathf.SmoothStep(0f, 1f, _letterbox);
            float bar = H * 0.075f * k;
            HudTheme.Fill(new Rect(0f, 0f, W, bar), Color.black);
            HudTheme.Fill(new Rect(0f, H - bar, W, bar), Color.black);
            var old = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, k);
            GUI.Label(new Rect(0f, H - bar, W, bar), HudTheme.Spaced("BULLET TIME"),
                HudTheme.Style(14, HudTheme.Focus, FontStyle.Bold, TextAnchor.MiddleCenter));
            GUI.color = old;
        }

        /// <summary>Canto inferior esquerdo: vida, Foco e primeiros socorros, sem caixa.</summary>
        private void DrawVitals()
        {
            var old = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, _vitalsAlpha);

            float x = Margin, width = 340f;
            float bottom = H - Margin;
            // Sombra em degradê atrás do canto, para a leitura sobre luz forte.
            HudTheme.Fill(new Rect(0f, bottom - 120f, width + Margin * 2f, 120f + Margin), new Color(0f, 0f, 0f, 0.18f));

            float hp = playerHealth != null ? playerHealth.Pool.Normalized : 0f;
            float current = playerHealth != null ? playerHealth.Pool.Current : 0f;
            bool low = hp < 0.3f;
            float pulse = low ? Mathf.Round((0.7f + 0.3f * Mathf.Sin(Time.unscaledTime * 6f)) * 8f) / 8f : 1f;
            Color hpColor = low ? new Color(HudTheme.Danger.r, HudTheme.Danger.g, HudTheme.Danger.b, pulse) : HudTheme.Paper;

            // Primeiros socorros (linha de baixo).
            if (firstAid != null)
            {
                var rules = firstAid.Rules;
                float y = bottom - 22f;
                float cx = x;
                cx += HudTheme.KeyChip(cx, y, "C", HudTheme.Dim, 22f) + 8f;
                HudTheme.Text(new Rect(cx, y, 150f, 22f), $"ANALGÉSICO  <b>{rules.Painkillers}</b>", HudTheme.Style(14, HudTheme.Paper));
                cx += 150f;
                cx += HudTheme.KeyChip(cx, y, "B", HudTheme.Dim, 22f) + 8f;
                HudTheme.Text(new Rect(cx, y, 150f, 22f), $"CURATIVO  <b>{rules.Bandages}</b>", HudTheme.Style(14, HudTheme.Paper));
                bottom -= 40f;
            }

            // Foco (bullet time).
            float focusValue = focus != null ? focus.Meter.Normalized : 0f;
            bool focusOn = focus != null && focus.Active;
            HudTheme.Line(new Rect(x, bottom - 3f, width, 3f), focusValue,
                focusOn ? HudTheme.Focus : new Color(HudTheme.Focus.r, HudTheme.Focus.g, HudTheme.Focus.b, 0.6f));
            HudTheme.Text(new Rect(x, bottom - 22f, 200f, 16f), HudTheme.Spaced("TEMPO"), _tiny);
            HudTheme.Text(new Rect(x + width - 200f, bottom - 22f, 200f, 16f), "TAB", HudTheme.Style(11, HudTheme.Dim, FontStyle.Bold, TextAnchor.MiddleRight));
            bottom -= 34f;

            // Vida.
            HudTheme.Line(new Rect(x, bottom - 6f, width, 6f), hp, hpColor, _hpGhost);
            HudTheme.Text(new Rect(x, bottom - 30f, 200f, 20f), HudTheme.Spaced("VIDA"), HudTheme.Style(12, low ? HudTheme.Danger : HudTheme.Dim, FontStyle.Bold));
            HudTheme.Text(new Rect(x + width - 120f, bottom - 32f, 120f, 24f), playerHealth != null ? $"{current:0}" : "—",
                HudTheme.Style(20, hpColor, FontStyle.Bold, TextAnchor.MiddleRight));

            // Estado do corpo, acima da vida: vermelho sangra, verde cura.
            if (firstAid != null)
            {
                var rules = firstAid.Rules;
                var r = new Rect(x, bottom - 58f, width, 20f);
                if (rules.Bleeding)
                {
                    // Pulso quantizado: a cor entra na chave do cache de GUIStyle do HudTheme e um
                    // alfa contínuo criava um estilo novo por quadro, sem nunca ser descartado.
                    float p = Mathf.Round((0.6f + 0.4f * Mathf.Sin(Time.unscaledTime * 5f)) * 8f) / 8f;
                    HudTheme.Text(r, $"● SANGRANDO — B CURATIVO", HudTheme.Style(13, new Color(HudTheme.Danger.r, HudTheme.Danger.g, HudTheme.Danger.b, p), FontStyle.Bold));
                }
                else if (rules.PendingHeal > 0f)
                    HudTheme.Text(r, "● ANALGÉSICO AGINDO", HudTheme.Style(13, HudTheme.Good, FontStyle.Bold));
            }
            GUI.color = old;
            DrawAidNotice(x, bottom - 84f);
        }

        /// <summary>Canto superior esquerdo: capítulo e objetivo, como legenda de filme.</summary>
        private void DrawObjective()
        {
            var d = Cap01Director.Instance;
            if (d == null || string.IsNullOrEmpty(d.Objective)) return;

            float x = Margin, y = Margin - 8f;
            float width = Mathf.Min(620f, W * 0.42f);
            HudTheme.Text(new Rect(x, y, width, 16f), HudTheme.Spaced("CAPÍTULO 1 · OLHOS DE VIDRO"),
                HudTheme.Style(12, HudTheme.Accent, FontStyle.Bold));
            HudTheme.Fill(new Rect(x, y + 22f, 36f, 2f), HudTheme.Accent);
            HudTheme.Text(new Rect(x, y + 30f, width, 52f), d.Objective,
                HudTheme.Style(21, HudTheme.Paper, FontStyle.Normal, TextAnchor.UpperLeft, true));
        }

        private void DrawInteraction()
        {
            if (interactor == null || interactor.Current == null) return;
            if (GameManager.Instance != null && !GameManager.Instance.CanPlayerMove) return;

            string prompt = interactor.Current.Prompt;
            if (string.IsNullOrEmpty(prompt)) return;
            var style = HudTheme.Style(19, HudTheme.Paper);
            float textWidth = Mathf.Min(620f, style.CalcSize(new GUIContent(prompt)).x + 8f);
            float total = 34f + 12f + textWidth;
            float x = (W - total) * 0.5f, y = H * 0.68f;
            HudTheme.Fill(new Rect(x - 18f, y - 8f, total + 36f, 46f), new Color(0f, 0f, 0f, 0.35f));
            HudTheme.KeyChip(x, y, "E", HudTheme.Accent, 30f);
            HudTheme.Text(new Rect(x + 46f, y, textWidth, 30f), prompt, style);
        }

        private void DrawToast()
        {
            if (_showCaseFile) return;
            if (_toast == null || Time.unscaledTime > _toastUntil) return;
            float since = Time.unscaledTime - _toastAt;
            float inK = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(since / 0.25f));
            float outK = Mathf.Clamp01((_toastUntil - Time.unscaledTime) / 0.6f);
            float alpha = Mathf.Min(inK, outK);

            float w = Mathf.Min(760f, W - 120f);
            var panel = new Rect((W - w) * 0.5f, 120f + (1f - inK) * -18f, w, 128f);
            HudTheme.Fill(panel, new Color(HudTheme.Ink.r, HudTheme.Ink.g, HudTheme.Ink.b, 0.86f * alpha));
            HudTheme.Border(panel, new Color(HudTheme.Accent.r, HudTheme.Accent.g, HudTheme.Accent.b, 0.35f * alpha));
            HudTheme.AccentTick(panel, new Color(HudTheme.Accent.r, HudTheme.Accent.g, HudTheme.Accent.b, alpha));

            var old = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, alpha);
            GUI.Label(new Rect(panel.x + 22f, panel.y + 12f, w - 44f, 16f), HudTheme.Spaced("NOVA PISTA · [I] DOSSIÊ"), _tiny);
            GUI.Label(new Rect(panel.x + 22f, panel.y + 30f, w - 44f, 30f), _toast.title,
                HudTheme.Style(23, HudTheme.Accent, FontStyle.Bold));
            GUI.Label(new Rect(panel.x + 22f, panel.y + 64f, w - 44f, 56f), _toast.description,
                HudTheme.Style(16, HudTheme.Paper, FontStyle.Normal, TextAnchor.UpperLeft, true));
            GUI.color = old;

            float remain = Mathf.Clamp01((_toastUntil - Time.unscaledTime) / 6.5f);
            HudTheme.Fill(new Rect(panel.x + 22f, panel.yMax - 6f, (w - 44f) * remain, 2f),
                new Color(HudTheme.Accent.r, HudTheme.Accent.g, HudTheme.Accent.b, 0.5f * alpha));
        }

        /// <summary>Primeiros segundos (e F1): uma linha de teclas no rodapé, sem caixa.</summary>
        private void DrawHelp()
        {
            var keys = new (string key, string label)[]
            {
                ("WASD", "andar"), ("SHIFT", "toque esquiva · segure corre"), ("ESPAÇO", "pular"),
                ("DIR", "mirar · clique atira"), ("1-3", "armas"), ("TAB", "tempo"),
                ("E", "examinar"), ("ESC", "pausa e controles"),
            };
            var label = HudTheme.Style(14, HudTheme.Paper);
            float total = 0f;
            foreach (var (key, text) in keys)
                total += Mathf.Max(26f, HudTheme.Style(13, HudTheme.Dim, FontStyle.Bold, TextAnchor.MiddleCenter).CalcSize(new GUIContent(key)).x + 14f)
                         + 8f + label.CalcSize(new GUIContent(text)).x + 26f;
            float x = (W - total) * 0.5f, y = H - Margin - 26f;
            float alpha = Mathf.Clamp01((_helpUntil - Time.unscaledTime) / 1.5f);
            var old = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, alpha);
            foreach (var (key, text) in keys)
            {
                x += HudTheme.KeyChip(x, y, key, HudTheme.Dim) + 8f;
                float tw = label.CalcSize(new GUIContent(text)).x;
                HudTheme.Text(new Rect(x, y, tw + 4f, 26f), text, label);
                x += tw + 26f;
            }
            GUI.color = old;
        }
    }
}
