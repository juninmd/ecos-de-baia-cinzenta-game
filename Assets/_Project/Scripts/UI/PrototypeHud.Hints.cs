using Ecos.UI;
using UnityEngine;

namespace Ecos.UI
{
    /// <summary>Dica de uma vez só: uma linha no rodapé, entra e sai sozinha.</summary>
    public partial class PrototypeHud
    {
        private void DrawHints()
        {
            var hints = TutorialHints.Instance;
            if (hints == null || !hints.Showing) return;

            float alpha = hints.Alpha;
            if (alpha <= 0.001f) return;

            var style = HudTheme.Style(14, HudTheme.Paper, FontStyle.Bold, TextAnchor.MiddleCenter);
            float w = Mathf.Min(780f, Screen.width - 80f);
            var panel = new Rect((Screen.width - w) * 0.5f, Screen.height - 246f, w, 40f);
            HudTheme.Fill(panel, new Color(0.02f, 0.03f, 0.04f, 0.74f * alpha));
            HudTheme.Border(panel, new Color(HudTheme.Accent.r, HudTheme.Accent.g, HudTheme.Accent.b, 0.32f * alpha));
            HudTheme.Fill(new Rect(panel.x, panel.y, 3f, panel.height),
                new Color(HudTheme.Accent.r, HudTheme.Accent.g, HudTheme.Accent.b, 0.9f * alpha));

            var old = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, alpha);
            GUI.Label(new Rect(panel.x + 14f, panel.y + 8f, w - 28f, 24f), hints.Current, style);
            GUI.color = old;
        }
    }
}
