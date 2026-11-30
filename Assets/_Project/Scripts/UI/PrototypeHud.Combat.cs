using Ecos.Combat;
using UnityEngine;

namespace Ecos.UI
{
    /// <summary>Mira da pistola, munição e o "hit marker" do tiro no HUD.</summary>
    public partial class PrototypeHud
    {
        private void OnShot(Vector3 point, bool hit)
        {
            if (hit) _hitMarkerUntil = Time.unscaledTime + 0.18f;
        }

        private void DrawCrosshair()
        {
            if (pistol == null || !pistol.Aiming) return;

            float cx = Screen.width * 0.5f;
            float cy = Screen.height * 0.5f;
            bool hit = Time.unscaledTime < _hitMarkerUntil;
            Color c = hit ? new Color(1f, 0.78f, 0.35f, 0.95f) : new Color(0.92f, 0.96f, 1f, 0.72f);
            const float gap = 9f, len = 9f;

            HudTheme.Fill(new Rect(cx - 1f, cy - 1f, 2f, 2f), c);
            HudTheme.Fill(new Rect(cx - gap - len, cy - 1f, len, 2f), c);
            HudTheme.Fill(new Rect(cx + gap, cy - 1f, len, 2f), c);
            HudTheme.Fill(new Rect(cx - 1f, cy - gap - len, 2f, len), c);
            HudTheme.Fill(new Rect(cx - 1f, cy + gap, 2f, len), c);

            if (hit)
            {
                var x = new Rect(cx - 13f, cy - 13f, 26f, 26f);
                HudTheme.Border(x, c);
            }

            if (pistol.Reloading)
            {
                GUI.Label(new Rect(cx - 90f, cy + 28f, 180f, 18f), "RECARREGANDO",
                    HudTheme.Style(11, new Color(1f, 0.78f, 0.35f), FontStyle.Bold, TextAnchor.MiddleCenter));
            }
        }

        private void DrawAmmo()
        {
            if (pistol == null) return;

            var panel = new Rect(Screen.width - 194f, Screen.height - 100f, 172f, 62f);
            HudTheme.Panel(panel, 0.62f);
            HudTheme.AccentTick(panel, HudTheme.Accent);
            GUI.Label(new Rect(panel.x + 12f, panel.y + 7f, 120f, 14f), "PISTOLA .45", _tiny);

            var mag = pistol.Magazine;
            GUI.Label(new Rect(panel.x + 12f, panel.y + 22f, 150f, 26f), $"{mag.Loaded:00} / {mag.Size:00}",
                HudTheme.Style(20, mag.Loaded == 0 ? HudTheme.Danger : HudTheme.Paper, FontStyle.Bold, TextAnchor.MiddleLeft));

            if (mag.Reloading)
                HudTheme.Bar(new Rect(panel.x + 12f, panel.y + 51f, 148f, 4f),
                    1f - Mathf.Clamp01(mag.ReloadLeft / 1.35f), HudTheme.Accent, 0);
            else
                GUI.Label(new Rect(panel.x + 12f, panel.y + 47f, 150f, 12f),
                    pistol.Aiming ? "[R] RECARREGAR · CLIQUE ATIRAR" : "[DIR] MIRAR", _tiny);
        }
    }
}
