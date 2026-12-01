using Ecos.Combat;
using UnityEngine;

namespace Ecos.UI
{
    /// <summary>
    /// Aviso do Último Recurso: vermelho pulsando, quem precisa cair e a barra do tempo real.
    /// Fica em partial próprio para o HUD principal não engordar.
    /// </summary>
    public partial class PrototypeHud
    {
        [SerializeField] private LastStand lastStand;

        /// <summary>Liga o aviso ao componente do jogador (o gerador de cena faz isso).</summary>
        public void ConfigureLastStand(LastStand component) => lastStand = component;

        private void DrawLastStand()
        {
            if (lastStand == null || !lastStand.Down) return;

            float pulse = 0.55f + 0.45f * Mathf.Sin(Time.unscaledTime * 9f);
            HudTheme.VignetteOverlay(0.5f * pulse);

            float w = Mathf.Min(680f, HudTheme.W - 80f);
            var panel = new Rect((HudTheme.W - w) * 0.5f, HudTheme.H * 0.5f + 54f, w, 96f);
            HudTheme.Fill(panel, new Color(0.07f, 0.01f, 0.012f, 0.84f));
            HudTheme.Border(panel, new Color(HudTheme.Danger.r, HudTheme.Danger.g, HudTheme.Danger.b, 0.65f));
            HudTheme.AccentTick(panel, HudTheme.Danger);

            HudTheme.Text(new Rect(panel.x + 18f, panel.y + 8f, w - 36f, 18f), HudTheme.Spaced("ÚLTIMO RECURSO"),
                HudTheme.Style(12, HudTheme.Danger, FontStyle.Bold, TextAnchor.MiddleCenter));
            HudTheme.Text(new Rect(panel.x + 18f, panel.y + 26f, w - 36f, 26f),
                $"MATE {lastStand.TargetName.ToUpperInvariant()} PARA SOBREVIVER",
                HudTheme.Style(20, HudTheme.Paper, FontStyle.Bold, TextAnchor.MiddleCenter));
            HudTheme.Bar(new Rect(panel.x + 18f, panel.y + 60f, w - 36f, 10f), lastStand.Normalized, HudTheme.Danger);
            HudTheme.Text(new Rect(panel.x + 18f, panel.y + 72f, w - 36f, 16f),
                "mire e atire · um analgésico devolve parte da vida",
                HudTheme.Style(11, HudTheme.Dim, FontStyle.Normal, TextAnchor.MiddleCenter));
        }
    }
}
