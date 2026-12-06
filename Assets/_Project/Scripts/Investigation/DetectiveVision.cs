using System.Collections.Generic;
using Ecos.Audio;
using Ecos.Gameplay;
using Ecos.UI;
using UnityEngine;

namespace Ecos.Investigation
{
    /// <summary>
    /// Modo detetive / "olhar de tira" (Z): uma onda sai do Gabo e marca na tela, por alguns
    /// segundos, pistas, bilhetes, itens, gavetas, pegadas e capangas furtivos dentro do raio.
    /// Recarrega em 8 s. A cor diz o tipo (âmbar pista, branco item, vermelho perigo).
    /// </summary>
    public class DetectiveVision : MonoBehaviour
    {
        [SerializeField] private float radius = 18f;
        [SerializeField] private float pulseSeconds = 1.2f;
        [SerializeField] private float hold = 6f;
        [SerializeField] private float cooldown = 8f;

        private struct Mark { public Transform T; public Color C; public string Label; }
        private readonly List<Mark> _marks = new();
        private float _startedAt = -99f;
        private float _nextReady;

        public bool Active => Time.time - _startedAt < hold;
        public float Cooldown01 => Mathf.Clamp01((_nextReady - Time.time) / cooldown);

        private void Update()
        {
            bool canAct = Ecos.Core.GameManager.Instance == null || Ecos.Core.GameManager.Instance.CanPlayerMove;
            if (!canAct || !GameplayInput.DetectivePressed() || Time.time < _nextReady) return;
            _startedAt = Time.time;
            _nextReady = Time.time + cooldown;
            SfxBank.Ui();
            Collect();
        }

        private void Collect()
        {
            _marks.Clear();
            Add<ClueObject>(HudTheme.Accent, c => c.CanInteract ? "pista" : null);
            Add<AnalyzeSpot>(HudTheme.Accent, c => c.CanInteract ? "analisar" : null);
            Add<InspectableObject>(HudTheme.Accent, c => c.CanInteract ? "examinar" : null);
            Add<Readable>(HudTheme.Paper, c => c.Read ? null : "ler");
            Add<Collectible>(HudTheme.Focus, c => c.Taken ? null : "recorte");
            Add<InventoryPickup>(HudTheme.Paper, c => c.CanInteract ? "item" : null);
            Add<LootContainer>(HudTheme.Paper, c => c.CanInteract ? "revistar" : null);
            Add<Footprint>(HudTheme.Focus, c => "pegada");
            Add<Ecos.AI.EnemyPerception>(HudTheme.Danger, c => c.Aware ? null : "capanga");
            Add<Ecos.AI.SecurityCamera>(HudTheme.Danger, c => "câmera");
            foreach (var f in FindObjectsByType<Footprint>(FindObjectsSortMode.None)) f.Reveal(hold);
        }

        private void Add<T>(Color c, System.Func<T, string> label) where T : Component
        {
            foreach (var o in FindObjectsByType<T>(FindObjectsSortMode.None))
            {
                if ((o.transform.position - transform.position).sqrMagnitude > radius * radius) continue;
                string l = label(o);
                if (l != null) _marks.Add(new Mark { T = o.transform, C = c, Label = l });
            }
        }

        private void OnGUI()
        {
            if (!Active || Event.current.type != EventType.Repaint) return;
            var cam = UnityEngine.Camera.main;
            if (cam == null) return;
            HudTheme.BeginScaled();
            float t = Time.time - _startedAt;
            float pr = DetectiveMath.PulseRadius(t, radius, pulseSeconds);
            HudTheme.VignetteOverlay(0.35f * (1f - t / hold));
            foreach (var m in _marks)
            {
                if (m.T == null) continue;
                float d = Vector3.Distance(m.T.position, transform.position);
                float a = DetectiveMath.Highlight(d, pr, t, hold);
                if (a <= 0f) continue;
                Vector3 sp = cam.WorldToScreenPoint(m.T.position + Vector3.up * 0.5f);
                if (sp.z <= 0f) continue;
                var p = HudTheme.FromScreen(sp);
                var col = new Color(m.C.r, m.C.g, m.C.b, a);
                HudTheme.Border(new Rect(p.x - 14, p.y - 14, 28, 28), col, 2f);
                HudTheme.Text(new Rect(p.x - 60, p.y + 16, 120, 20), m.Label, HudTheme.Style(13, col, FontStyle.Bold, TextAnchor.MiddleCenter));
            }
            GUI.matrix = Matrix4x4.identity;
        }
    }
}
