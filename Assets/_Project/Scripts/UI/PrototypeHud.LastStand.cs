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
        [SerializeField] private LastStand _lastStand;

        /// <summary>Liga o aviso ao componente do jogador (o gerador de cena faz isso).</summary>
        public void ConfigureLastStand(LastStand lastStand) => _lastStand = lastStand;

        private void DrawLastStand()
        {
            if (_lastStand == null || !_lastStand.Down) return;

            float pulse = 0.55f + 0.45f * Mathf.Sin(Time.unscaledTime * 9f);
            HudTheme.VignetteOverlay(0.5f * pulse);

            float w = Mathf.Min(640f, Screen.width - 80f);
            var panel = new Rect((Screen.width - w) * 0.5f, Screen.height * 0.5f + 54f, w, 96f);
            HudTheme.Fill(panel, new Color(0.07f, 0.01f, 0.012f, 0.84f));
            HudTheme.Border(panel, new Color(HudTheme.Danger.r, HudTheme.Danger.g, HudTheme.Danger.b, 0.65f));
            HudTheme.AccentTick(panel, HudTheme.Danger);

            GUI.Label(new Rect(panel.x + 18f, panel.y + 8f, w - 36f, 18f), "ÚLTIMO RECURSO",
                HudTheme.Style(12, HudTheme.Danger, FontStyle.Bold, TextAnchor.MiddleCenter));
            GUI.Label(new Rect(panel.x + 18f, panel.y + 26f, w - 36f, 26f),
                $"MATE {_lastStand.TargetName.ToUpperInvariant()} PARA SOBREVIVER",
                HudTheme.Style(19, HudTheme.Paper, FontStyle.Bold, TextAnchor.MiddleCenter));
            HudTheme.Bar(new Rect(panel.x + 18f, panel.y + 60f, w - 36f, 10f), _lastStand.Normalized, HudTheme.Danger);
            GUI.Label(new Rect(panel.x + 18f, panel.y + 72f, w - 36f, 16f),
                "mire e atire · um analgésico devolve parte da vida",
                HudTheme.Style(11, HudTheme.Dim, FontStyle.Normal, TextAnchor.MiddleCenter));
        }
    }
}
