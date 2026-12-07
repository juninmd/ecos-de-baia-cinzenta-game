using Ecos.Combat;
using UnityEngine;

namespace Ecos.UI
{
    /// <summary>Combate no HUD: mira, munição, "hit marker", direção do tiro, alvo travado e barra do chefe.</summary>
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
            DrawDamageDirection();
            if (weapons == null || !weapons.Aiming) return;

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

            if (weapons.Reloading)
            {
                HudTheme.Text(new Rect(cx - 120f, cy + 30f, 240f, 20f), HudTheme.Spaced("RECARREGANDO"),
                    HudTheme.Style(12, HudTheme.Accent, FontStyle.Bold, TextAnchor.MiddleCenter));
            }
        }

        /// <summary>Arco vermelho no lado de onde veio o tiro, sumindo em 1,4 s.</summary>
        private void DrawDamageDirection()
        {
            float since = Time.unscaledTime - _hitAt;
            if (_hitAt <= 0f || since > 1.4f) return;

            float alpha = 1f - Mathf.Clamp01(since / 1.4f);
            var color = new Color(HudTheme.Danger.r, HudTheme.Danger.g, HudTheme.Danger.b, 0.85f * alpha);
            var center = new Vector3(W * 0.5f, H * 0.5f, 0f);
            var old = GUI.matrix;
            GUIUtility.RotateAroundPivot(_hitFromAngle, center);
            HudTheme.Fill(new Rect(center.x - 30f, center.y - 118f, 60f, 5f), color);
            HudTheme.Fill(new Rect(center.x - 2f, center.y - 118f, 4f, 16f), color);
            GUI.matrix = old;
        }

        /// <summary>
        /// Canto inferior direito: arma, pente, reserva e slots. Aparece mirando, recarregando
        /// ou logo depois do tiro — como no Max Payne 3, o número não fica na cara o tempo todo.
        /// </summary>
        private void DrawAmmo()
        {
            if (weapons == null || weapons.Current == null) return;
            var weapon = weapons.Current;
            var mag = weapons.Magazine;
            if (mag == null) return;

            float since = Time.unscaledTime - _lastShotAt;
            bool show = weapons.Aiming || mag.Reloading || since < 3f || mag.Loaded == 0;
            if (!show) return;
            float alpha = weapons.Aiming || mag.Reloading ? 1f : Mathf.Clamp01((3f - since) / 0.6f);
            if (mag.Loaded == 0) alpha = 1f;

            var old = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, alpha);
            float right = W - Margin, bottom = H - Margin;
            HudTheme.Fill(new Rect(right - 220f, bottom - 108f, 220f + Margin, 108f + Margin), new Color(0f, 0f, 0f, 0.18f));

            Color numberColor = mag.Loaded == 0 ? HudTheme.Danger : HudTheme.Paper;
            HudTheme.Text(new Rect(right - 200f, bottom - 72f, 130f, 56f), $"{mag.Loaded:00}",
                HudTheme.Style(52, numberColor, FontStyle.Bold, TextAnchor.LowerRight));
            HudTheme.Text(new Rect(right - 66f, bottom - 58f, 66f, 30f), $"/ {mag.Size:00}",
                HudTheme.Style(18, HudTheme.Dim, FontStyle.Bold, TextAnchor.LowerRight));
            HudTheme.Text(new Rect(right - 220f, bottom - 64f, 100f, 22f), $"×{weapons.Reserve:000}",
                HudTheme.Style(15, HudTheme.Dim, FontStyle.Bold, TextAnchor.MiddleLeft));
            HudTheme.Text(new Rect(right - 220f, bottom - 92f, 220f, 16f), HudTheme.Spaced(weapon.displayName.ToUpperInvariant()),
                HudTheme.Style(12, HudTheme.Dim, FontStyle.Bold, TextAnchor.MiddleRight));

            // Slots 1..9 acima do nome (armas achadas entram no 4 em diante); o ativo fica aceso.
            int slots = Mathf.Min(weapons.Loadout.Count, 9);
            for (int i = 0; i < slots; i++)
            {
                bool active = i == weapons.Slot;
                var chip = new Rect(right - 38f - (slots - 1 - i) * 16f, bottom - 108f, 14f, 14f);
                HudTheme.Fill(chip, active ? HudTheme.Accent : new Color(1f, 1f, 1f, 0.08f));
                HudTheme.Text(chip, $"{i + 1}", HudTheme.Style(9, active ? HudTheme.Ink : HudTheme.Dim,
                    FontStyle.Bold, TextAnchor.MiddleCenter));
            }

            if (mag.Reloading)
                HudTheme.Line(new Rect(right - 200f, bottom - 6f, 200f, 3f),
                    1f - Mathf.Clamp01(mag.ReloadLeft / Mathf.Max(0.05f, weapon.reloadSeconds)), HudTheme.Accent);
            else if (mag.Loaded == 0)
                HudTheme.Text(new Rect(right - 220f, bottom - 14f, 220f, 18f), "R  RECARREGAR",
                    HudTheme.Style(13, HudTheme.Danger, FontStyle.Bold, TextAnchor.MiddleRight));
            else if (weapons.Aiming)
                HudTheme.Text(new Rect(right - 260f, bottom - 14f, 260f, 18f), "1-3  TROCAR DE ARMA",
                    HudTheme.Style(12, HudTheme.Dim, FontStyle.Bold, TextAnchor.MiddleRight));
            GUI.color = old;
        }

        private void DrawLockOn()
        {
            var target = lockOn != null ? lockOn.Current : null;
            if (target == null || Camera.main == null) return;

            Vector3 sp = Camera.main.WorldToScreenPoint(target.AimPoint);
            if (sp.z <= 0f) return;
            Vector2 v = HudTheme.FromScreen(sp);
            // O lock aceita alvo até 70° fora do eixo, mas o frustum cobre ~38°: sem prender na tela
            // a marca sumia na borda e o jogador continuava travado sem nenhuma pista de direção.
            float sx = Mathf.Clamp(v.x, 130f, W - 130f);
            float sy = Mathf.Clamp(v.y, 70f, H - 70f);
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
