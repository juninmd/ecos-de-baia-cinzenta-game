using Ecos.Player;
using UnityEngine;

namespace Ecos.UI
{
    /// <summary>Aviso discreto de cobertura: some quando o Gabo levanta.</summary>
    public partial class PrototypeHud
    {
        [SerializeField] private PlayerCover cover;

        public void ConfigureCover(PlayerCover playerCover) => cover = playerCover;

        private void DrawCover()
        {
            if (cover == null || !cover.InCover) return;

            float w = Mathf.Min(560f, HudTheme.W - 80f);
            var panel = new Rect((HudTheme.W - w) * 0.5f, HudTheme.H - 300f, w, 30f);
            HudTheme.Fill(panel, new Color(HudTheme.Ink.r, HudTheme.Ink.g, HudTheme.Ink.b, 0.72f));
            HudTheme.Border(panel, new Color(HudTheme.Good.r, HudTheme.Good.g, HudTheme.Good.b, 0.35f));
            HudTheme.Text(new Rect(panel.x + 10f, panel.y + 4f, w - 20f, 22f),
                $"{HudTheme.Spaced("EM COBERTURA")}   A/D desliza · clique atira às cegas · X sai",
                HudTheme.Style(11, HudTheme.Good, FontStyle.Bold, TextAnchor.MiddleCenter));
        }
    }
}
