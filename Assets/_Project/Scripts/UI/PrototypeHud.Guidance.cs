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
            float sx = x * Screen.width;
            float sy = (1f - y) * Screen.height;
            var color = new Color(HudTheme.Accent.r, HudTheme.Accent.g, HudTheme.Accent.b, visible ? 0.95f : 0.7f);

            Matrix4x4 matrix = GUI.matrix;
            GUIUtility.RotateAroundPivot(45f, new Vector2(sx, sy));
            HudTheme.Fill(new Rect(sx - 6f, sy - 6f, 12f, 12f), new Color(HudTheme.Ink.r, HudTheme.Ink.g, HudTheme.Ink.b, 0.8f));
            HudTheme.Fill(new Rect(sx - 4f, sy - 4f, 8f, 8f), color);
            GUI.matrix = matrix;

            var label = new Rect(sx - 26f, sy + 11f, 52f, 16f);
            HudTheme.Fill(label, new Color(HudTheme.Ink.r, HudTheme.Ink.g, HudTheme.Ink.b, 0.6f));
            GUI.Label(label, $"{meters:0} m", HudTheme.Style(11, HudTheme.Paper, FontStyle.Bold, TextAnchor.MiddleCenter));
        }

        /// <summary>Durante a investigação: o que a cena ainda esconde.</summary>
        private void DrawChecklist()
        {
            var director = Cap01Director.Instance;
            if (director == null || director.Current != Cap01Director.Stage.Investigate) return;

            // Coluna da esquerda, abaixo da vida: o aviso de pista nova ocupa o centro da tela.
            float rows = director.RequiredClueIds.Count;
            var panel = new Rect(22f, 150f, 270f, 30f + rows * 20f);
            HudTheme.Panel(panel, 0.55f);
            GUI.Label(new Rect(panel.x + 12f, panel.y + 6f, 240f, 14f), "PISTAS DA CENA", _tiny);

            float y = panel.y + 26f;
            foreach (var (title, found) in director.Checklist)
            {
                var box = new Rect(panel.x + 12f, y + 4f, 9f, 9f);
                if (found) HudTheme.Fill(box, HudTheme.Good);
                else HudTheme.Border(box, HudTheme.Dim);
                GUI.Label(new Rect(panel.x + 30f, y, 232f, 18f), found ? title : "Ainda não examinada",
                    HudTheme.Style(12, found ? HudTheme.Paper : HudTheme.Dim));
                y += 20f;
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

            Color tone = danger ? HudTheme.Danger : HudTheme.Accent;
            string key = danger ? "SHIFT" : "V";
            string text = danger ? "ESQUIVE" : "CONTRA-ATAQUE";
            float keyWidth = danger ? 58f : 28f;
            float width = keyWidth + 170f;
            var panel = new Rect((Screen.width - width) * 0.5f, Screen.height * 0.5f + 90f, width, 34f);
            HudTheme.Panel(panel, 0.8f);
            var chip = new Rect(panel.x + 6f, panel.y + 5f, keyWidth, 24f);
            HudTheme.Fill(chip, tone);
            GUI.Label(chip, key, HudTheme.Style(12, HudTheme.Ink, FontStyle.Bold, TextAnchor.MiddleCenter));
            GUI.Label(new Rect(chip.xMax + 10f, panel.y + 5f, 150f, 24f), text,
                HudTheme.Style(13, tone, FontStyle.Bold));
        }

        private void DrawSaveNotice()
        {
            if (Time.unscaledTime >= _savedUntil) return;
            var panel = new Rect(Screen.width - 222f, 30f, 200f, 26f);
            HudTheme.Panel(panel, 0.6f);
            HudTheme.Fill(new Rect(panel.x + 10f, panel.y + 9f, 8f, 8f), HudTheme.Good);
            GUI.Label(new Rect(panel.x + 26f, panel.y, 170f, 26f), "PROGRESSO SALVO",
                HudTheme.Style(11, HudTheme.Paper, FontStyle.Bold));
        }
    }
}
