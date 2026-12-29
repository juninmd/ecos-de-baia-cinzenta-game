using Ecos.Audio;
using Ecos.Chapter;
using Ecos.Core;
using Ecos.Investigation;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Ecos.UI
{
    /// <summary>Telas cheias do HUD: dossiê, pausa, queda e fim de capítulo.</summary>
    public partial class PrototypeHud
    {
        private void DrawCaseFile()
        {
            HudTheme.Fill(new Rect(0f, 0f, W, H), new Color(0f, 0f, 0f, 0.58f));

            float w = Mathf.Min(980f, W - 100f);
            float h = Mathf.Min(680f, H - 100f);
            var panel = new Rect((W - w) * 0.5f, (H - h) * 0.5f, w, h);
            HudTheme.Panel(panel, 0.93f);
            HudTheme.AccentTick(panel, HudTheme.Accent);

            float headerX = panel.x + 26f;
            if (gaboPortrait != null)
            {
                var photo = new Rect(panel.x + 26f, panel.y + 16f, 54f, 70f);
                HudTheme.Fill(photo, HudTheme.Ink);
                GUI.DrawTexture(photo, gaboPortrait, ScaleMode.ScaleAndCrop);
                HudTheme.Border(photo, new Color(HudTheme.Accent.r, HudTheme.Accent.g, HudTheme.Accent.b, 0.65f), 1.5f);
                headerX = photo.xMax + 16f;
            }
            GUI.Label(new Rect(headerX, panel.y + 18f, 520f, 34f), "DOSSIÊ DO CASO",
                HudTheme.Style(24, HudTheme.Paper, FontStyle.Bold));
            GUI.Label(new Rect(headerX, panel.y + 50f, 560f, 18f),
                "OLHOS DE VIDRO · INSP. GABRIEL \"GABO\" MORETTI · DPBC", _tiny);
            GUI.Label(new Rect(panel.xMax - 220f, panel.y + 22f, 194f, 18f), "[I] FECHAR", _right);

            var cf = CaseFile.Instance;
            int total = cf != null ? cf.Clues.Count : 0;
            GUI.Label(new Rect(headerX, panel.y + 72f, 200f, 16f), $"PISTAS · {total:00}", _tiny);

            float y = panel.y + 104f;
            if (cf == null || total == 0)
            {
                GUI.Label(new Rect(panel.x + 26f, y, w - 52f, 24f),
                    "Nenhuma pista ainda. Examine a cena com [E].", _body);
            }
            else
            {
                for (int i = 0; i < total; i++)
                {
                    var clue = cf.Clues[i];
                    if (clue == null) continue;
                    if (y + 62f > panel.yMax - 96f)
                    {
                        GUI.Label(new Rect(panel.x + 26f, y, w - 52f, 18f), $"+ {total - i} pistas", _small);
                        break;
                    }
                    GUI.Label(new Rect(panel.x + 26f, y, 34f, 20f), $"{i + 1:00}",
                        HudTheme.Style(14, HudTheme.Accent, FontStyle.Bold));
                    GUI.Label(new Rect(panel.x + 66f, y, w - 92f, 20f), clue.title,
                        HudTheme.Style(15, HudTheme.Paper, FontStyle.Bold));
                    GUI.Label(new Rect(panel.x + 66f, y + 21f, w - 92f, 38f), clue.description,
                        HudTheme.Style(12, HudTheme.Dim, FontStyle.Normal, TextAnchor.UpperLeft, true));
                    HudTheme.Fill(new Rect(panel.x + 66f, y + 64f, w - 92f, 1f),
                        new Color(1f, 1f, 1f, 0.07f));
                    y += 72f;
                }
            }

            int required = Cap01Director.Instance != null ? Cap01Director.Instance.RequiredClueIds.Count : 0;
            int found = Cap01Director.Instance != null ? Cap01Director.Instance.CluesFound : 0;
            GUI.Label(new Rect(panel.x + 26f, panel.yMax - 67f, w - 52f, 18f),
                $"ESSENCIAIS PARA O CASO · {found}/{required}", HudTheme.Style(11, HudTheme.Accent, FontStyle.Bold));
            GUI.Label(new Rect(panel.x + 26f, panel.yMax - 44f, w - 52f, 18f),
                "Investigar bem é mais do que ler o dossiê: a pista das lentes enfraquece o Vigia.", _small);
        }

        private int _pauseRow;

        private const int PauseRows = 5;
        private float _restartArmedUntil;

        /// <summary>Opções na pausa: ↑/↓ escolhe, ←/→ ou Enter muda. Gamepad: direcional e A.</summary>
        private void UpdatePauseOptions()
        {
            if (GameManager.Instance == null || GameManager.Instance.State != GameState.Paused) return;
            var kb = Keyboard.current;
            var pad = Gamepad.current;
            bool up = (kb?.upArrowKey.wasPressedThisFrame ?? false) || (kb?.wKey.wasPressedThisFrame ?? false) || (pad?.dpad.up.wasPressedThisFrame ?? false);
            bool down = (kb?.downArrowKey.wasPressedThisFrame ?? false) || (kb?.sKey.wasPressedThisFrame ?? false) || (pad?.dpad.down.wasPressedThisFrame ?? false);
            bool left = (kb?.leftArrowKey.wasPressedThisFrame ?? false) || (kb?.aKey.wasPressedThisFrame ?? false) || (pad?.dpad.left.wasPressedThisFrame ?? false);
            bool right = (kb?.rightArrowKey.wasPressedThisFrame ?? false) || (kb?.dKey.wasPressedThisFrame ?? false) || (pad?.dpad.right.wasPressedThisFrame ?? false);
            bool confirm = (kb?.enterKey.wasPressedThisFrame ?? false) || (pad?.buttonSouth.wasPressedThisFrame ?? false);

            if (up) _pauseRow = (_pauseRow + PauseRows - 1) % PauseRows;
            if (down) _pauseRow = (_pauseRow + 1) % PauseRows;
            if (!left && !right && !confirm) return;
            int dir = left ? -1 : 1;
            switch (_pauseRow)
            {
                case 0:
                    GameSettings.Facing = GameSettings.Facing == FacingStyle.Camera ? FacingStyle.Movement : FacingStyle.Camera;
                    break;
                case 1:
                    GameSettings.Sensitivity = Mathf.Round((GameSettings.Sensitivity + 0.1f * dir) * 10f) / 10f;
                    break;
                case 2:
                    GameSettings.InvertY = !GameSettings.InvertY;
                    break;
                case 3:
                    GameSettings.MusicVolume = Mathf.Round((GameSettings.MusicVolume + 0.1f * dir) * 10f) / 10f;
                    break;
                case 4:
                    if (!confirm) return; // só Enter/A, e duas vezes: apaga o checkpoint
                    if (Time.unscaledTime < _restartArmedUntil && Cap01Director.Instance != null) Cap01Director.Instance.Restart();
                    else _restartArmedUntil = Time.unscaledTime + 4f;
                    break;
            }
            SfxBank.Ui();
        }

        private void DrawPause()
        {
            HudTheme.Fill(new Rect(0f, 0f, W, H), new Color(0f, 0f, 0f, 0.72f));
            HudTheme.GrainOverlay(0.03f);

            float x = Mathf.Max(Margin * 2f, W * 0.12f), y = H * 0.16f;
            HudTheme.Text(new Rect(x, y, 600f, 16f), HudTheme.Spaced("ECOS DE BAÍA CINZENTA"), HudTheme.Style(13, HudTheme.Accent, FontStyle.Bold));
            HudTheme.Text(new Rect(x, y + 22f, 600f, 70f), "PAUSA", HudTheme.Style(64, HudTheme.Paper, FontStyle.Bold));
            HudTheme.Text(new Rect(x, y + 92f, 600f, 24f), "A chuva espera. O caso, não.", HudTheme.Style(17, HudTheme.Dim, FontStyle.Italic));

            // Opções.
            float oy = y + 150f;
            HudTheme.Text(new Rect(x, oy, 400f, 16f), HudTheme.Spaced("OPÇÕES"), _tiny);
            HudTheme.Fill(new Rect(x, oy + 22f, 36f, 2f), HudTheme.Accent);
            oy += 36f;
            string facing = GameSettings.Facing == FacingStyle.Camera
                ? "Câmera — encara a mira, recua de costas (Max Payne)"
                : "Livre — vira para onde anda";
            Option(x, oy, 0, "Estilo de controle", facing);
            Option(x, oy + 40f, 1, "Sensibilidade da câmera", $"{GameSettings.Sensitivity:0.0}×");
            Option(x, oy + 80f, 2, "Inverter eixo vertical", GameSettings.InvertY ? "Sim" : "Não");
            Option(x, oy + 120f, 3, "Volume da música", $"{GameSettings.MusicVolume * 100f:0}%");
            Option(x, oy + 160f, 4, "Recomeçar o capítulo",
                Time.unscaledTime < _restartArmedUntil ? "Confirme de novo: o checkpoint será apagado" : "Confirmar (Enter / A)");
            HudTheme.Text(new Rect(x, oy + 204f, 600f, 18f), "↑ ↓ escolher    ← → mudar", HudTheme.Style(13, HudTheme.Dim));

            // Controles, em duas colunas à direita.
            float cx = Mathf.Max(x + 720f, W * 0.55f), cy = y + 150f;
            if (cx + 540f > W - Margin) { cx = x; cy = oy + 250f; }
            HudTheme.Text(new Rect(cx, cy, 400f, 16f), HudTheme.Spaced("CONTROLES"), _tiny);
            HudTheme.Fill(new Rect(cx, cy + 22f, 36f, 2f), HudTheme.Accent);
            var keys = new (string k, string v)[]
            {
                ("WASD", "Mover"), ("Shift", "Esquivar / correr"), ("Ctrl", "Agachar / deslizar"),
                ("Espaço", "Pular / escalar"), ("X / G", "Cobertura / granada"), ("E / I", "Examinar / dossiê"),
                ("T / Z", "Lanterna / detetive"), ("J / K", "Diário / dedução"),
                ("Tab", "Bullet time"), ("Botão dir.", "Mirar"), ("Clique esq.", "Atirar / golpe"),
                ("F / V / Q", "Forte / contra / def."), ("1-9 / H", "Armas / trocar"), ("M / R", "Modo tiro / recarr."),
                ("P / Y", "Skin / inspecionar"), ("C / B", "Analgésico / curat."),
            };
            var keyStyle = HudTheme.Style(14, HudTheme.Accent, FontStyle.Bold);
            var valStyle = HudTheme.Style(14, HudTheme.Paper);
            for (int i = 0; i < keys.Length; i++)
            {
                float colX = cx + (i / 8) * 280f;
                float rowY = cy + 36f + (i % 8) * 26f;
                HudTheme.Text(new Rect(colX, rowY, 118f, 22f), keys[i].k, keyStyle);
                HudTheme.Text(new Rect(colX + 120f, rowY, 158f, 22f), keys[i].v, valStyle);
            }
            HudTheme.Text(new Rect(cx, cy + 36f + 8f * 26f + 12f, 560f, 40f),
                "Contra-ataque no aviso amarelo. Esquiva no vermelho — o Vigia não perdoa.",
                HudTheme.Style(14, HudTheme.Dim, FontStyle.Italic, TextAnchor.UpperLeft, true));

            HudTheme.Text(new Rect(x, H - Margin * 2f, 600f, 24f), "[ESC] / START   RETOMAR",
                HudTheme.Style(16, HudTheme.Accent, FontStyle.Bold));
        }

        private void Option(float x, float y, int row, string label, string value)
        {
            bool selected = _pauseRow == row;
            if (selected) HudTheme.Fill(new Rect(x - 14f, y + 3f, 3f, 24f), HudTheme.Accent);
            HudTheme.Text(new Rect(x, y, 250f, 30f), label, HudTheme.Style(17, selected ? HudTheme.Paper : HudTheme.Dim, FontStyle.Bold));
            HudTheme.Text(new Rect(x + 250f, y, 420f, 30f), selected ? $"‹  {value}  ›" : value,
                HudTheme.Style(17, selected ? HudTheme.Accent : HudTheme.Paper));
        }

        private void DrawDeath()
        {
            HudTheme.Fill(new Rect(0f, 0f, W, H), new Color(0f, 0f, 0f, 0.72f));
            HudTheme.VignetteOverlay(0.55f);
            HudTheme.GrainOverlay(0.05f);

            GUI.Label(new Rect(0f, H * 0.5f - 96f, W, 56f), "O GABO CAIU",
                HudTheme.Style(46, HudTheme.Danger, FontStyle.Bold, TextAnchor.MiddleCenter));
            GUI.Label(new Rect(0f, H * 0.5f - 34f, W, 24f),
                "A chuva continua. O caso, também.", HudTheme.Style(16, HudTheme.Paper, FontStyle.Normal, TextAnchor.MiddleCenter));

            int clues = CaseFile.Instance != null ? CaseFile.Instance.Clues.Count : 0;
            GUI.Label(new Rect(0f, H * 0.5f + 8f, W, 20f),
                $"Pistas no dossiê: {clues}", HudTheme.Style(12, HudTheme.Dim, FontStyle.Normal, TextAnchor.MiddleCenter));

            var prompt = new Rect(W * 0.5f - 190f, H * 0.5f + 58f, 380f, 38f);
            HudTheme.Panel(prompt, 0.7f);
            GUI.Label(prompt, "[R] / A   VOLTAR AO CHECKPOINT",
                HudTheme.Style(12, HudTheme.Accent, FontStyle.Bold, TextAnchor.MiddleCenter));
        }

        private void DrawChapterEnd()
        {
            HudTheme.Fill(new Rect(0f, 0f, W, H), Color.black);
            HudTheme.VignetteOverlay(0.25f);
            HudTheme.GrainOverlay(0.04f);

            GUI.Label(new Rect(0f, H * 0.5f - 190f, W, 18f),
                "ECOS DE BAÍA CINZENTA", HudTheme.Style(12, HudTheme.Accent, FontStyle.Bold, TextAnchor.MiddleCenter));
            GUI.Label(new Rect(0f, H * 0.5f - 160f, W, 60f),
                "FIM DO CAPÍTULO 1", HudTheme.Style(40, HudTheme.Paper, FontStyle.Bold, TextAnchor.MiddleCenter));
            HudTheme.Fill(new Rect(W * 0.5f - 90f, H * 0.5f - 92f, 180f, 2f),
                new Color(HudTheme.Accent.r, HudTheme.Accent.g, HudTheme.Accent.b, 0.65f));
            GUI.Label(new Rect(0f, H * 0.5f - 82f, W, 30f),
                "OLHOS DE VIDRO", HudTheme.Style(18, HudTheme.Dim, FontStyle.Italic, TextAnchor.MiddleCenter));

            int clues = CaseFile.Instance != null ? CaseFile.Instance.Clues.Count : 0;
            string time = FormatTime(Time.unscaledTime - _startedAt);
            GUI.Label(new Rect(0f, H * 0.5f - 20f, W, 22f),
                $"PISTAS  {clues}     ·     TEMPO  {time}",
                HudTheme.Style(13, HudTheme.Paper, FontStyle.Bold, TextAnchor.MiddleCenter));

            GUI.Label(new Rect(0f, H * 0.5f + 52f, W, 24f),
                "[R] jogar de novo     ·     [ESC] sair",
                HudTheme.Style(14, HudTheme.Accent, FontStyle.Bold, TextAnchor.MiddleCenter));
            GUI.Label(new Rect(0f, H - 62f, W, 18f),
                "ECOS DE BAÍA CINZENTA · CAPÍTULO 1 · PROTÓTIPO",
                HudTheme.Style(10, new Color(0.45f, 0.47f, 0.5f), FontStyle.Normal, TextAnchor.MiddleCenter));
            GUI.Label(new Rect(0f, H - 42f, W, 18f),
                "arte CC0 · Poly Haven · ambientCG · Quaternius", HudTheme.Style(10, new Color(0.35f, 0.37f, 0.4f), FontStyle.Normal, TextAnchor.MiddleCenter));
        }

        private static string FormatTime(float seconds)
        {
            int total = Mathf.Max(0, Mathf.FloorToInt(seconds));
            return $"{total / 60:00}:{total % 60:00}";
        }
    }
}
