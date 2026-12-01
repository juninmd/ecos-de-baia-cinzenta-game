using Ecos.Combat;
using UnityEngine;

namespace Ecos.UI
{
    /// <summary>Combate no HUD: mira, munição, "hit marker", alvo travado e barra do chefe.</summary>
    public partial class PrototypeHud
    {
        private void OnShot(Vector3 point, bool hit)
        {
            if (hit) _hitMarkerUntil = Time.unscaledTime + 0.18f;
        }

        private void DrawCrosshair()
        {
            DrawDamageDirection();
            if (weapons == null || !weapons.Aiming) return;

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

            if (weapons.Reloading)
            {
                GUI.Label(new Rect(cx - 90f, cy + 28f, 180f, 18f), "RECARREGANDO",
                    HudTheme.Style(11, new Color(1f, 0.78f, 0.35f), FontStyle.Bold, TextAnchor.MiddleCenter));
            }
        }

        /// <summary>Arco vermelho no lado de onde veio o tiro, sumindo em 1,4 s.</summary>
        private void DrawDamageDirection()
        {
            float since = Time.unscaledTime - _hitAt;
            if (_hitAt <= 0f || since > 1.4f) return;

            float alpha = 1f - Mathf.Clamp01(since / 1.4f);
            var color = new Color(HudTheme.Danger.r, HudTheme.Danger.g, HudTheme.Danger.b, 0.85f * alpha);
            var center = new Vector3(Screen.width * 0.5f, Screen.height * 0.5f, 0f);
            var old = GUI.matrix;
            GUIUtility.RotateAroundPivot(_hitFromAngle, center);
            HudTheme.Fill(new Rect(center.x - 30f, center.y - 112f, 60f, 5f), color);
            HudTheme.Fill(new Rect(center.x - 2f, center.y - 112f, 4f, 16f), color);
            GUI.matrix = old;
        }

        private void DrawAmmo()
        {
            if (weapons == null || weapons.Current == null) return;
            var weapon = weapons.Current;
            var mag = weapons.Magazine;
            if (mag == null) return;

            var panel = new Rect(Screen.width - 214f, Screen.height - 112f, 192f, 76f);
            HudTheme.Panel(panel, 0.62f);
            HudTheme.AccentTick(panel, HudTheme.Accent);
            GUI.Label(new Rect(panel.x + 12f, panel.y + 7f, 130f, 14f), weapon.displayName.ToUpperInvariant(), _tiny);

            // Slots 1..3 na direita do nome; o ativo fica aceso.
            for (int i = 0; i < weapons.Loadout.Count && i < 3; i++)
            {
                bool active = i == weapons.Slot;
                var chip = new Rect(panel.x + 140f + i * 16f, panel.y + 6f, 14f, 14f);
                HudTheme.Fill(chip, active ? HudTheme.Accent : new Color(1f, 1f, 1f, 0.08f));
                GUI.Label(chip, $"{i + 1}", HudTheme.Style(9, active ? HudTheme.Ink : HudTheme.Dim,
                    FontStyle.Bold, TextAnchor.MiddleCenter));
            }

            GUI.Label(new Rect(panel.x + 12f, panel.y + 22f, 120f, 26f), $"{mag.Loaded:00} / {mag.Size:00}",
                HudTheme.Style(20, mag.Loaded == 0 ? HudTheme.Danger : HudTheme.Paper, FontStyle.Bold));
            GUI.Label(new Rect(panel.x + 120f, panel.y + 30f, 60f, 16f), $"×{weapons.Reserve:000}", _numeric);

            if (mag.Reloading)
                HudTheme.Bar(new Rect(panel.x + 12f, panel.y + 58f, 168f, 4f),
                    1f - Mathf.Clamp01(mag.ReloadLeft / Mathf.Max(0.05f, weapon.reloadSeconds)), HudTheme.Accent, 0);
            else
                GUI.Label(new Rect(panel.x + 12f, panel.y + 54f, 168f, 14f),
                    weapon.automatic ? "1-3 TROCAR · SEGURE PARA ATIRAR" : "1-3 TROCAR · CLIQUE ATIRAR", _tiny);
        }

        private void DrawLockOn()
        {
            var target = lockOn != null ? lockOn.Current : null;
            if (target == null || Camera.main == null) return;

            Vector3 sp = Camera.main.WorldToScreenPoint(target.AimPoint);
            if (sp.z <= 0f) return;
            float sx = sp.x;
            float sy = Screen.height - sp.y;
            var color = target.IsTelegraphing ? HudTheme.Accent : new Color(1f, 1f, 1f, 0.85f);
            var r = new Rect(sx - 26f, sy - 26f, 52f, 52f);
            Corner(r, color);
            HudTheme.Fill(new Rect(sx - 2f, sy - 2f, 4f, 4f), color);

            GUI.Label(new Rect(sx - 100f, sy - 52f, 200f, 18f), target.DisplayName,
                HudTheme.Style(12, color, FontStyle.Bold, TextAnchor.MiddleCenter));
            var bar = new Rect(sx - 44f, sy + 30f, 88f, 5f);
            HudTheme.Bar(bar, target.Health.Pool.Normalized, target.IsTelegraphing ? HudTheme.Accent : HudTheme.Danger, 0);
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

                float w = Mathf.Min(640f, Screen.width - 120f);
                float x = (Screen.width - w) * 0.5f;
                var panel = new Rect(x, Screen.height - 86f, w, 50f);
                HudTheme.Panel(panel, 0.72f);
                HudTheme.AccentTick(panel, HudTheme.Boss);

                string tag = c.TryGetComponent(out BossBrain b) && b.WeaknessKnown ? "FRAQUEZA CONHECIDA" : "OLHOS DE VIDRO";
                GUI.Label(new Rect(panel.x + 14f, panel.y + 7f, w - 28f, 18f), c.DisplayName,
                    HudTheme.Style(13, HudTheme.Paper, FontStyle.Bold));
                GUI.Label(new Rect(panel.x + 14f, panel.y + 7f, w - 28f, 18f), tag, _right);

                var bar = new Rect(panel.x + 14f, panel.y + 28f, w - 28f, 12f);
                HudTheme.Bar(bar, c.Health.Pool.Normalized, HudTheme.Boss, 4);
                if (c.TryGetComponent(out BossBrain brain) && brain.Phase == 2)
                    GUI.Label(new Rect(bar.xMax - 60f, bar.y - 17f, 60f, 14f), "FASE II", _numeric);
                break;
            }
        }
    }
}
