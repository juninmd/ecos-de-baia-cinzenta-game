using Ecos.AI;
using Ecos.Core;
using Ecos.Investigation;
using Ecos.UI;
using UnityEngine;

namespace Ecos.Gameplay
{
    /// <summary>
    /// HUD das mecânicas novas, separado do <see cref="PrototypeHud"/>: fôlego, bateria da lanterna,
    /// recarga do modo detetive, aviso de item, marcadores de suspeita e postura sobre os capangas,
    /// conquista desbloqueada e a nota do capítulo na tela final. Mesma tela virtual (HudTheme).
    /// </summary>
    public class GameplayHud : MonoBehaviour
    {
        private PlayerStamina _stamina;
        private Flashlight _torch;
        private DetectiveVision _detective;
        private PlayerNoise _noise;

        private void Start()
        {
            _stamina = PlayerRef.Get<PlayerStamina>();
            _torch = PlayerRef.Get<Flashlight>();
            _detective = PlayerRef.Get<DetectiveVision>();
            _noise = PlayerRef.Get<PlayerNoise>();
        }

        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint) return;
            var state = GameManager.Instance != null ? GameManager.Instance.State : GameState.Exploring;
            if (state is GameState.Cutscene or GameState.Paused or GameState.Dead) return;
            HudTheme.BeginScaled();
            if (state == GameState.ChapterEnd) DrawGrade();
            else if (state == GameState.Exploring)
            {
                DrawEnemyMarkers();
                DrawGauges();
                DrawToasts();
            }
            GUI.matrix = Matrix4x4.identity;
        }

        private void DrawGauges()
        {
            // Fica acima do bloco de vida/Foco/sangramento do PrototypeHud (evita sobreposição).
            float x = 48f, y = HudTheme.H - 236f;
            if (_stamina != null && _stamina.Visible)
            {
                HudTheme.Line(new Rect(x, y, 220f, 4f), _stamina.Pool.Normalized, _stamina.Pool.Exhausted ? HudTheme.Danger : HudTheme.Paper);
                y -= 14f;
            }
            if (_torch != null && (_torch.On || _torch.Battery.Charge < 0.999f))
            {
                HudTheme.Text(new Rect(x, y - 16f, 100f, 16f), "LANTERNA", HudTheme.Style(11, HudTheme.Dim));
                HudTheme.Line(new Rect(x + 80f, y - 9f, 140f, 3f), _torch.Battery.Charge, _torch.Battery.Low ? HudTheme.Danger : HudTheme.Accent);
                y -= 20f;
            }
            if (_detective != null && _detective.Cooldown01 > 0f)
            {
                HudTheme.Text(new Rect(x, y - 16f, 100f, 16f), "OLHAR", HudTheme.Style(11, HudTheme.Dim));
                HudTheme.Line(new Rect(x + 80f, y - 9f, 140f, 3f), 1f - _detective.Cooldown01, HudTheme.Focus);
                y -= 20f;
            }
            if (_noise != null && _noise.LastRadius > 0.5f)
            {
                HudTheme.Text(new Rect(x, y - 16f, 100f, 16f), "RUÍDO", HudTheme.Style(11, HudTheme.Dim));
                HudTheme.Line(new Rect(x + 80f, y - 9f, 140f, 3f), Mathf.Clamp01(_noise.LastRadius / 14f), HudTheme.Paper);
            }
        }

        private void DrawEnemyMarkers()
        {
            var cam = UnityEngine.Camera.main;
            if (cam == null) return;
            foreach (var c in Ecos.Combat.Combatant.All)
            {
                if (c == null || !c.Alive) continue;
                Vector3 head = c.transform.position + Vector3.up * 1.4f;
                Vector3 sp = cam.WorldToScreenPoint(head);
                if (sp.z <= 0f || sp.z > 30f) continue;
                var p = HudTheme.FromScreen(sp);
                if (c.TryGetComponent(out EnemyPerception per) && per.State != Awareness.Unaware && !per.Aware)
                {
                    // Olho que enche: amarelo desconfiado, laranja procurando.
                    var col = per.State == Awareness.Searching ? new Color(1f, 0.55f, 0.15f) : HudTheme.Accent;
                    HudTheme.Line(new Rect(p.x - 18f, p.y - 22f, 36f, 4f), per.Meter.Value, col);
                    HudTheme.Text(new Rect(p.x - 20f, p.y - 46f, 40f, 22f), per.State == Awareness.Searching ? "?" : "!",
                        HudTheme.Style(18, col, FontStyle.Bold, TextAnchor.MiddleCenter));
                }
                if (c.TryGetComponent(out EnemyPoise poise) && (poise.Broken || poise.Meter.Normalized > 0.05f))
                {
                    var col = poise.Broken ? HudTheme.Danger : HudTheme.Paper;
                    HudTheme.Line(new Rect(p.x - 24f, p.y - 10f, 48f, 3f), poise.Broken ? 1f : poise.Meter.Normalized, col);
                }
                if (c.TryGetComponent(out EnemyMorale morale) && morale.Surrendered && !morale.Cuffed)
                    HudTheme.Text(new Rect(p.x - 60f, p.y - 50f, 120f, 22f), "RENDIDO", HudTheme.Style(13, HudTheme.Good, FontStyle.Bold, TextAnchor.MiddleCenter));
            }
        }

        private void DrawToasts()
        {
            var inv = PlayerInventory.Instance;
            float y = HudTheme.H * 0.30f;
            if (inv != null && Time.unscaledTime - inv.LastAddedAt < 2.5f)
            {
                HudTheme.Text(new Rect(HudTheme.W - 420f, y, 380f, 24f), "+ " + inv.LastAdded, HudTheme.Style(16, HudTheme.Paper, FontStyle.Bold, TextAnchor.MiddleRight));
                y += 28f;
            }
            var ach = AchievementTracker.Instance;
            if (ach != null && ach.LastUnlocked != null && Time.unscaledTime - ach.LastUnlockedAt < 4f)
            {
                var r = new Rect(HudTheme.W - 440f, y, 400f, 58f);
                HudTheme.Panel(r, 0.8f);
                HudTheme.AccentTick(r, HudTheme.Accent);
                HudTheme.Text(new Rect(r.x + 16, r.y + 6, r.width - 24, 22), "CONQUISTA · " + ach.LastUnlocked.Title, HudTheme.Style(15, HudTheme.Accent, FontStyle.Bold));
                HudTheme.Text(new Rect(r.x + 16, r.y + 30, r.width - 24, 20), ach.LastUnlocked.Description, HudTheme.Style(13, HudTheme.Paper));
            }
        }

        private void DrawGrade()
        {
            var t = ChapterStatsTracker.Instance;
            if (t == null) return;
            var s = t.Stats;
            float score = s.Score();
            var r = new Rect(HudTheme.W - 420f, HudTheme.H * 0.22f, 380f, 330f);
            HudTheme.Panel(r, 0.82f);
            HudTheme.Text(new Rect(r.x + 24, r.y + 14, 200, 30), HudTheme.Spaced("NOTA"), HudTheme.Style(16, HudTheme.Dim, FontStyle.Bold));
            HudTheme.Text(new Rect(r.xMax - 120, r.y + 8, 100, 70), ChapterStats.Grade(score), HudTheme.Style(60, HudTheme.Accent, FontStyle.Bold, TextAnchor.MiddleRight));
            string[] lines =
            {
                $"Tempo  {Mathf.FloorToInt(s.Seconds / 60f)}:{Mathf.FloorToInt(s.Seconds % 60f):00}",
                $"Pistas  {s.CluesFound}/{s.CluesTotal}",
                $"Recortes  {s.Collectibles}/{s.CollectiblesTotal}",
                $"Precisão  {Mathf.RoundToInt(s.Accuracy * 100f)}%",
                $"Abates  {s.Kills}  ·  silenciosos {s.Takedowns}  ·  algemados {s.Neutralized}",
                $"Defesas perfeitas  {s.Parries}",
                $"Quedas  {s.Deaths}",
            };
            for (int i = 0; i < lines.Length; i++)
                HudTheme.Text(new Rect(r.x + 24, r.y + 90 + i * 30, r.width - 48, 26), lines[i], HudTheme.Style(15, HudTheme.Paper));
        }
    }
}
