using System.Collections.Generic;
using Ecos.Audio;
using Ecos.Investigation;
using Ecos.UI;
using UnityEngine;

namespace Ecos.Gameplay
{
    /// <summary>
    /// Minijogo de arrombar: mouse (ou analógico) gira o grampo; segurar E gira a tranca. Perto do
    /// ponto doce a tranca vai até o fim; longe, trava e o grampo gasta. Grampo quebrado puxa outro
    /// do inventário (sem grampos, sai). Q fecha.
    /// </summary>
    public class LockpickMinigame : MonoBehaviour
    {
        private static LockpickMinigame _instance;
        private Door _door;
        private LockpickState _state;
        private float _pick = 90f, _turn;

        public static void Begin(Door door, float sweetSpot)
        {
            var inv = PlayerInventory.Instance;
            if (inv == null || !inv.Items.Has("grampo"))
            {
                TutorialHints.Instance?.Once("sem_grampo", "Trancada. Um grampo resolveria: procure nas gavetas.");
                SfxBank.Blocked();
                return;
            }
            if (_instance == null) _instance = new GameObject("_Arrombar").AddComponent<LockpickMinigame>();
            if (!ModalPanel.TryOpen(_instance)) return;
            _instance._door = door;
            _instance._state = new LockpickState(sweetSpot, 9f);
            _instance._pick = 90f;
            _instance._turn = 0f;
            _instance.enabled = true;
        }

        private void Update()
        {
            if (_state == null) return;
            if (GameplayInput.CancelPressed()) { Close(); return; }
            float dt = Time.unscaledDeltaTime;
            _pick = Mathf.Clamp(_pick + GameplayInput.MouseX(), 0f, 180f);
            bool turning = GameplayInput.InteractHeld();
            float limit = _state.MaxTurn(_pick);
            _turn = turning ? Mathf.MoveTowards(_turn, Mathf.Min(1f, limit + 0.05f), dt * 1.5f) : Mathf.MoveTowards(_turn, 0f, dt * 3f);
            if (turning) _state.Apply(_pick, _turn, dt);

            if (_state.Open)
            {
                _door.Unlock();
                _door.Toggle();
                EventBus<PuzzleSolved>.Publish(new PuzzleSolved { Id = "fechadura_" + _door.Id });
                Close();
            }
            else if (_state.PickBroken)
            {
                SfxBank.Blocked();
                var inv = PlayerInventory.Instance;
                inv?.Items.Remove("grampo");
                if (inv == null || !inv.Items.Has("grampo")) { Close(); return; }
                _state.NewPick();
                _turn = 0f;
            }
        }

        private void Close()
        {
            _state = null;
            ModalPanel.Close(this);
            enabled = false;
        }

        private void OnGUI()
        {
            if (_state == null || Event.current.type != EventType.Repaint) return;
            HudTheme.BeginScaled();
            float w = 520f, h = 320f;
            var r = new Rect((HudTheme.W - w) / 2f, (HudTheme.H - h) / 2f, w, h);
            HudTheme.Panel(r, 0.85f);
            HudTheme.Text(new Rect(r.x + 24, r.y + 16, w, 30), HudTheme.Spaced("ARROMBAR"), HudTheme.Style(18, HudTheme.Accent, FontStyle.Bold));
            // Arco do grampo: 0° à esquerda, 180° à direita.
            var center = new Vector2(r.center.x, r.y + 210f);
            for (int a = 0; a <= 180; a += 10)
            {
                var p = center + Dir(a) * 120f;
                HudTheme.Fill(new Rect(p.x - 2, p.y - 2, 4, 4), new Color(1, 1, 1, 0.25f));
            }
            var tip = center + Dir(_pick) * 130f;
            HudTheme.Fill(new Rect(tip.x - 5, tip.y - 5, 10, 10), HudTheme.Paper);
            HudTheme.Line(new Rect(r.x + 24, r.y + 250, w - 48, 6), _turn, HudTheme.Accent);
            HudTheme.Line(new Rect(r.x + 24, r.y + 264, w - 48, 3), _state.PickHealth, HudTheme.Danger);
            int picks = PlayerInventory.Instance != null ? PlayerInventory.Instance.Items.Count("grampo") : 0;
            HudTheme.Text(new Rect(r.x + 24, r.y + 276, w - 48, 30),
                $"Mouse gira o grampo · segure E para girar a tranca · Q sai · grampos: {picks}", HudTheme.Style(14, HudTheme.Dim));
            GUI.matrix = Matrix4x4.identity;
        }

        private static Vector2 Dir(float deg)
        {
            float r = deg * Mathf.Deg2Rad;
            return new Vector2(-Mathf.Cos(r), -Mathf.Sin(r));
        }
    }
}
