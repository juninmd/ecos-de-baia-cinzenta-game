using Ecos.Combat;
using Ecos.Player;
using UnityEngine;

namespace Ecos.UI
{
    /// <summary>
    /// Aviso de granada: seta na direção, contagem do pavio e "SAIA" quando ela cai no colo.
    /// É a leitura que transforma "levou dano do nada" em "eu devia ter saído".
    /// </summary>
    public partial class PrototypeHud
    {
        [SerializeField] private GrenadeThrower thrower;

        public void ConfigureGrenades(GrenadeThrower throwerComponent) => thrower = throwerComponent;

        /// <summary>Bolso de granadas do Gabo, logo acima da munição.</summary>
        private void DrawGrenadePouch()
        {
            if (thrower == null) return;

            float right = HudTheme.W - Margin;
            var panel = new Rect(right - 200f, HudTheme.H - Margin - 148f, 200f, 28f);
            bool ready = thrower.CanThrow;
            var color = ready ? HudTheme.Accent : HudTheme.Dim;
            HudTheme.Fill(panel, new Color(0f, 0f, 0f, 0.28f));
            HudTheme.Text(new Rect(panel.x + 8f, panel.y + 3f, 120f, 22f),
                $"G · GRANADA  <b>{thrower.Grenades}</b>", HudTheme.Style(13, color, FontStyle.Bold));
            HudTheme.KeyChip(panel.x + 150f, panel.y + 2f, "G", color, 22f);

            if (thrower.CooldownLeft > 0f)
                HudTheme.Line(new Rect(panel.x + 8f, panel.yMax - 3f, 184f, 3f),
                    1f - Mathf.Clamp01(thrower.CooldownLeft / Mathf.Max(0.01f, thrower.Cooldown)), HudTheme.Accent);
        }

        private void DrawGrenadeWarning()
        {
            if (playerHealth == null) return;
            var grenade = Grenade.Nearest(playerHealth.transform.position, 16f, playerHealth.Team);
            if (grenade == null) return;

            float left = grenade.TimeLeft;
            bool covered = cover != null && cover.InCover;
            if (!GrenadeMath.Warning(left) && !covered) return;

            float pulse = 0.6f + 0.4f * Mathf.Sin(Time.unscaledTime * 12f);
            var color = new Color(HudTheme.Danger.r, HudTheme.Danger.g, HudTheme.Danger.b, pulse);

            // Seta em volta da mira, apontando para a granada.
            Transform view = Camera.main != null ? Camera.main.transform : playerHealth.transform;
            float angle = DamageDirection.ScreenAngle(view.forward,
                grenade.transform.position - playerHealth.transform.position);
            var center = new Vector3(HudTheme.W * 0.5f, HudTheme.H * 0.5f, 0f);
            var old = GUI.matrix;
            GUIUtility.RotateAroundPivot(angle, center);
            HudTheme.Fill(new Rect(center.x - 34f, center.y - 128f, 68f, 5f), color);
            HudTheme.Fill(new Rect(center.x - 2f, center.y - 128f, 4f, 16f), color);
            GUI.matrix = old;

            float w = 300f;
            // No Último Recurso o painel dele ocupa a faixa de baixo: o aviso da granada desce.
            float warnY = lastStand != null && lastStand.Down ? HudTheme.H * 0.5f + 210f : HudTheme.H * 0.5f + 96f;
            var panel = new Rect(HudTheme.W * 0.5f - w * 0.5f, warnY, w, 30f);
            HudTheme.Fill(panel, new Color(0.10f, 0.01f, 0.01f, 0.82f));
            HudTheme.Border(panel, color);
            HudTheme.Text(new Rect(panel.x + 8f, panel.y + 4f, w - 16f, 22f),
                $"GRANADA  {left:0.0} s   {(covered ? "· SAIA" : "")}",
                HudTheme.Style(13, HudTheme.Danger, FontStyle.Bold, TextAnchor.MiddleCenter));
        }
    }
}
