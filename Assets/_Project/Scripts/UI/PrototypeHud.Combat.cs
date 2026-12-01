using Ecos.Combat;
using UnityEngine;

namespace Ecos.UI
{
    /// <summary>Combate no HUD: mira, munição, "hit marker", alvo travado e barra do chefe.</summary>
    public partial class PrototypeHud
    {
        private float _lastShotAt = -10f;

        private void OnShot(Vector3 point, bool hit)
        {
            _lastShotAt = Time.unscaledTime;
            if (hit) _hitMarkerUntil = Time.unscaledTime + 0.18f;
        }

        private void DrawCrosshair()
        {
            if (pistol == null || !pistol.Aiming) return;

            float cx = W * 0.5f;
            float cy = H * 0.5f;
            bool hit = Time.unscaledTime < _hitMarkerUntil;
            Color c = hit ? new Color(1f, 0.78f, 0.35f, 0.95f) : new Color(0.92f, 0.96f, 1f, 0.72f);
            const float gap = 10f, len = 10f;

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
                HudTheme.Text(new Rect(cx - 120f, cy + 30f, 240f, 20f), HudTheme.Spaced("RECARREGANDO"),
                    HudTheme.Style(12, HudTheme.Accent, FontStyle.Bold, TextAnchor.MiddleCenter));
            }
        }

        /// <summary>Canto inferior direito: munição só aparece mirando, recarregando ou logo depois do tiro.</summary>
        private void DrawAmmo()
        {
            if (pistol == null) return;
            var mag = pistol.Magazine;
            float since = Time.unscaledTime - _lastShotAt;
            bool show = pistol.Aiming || mag.Reloading || since < 3f || mag.Loaded == 0;
            if (!show) return;
            float alpha = pistol.Aiming || mag.Reloading ? 1f : Mathf.Clamp01((3f - since) / 0.6f);
            if (mag.Loaded == 0) alpha = 1f;

            var old = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, alpha);
            float right = W - Margin, bottom = H - Margin;
            HudTheme.Fill(new Rect(right - 220f, bottom - 92f, 220f + Margin, 92f + Margin), new Color(0f, 0f, 0f, 0.18f));

            Color numberColor = mag.Loaded == 0 ? HudTheme.Danger : HudTheme.Paper;
            HudTheme.Text(new Rect(right - 200f, bottom - 72f, 130f, 56f), $"{mag.Loaded:00}",
                HudTheme.Style(52, numberColor, FontStyle.Bold, TextAnchor.LowerRight));
            HudTheme.Text(new Rect(right - 66f, bottom - 58f, 66f, 30f), $"/ {mag.Size:00}",
                HudTheme.Style(18, HudTheme.Dim, FontStyle.Bold, TextAnchor.LowerRight));
            HudTheme.Text(new Rect(right - 220f, bottom - 92f, 220f, 16f), HudTheme.Spaced("PISTOLA .45"),
                HudTheme.Style(12, HudTheme.Dim, FontStyle.Bold, TextAnchor.MiddleRight));

            if (mag.Reloading)
                HudTheme.Line(new Rect(right - 200f, bottom - 6f, 200f, 3f), 1f - Mathf.Clamp01(mag.ReloadLeft / 1.35f), HudTheme.Accent);
            else if (mag.Loaded == 0)
                HudTheme.Text(new Rect(right - 220f, bottom - 14f, 220f, 18f), "[R] RECARREGAR",
                    HudTheme.Style(13, HudTheme.Danger, FontStyle.Bold, TextAnchor.MiddleRight));
            GUI.color = old;
        }

        private void DrawLockOn()
        {
            var target = lockOn != null ? lockOn.Current : null;
            if (target == null || Camera.main == null) return;

            Vector3 sp = Camera.main.WorldToScreenPoint(target.AimPoint);
            if (sp.z <= 0f) return;
            Vector2 v = HudTheme.FromScreen(sp);
            float sx = v.x;
            float sy = v.y;
            var color = target.IsTelegraphing ? HudTheme.Accent : new Color(1f, 1f, 1f, 0.85f);
            var r = new Rect(sx - 26f, sy - 26f, 52f, 52f);
            Corner(r, color);
            HudTheme.Fill(new Rect(sx - 2f, sy - 2f, 4f, 4f), color);

            HudTheme.Text(new Rect(sx - 120f, sy - 54f, 240f, 20f), target.DisplayName.ToUpperInvariant(),
                HudTheme.Style(13, color, FontStyle.Bold, TextAnchor.MiddleCenter));
            HudTheme.Line(new Rect(sx - 44f, sy + 32f, 88f, 3f), target.Health.Pool.Normalized,
                target.IsTelegraphing ? HudTheme.Accent : HudTheme.Paper);
        }

        private static void Corner(Rect r, Color c)
        {
            const float len = 12f;
            HudTheme.Fill(new Rect(r.x, r.y, len, 2f), c);
            HudTheme.Fill(new Rect(r.x, r.y, 2f, len), c);
            HudTheme.Fill(new Rect(r.xMax - len, r.y, len, 2f), c);
            HudTheme.Fill(new Rect(r.xMax - 2f, r.y, 2f, len), c);
            HudTheme.Fill(new Rect(r.x, r.yMax - 2f, len, 2f), c);
            HudTheme.Fill(new Rect(r.x, r.yMax - len, 2f, len), c);
            HudTheme.Fill(new Rect(r.xMax - len, r.yMax - 2f, len, 2f), c);
            HudTheme.Fill(new Rect(r.xMax - 2f, r.yMax - len, 2f, len), c);
        }

        private void DrawBoss()
        {
            foreach (var c in Combatant.All)
            {
                if (!c.IsBoss || !c.Alive) continue;
                if (playerHealth != null && Vector3.Distance(c.transform.position, playerHealth.transform.position) > 26f) continue;

                // Centro do rodapé, entre a vida (esquerda) e a munição (direita).
                float w = Mathf.Clamp(W - 2f * 480f, 300f, 760f);
                float x = (W - w) * 0.5f, y = H - Margin - 44f;

                string tag = c.TryGetComponent(out BossBrain b) && b.WeaknessKnown ? "FRAQUEZA CONHECIDA" : "";
                HudTheme.Text(new Rect(x, y, w, 24f), c.DisplayName.ToUpperInvariant(),
                    HudTheme.Style(18, HudTheme.Paper, FontStyle.Bold, TextAnchor.MiddleCenter));
                if (tag.Length > 0)
                    HudTheme.Text(new Rect(x, y, w, 24f), tag, HudTheme.Style(12, HudTheme.Accent, FontStyle.Bold, TextAnchor.MiddleRight));
                if (b != null && b.Phase == 2)
                    HudTheme.Text(new Rect(x, y, w, 24f), "FASE II", HudTheme.Style(12, HudTheme.Boss, FontStyle.Bold, TextAnchor.MiddleLeft));
                HudTheme.Line(new Rect(x, y + 32f, w, 5f), c.Health.Pool.Normalized, HudTheme.Boss);
                break;
            }
        }
    }
}
