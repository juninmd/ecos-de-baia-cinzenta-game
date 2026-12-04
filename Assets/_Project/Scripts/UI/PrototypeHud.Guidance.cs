using Ecos.Chapter;
using Ecos.Combat;
using Ecos.Core;
using Ecos.Save;
using UnityEngine;

namespace Ecos.UI
{
    /// <summary>
    /// O que orienta o jogador: marcador do objetivo, lista de pistas da cena,
    /// aviso de contra-ataque / esquiva e de progresso salvo.
    /// </summary>
    public partial class PrototypeHud
    {
        private float _savedUntil;

        private void OnCheckpoint(string id) => _savedUntil = Time.unscaledTime + 2.6f;

        /// <summary>Losango com a distância; preso à borda da tela quando o destino está fora de vista.</summary>
        private void DrawWaypoint()
        {
            var director = Cap01Director.Instance;
            var cam = Camera.main;
            if (director == null || cam == null || playerHealth == null || _showCaseFile) return;

            Vector3 from = playerHealth.transform.position;
            if (!director.TryGetWaypoint(from, out Vector3 point)) return;
            float meters = Vector3.Distance(from, point);
            if (meters < 2.5f) return; // já chegou: o aviso de interação assume

            Vector3 v = cam.WorldToViewportPoint(point);
            bool visible = WaypointMath.ToScreenEdge(v.x, v.y, v.z, 0.07f, out float x, out float y);
            float sx = x * W;
            float sy = (1f - y) * H;
            var color = new Color(HudTheme.Accent.r, HudTheme.Accent.g, HudTheme.Accent.b, visible ? 0.95f : 0.7f);

            Matrix4x4 matrix = GUI.matrix;
            GUIUtility.RotateAroundPivot(45f, new Vector2(sx, sy));
            HudTheme.Fill(new Rect(sx - 6f, sy - 6f, 12f, 12f), new Color(HudTheme.Ink.r, HudTheme.Ink.g, HudTheme.Ink.b, 0.8f));
            HudTheme.Fill(new Rect(sx - 4f, sy - 4f, 8f, 8f), color);
            GUI.matrix = matrix;

            HudTheme.Text(new Rect(sx - 40f, sy + 11f, 80f, 18f), $"{meters:0} m",
                HudTheme.Style(13, HudTheme.Paper, FontStyle.Bold, TextAnchor.MiddleCenter));
        }

        /// <summary>Durante a investigação: o que a cena ainda esconde.</summary>
        private void DrawChecklist()
        {
            var director = Cap01Director.Instance;
            if (director == null || director.Current != Cap01Director.Stage.Investigate) return;

            // Abaixo do objetivo, como notas na margem do caderno: sem caixa.
            float x = Margin, y = Margin + 90f;
            HudTheme.Text(new Rect(x, y, 300f, 16f), HudTheme.Spaced($"PISTAS DA CENA · {director.CluesFound}/{director.RequiredClueIds.Count}"), _tiny);
            y += 24f;
            foreach (var (title, found) in director.Checklist)
            {
                var box = new Rect(x + 1f, y + 6f, 9f, 9f);
                if (found) HudTheme.Fill(box, HudTheme.Accent);
                else HudTheme.Border(box, HudTheme.Dim, 1.5f);
                HudTheme.Text(new Rect(x + 22f, y, 360f, 22f), found ? title : "ainda não examinada",
                    HudTheme.Style(16, found ? HudTheme.Paper : HudTheme.Dim, found ? FontStyle.Normal : FontStyle.Italic));
                y += 24f;
            }
        }

        /// <summary>Aviso do que fazer contra o golpe que vem: amarelo contra-ataca, vermelho esquiva.</summary>
        private void DrawCombatPrompt()
        {
            if (playerHealth == null || playerHealth.IsDead) return;
            if (GameManager.Instance != null && !GameManager.Instance.CanPlayerMove) return;

            Vector3 from = playerHealth.transform.position;
            bool danger = false, counter = false;
            foreach (var c in Combatant.All)
            {
                if (!c.Alive) continue;
                float d = (c.transform.position - from).sqrMagnitude;
                if (c.IsDangerous && d < 14f * 14f) danger = true;
                else if (c.IsTelegraphing && d < 3.5f * 3.5f) counter = true; // alcance do contra-ataque
            }
            if (!danger && !counter) return;
            // No chão do Último Recurso não dá para esquivar nem contra-atacar, e o aviso caía
            // exatamente em cima do painel que manda matar o atirador.
            if (lastStand != null && lastStand.Down) return;

            Color tone = danger ? HudTheme.Danger : HudTheme.Accent;
            string key = danger ? "SHIFT" : "V";
            string text = danger ? "ESQUIVE" : "CONTRA-ATAQUE";
            var style = HudTheme.Style(18, tone, FontStyle.Bold);
            float textWidth = style.CalcSize(new GUIContent(text)).x;
            float keyWidth = HudTheme.Style(13, tone, FontStyle.Bold, TextAnchor.MiddleCenter).CalcSize(new GUIContent(key)).x + 14f;
            float total = Mathf.Max(30f, keyWidth) + 12f + textWidth;
            float x = (W - total) * 0.5f, y = H * 0.5f + 96f;
            float pulse = 0.75f + 0.25f * Mathf.Sin(Time.unscaledTime * 10f);
            var old = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, pulse);
            float kw = HudTheme.KeyChip(x, y, key, tone, 30f);
            HudTheme.Text(new Rect(x + kw + 12f, y, textWidth + 4f, 30f), text, style);
            GUI.color = old;
        }

        private void DrawSaveNotice()
        {
            if (Time.unscaledTime >= _savedUntil) return;
            float alpha = Mathf.Clamp01((_savedUntil - Time.unscaledTime) / 0.5f);
            var old = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, alpha);
            HudTheme.Text(new Rect(W - Margin - 260f, Margin - 8f, 260f, 20f), "PROGRESSO SALVO  ●",
                HudTheme.Style(13, HudTheme.Good, FontStyle.Bold, TextAnchor.MiddleRight));
            GUI.color = old;
        }
    }
}
