using Ecos.Chapter;
using Ecos.Core;
using Ecos.Investigation;
using UnityEngine;

namespace Ecos.UI
{
    /// <summary>Telas cheias do HUD: dossiê, pausa, queda e fim de capítulo.</summary>
    public partial class PrototypeHud
    {
        private void DrawCaseFile()
        {
            HudTheme.Fill(new Rect(0f, 0f, Screen.width, Screen.height), new Color(0f, 0f, 0f, 0.58f));

            float w = Mathf.Min(880f, Screen.width - 100f);
            float h = Mathf.Min(590f, Screen.height - 100f);
            var panel = new Rect((Screen.width - w) * 0.5f, (Screen.height - h) * 0.5f, w, h);
            HudTheme.Panel(panel, 0.93f);
            HudTheme.AccentTick(panel, HudTheme.Accent);

            GUI.Label(new Rect(panel.x + 26f, panel.y + 18f, 500f, 34f), "DOSSIÊ DO CASO",
                HudTheme.Style(24, HudTheme.Paper, FontStyle.Bold));
            GUI.Label(new Rect(panel.x + 26f, panel.y + 50f, 520f, 18f), "OLHOS DE VIDRO · PARTIDA 04-117",
                _tiny);
            GUI.Label(new Rect(panel.xMax - 220f, panel.y + 22f, 194f, 18f), "[I] FECHAR", _right);

            var cf = CaseFile.Instance;
            int total = cf != null ? cf.Clues.Count : 0;
            GUI.Label(new Rect(panel.x + 26f, panel.y + 74f, 200f, 16f), $"PISTAS · {total:00}", _tiny);

            float y = panel.y + 100f;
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

        private void DrawPause()
        {
            HudTheme.Fill(new Rect(0f, 0f, Screen.width, Screen.height), new Color(0f, 0f, 0f, 0.68f));
            HudTheme.GrainOverlay(0.03f);

            float w = Mathf.Min(660f, Screen.width - 80f);
            float h = Mathf.Min(440f, Screen.height - 80f);
            var panel = new Rect((Screen.width - w) * 0.5f, (Screen.height - h) * 0.5f, w, h);
            HudTheme.Panel(panel, 0.92f);
            HudTheme.AccentTick(panel, HudTheme.Accent);

            GUI.Label(new Rect(panel.x + 28f, panel.y + 22f, 400f, 44f), "PAUSA",
                HudTheme.Style(34, HudTheme.Paper, FontStyle.Bold));
            GUI.Label(new Rect(panel.x + 28f, panel.y + 64f, 520f, 18f),
                "A chuva espera. O caso, não.", _small);

            const string left =
                "WASD\nCtrl\nShift\nEspaço\nMouse\nE\nI\nCaps";
            const string right =
                "Mover\nCorrer\nEsquivar\nPular\nCâmera\nExaminar\nDossiê\nBullet time";
            GUI.Label(new Rect(panel.x + 32f, panel.y + 104f, 90f, 190f),
                left, HudTheme.Style(12, HudTheme.Accent, FontStyle.Bold));
            GUI.Label(new Rect(panel.x + 124f, panel.y + 104f, 200f, 190f),
                right, HudTheme.Style(12, HudTheme.Paper));

            const string left2 =
                "Botão dir.\nClique esq.\nR\nF\nV\nQ\nC\nB";
            const string right2 =
                "Mirar\nAtirar / golpe\nRecarregar\nGolpe forte\nContra-ataque\nDefender\nAnalgésico\nCurativo";
            GUI.Label(new Rect(panel.x + 350f, panel.y + 104f, 100f, 190f),
                left2, HudTheme.Style(12, HudTheme.Accent, FontStyle.Bold));
            GUI.Label(new Rect(panel.x + 452f, panel.y + 104f, 180f, 190f),
                right2, HudTheme.Style(12, HudTheme.Paper));

            GUI.Label(new Rect(panel.x + 32f, panel.y + 268f, w - 64f, 44f),
                "Contra-ataque no aviso amarelo. Esquiva no aviso vermelho — o Vigia não perdoa.",
                HudTheme.Style(12, HudTheme.Dim, FontStyle.Normal, TextAnchor.UpperLeft, true));

            HudTheme.Fill(new Rect(panel.x + 32f, panel.yMax - 62f, w - 64f, 1f), new Color(1f, 1f, 1f, 0.1f));
            GUI.Label(new Rect(panel.x + 32f, panel.yMax - 46f, w - 64f, 20f),
                "[ESC] / START  RETOMAR", HudTheme.Style(13, HudTheme.Accent, FontStyle.Bold));
        }

        private void DrawDeath()
        {
            HudTheme.Fill(new Rect(0f, 0f, Screen.width, Screen.height), new Color(0f, 0f, 0f, 0.72f));
            HudTheme.VignetteOverlay(0.55f);
            HudTheme.GrainOverlay(0.05f);

            GUI.Label(new Rect(0f, Screen.height * 0.5f - 96f, Screen.width, 56f), "O GABO CAIU",
                HudTheme.Style(46, HudTheme.Danger, FontStyle.Bold, TextAnchor.MiddleCenter));
            GUI.Label(new Rect(0f, Screen.height * 0.5f - 34f, Screen.width, 24f),
                "A chuva continua. O caso, também.", HudTheme.Style(16, HudTheme.Paper, FontStyle.Normal, TextAnchor.MiddleCenter));

            int clues = CaseFile.Instance != null ? CaseFile.Instance.Clues.Count : 0;
            GUI.Label(new Rect(0f, Screen.height * 0.5f + 8f, Screen.width, 20f),
                $"Pistas no dossiê: {clues}", HudTheme.Style(12, HudTheme.Dim, FontStyle.Normal, TextAnchor.MiddleCenter));

            var prompt = new Rect(Screen.width * 0.5f - 190f, Screen.height * 0.5f + 58f, 380f, 38f);
            HudTheme.Panel(prompt, 0.7f);
            GUI.Label(prompt, "[R] / A   VOLTAR AO CHECKPOINT",
                HudTheme.Style(12, HudTheme.Accent, FontStyle.Bold, TextAnchor.MiddleCenter));
        }

        private void DrawChapterEnd()
        {
            HudTheme.Fill(new Rect(0f, 0f, Screen.width, Screen.height), Color.black);
            HudTheme.VignetteOverlay(0.25f);
            HudTheme.GrainOverlay(0.04f);

            GUI.Label(new Rect(0f, Screen.height * 0.5f - 190f, Screen.width, 18f),
                "ECOS DE BAÍA CINZENTA", HudTheme.Style(12, HudTheme.Accent, FontStyle.Bold, TextAnchor.MiddleCenter));
            GUI.Label(new Rect(0f, Screen.height * 0.5f - 160f, Screen.width, 60f),
                "FIM DO CAPÍTULO 1", HudTheme.Style(40, HudTheme.Paper, FontStyle.Bold, TextAnchor.MiddleCenter));
            HudTheme.Fill(new Rect(Screen.width * 0.5f - 90f, Screen.height * 0.5f - 92f, 180f, 2f),
                new Color(HudTheme.Accent.r, HudTheme.Accent.g, HudTheme.Accent.b, 0.65f));
            GUI.Label(new Rect(0f, Screen.height * 0.5f - 82f, Screen.width, 30f),
                "OLHOS DE VIDRO", HudTheme.Style(18, HudTheme.Dim, FontStyle.Italic, TextAnchor.MiddleCenter));

            int clues = CaseFile.Instance != null ? CaseFile.Instance.Clues.Count : 0;
            string time = FormatTime(Time.unscaledTime - _startedAt);
            GUI.Label(new Rect(0f, Screen.height * 0.5f - 20f, Screen.width, 22f),
                $"PISTAS  {clues}     ·     TEMPO  {time}",
                HudTheme.Style(13, HudTheme.Paper, FontStyle.Bold, TextAnchor.MiddleCenter));

            GUI.Label(new Rect(0f, Screen.height * 0.5f + 52f, Screen.width, 24f),
                "[R] jogar de novo     ·     [ESC] sair",
                HudTheme.Style(14, HudTheme.Accent, FontStyle.Bold, TextAnchor.MiddleCenter));
            GUI.Label(new Rect(0f, Screen.height - 62f, Screen.width, 18f),
                "ECOS DE BAÍA CINZENTA · CAPÍTULO 1 · PROTÓTIPO",
                HudTheme.Style(10, new Color(0.45f, 0.47f, 0.5f), FontStyle.Normal, TextAnchor.MiddleCenter));
            GUI.Label(new Rect(0f, Screen.height - 42f, Screen.width, 18f),
                "arte CC0 · Poly Haven · ambientCG · Quaternius", HudTheme.Style(10, new Color(0.35f, 0.37f, 0.4f), FontStyle.Normal, TextAnchor.MiddleCenter));
        }

        private static string FormatTime(float seconds)
        {
            int total = Mathf.Max(0, Mathf.FloorToInt(seconds));
            return $"{total / 60:00}:{total % 60:00}";
        }
    }
}
