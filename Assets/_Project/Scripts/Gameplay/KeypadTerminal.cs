using System.Collections.Generic;
using Ecos.Audio;
using Ecos.Investigation;
using Ecos.UI;
using UnityEngine;

namespace Ecos.Gameplay
{
    /// <summary>Teclado numérico na parede: E abre, números digitam, 3 erros bloqueia por 20 s.</summary>
    public class KeypadTerminal : MonoBehaviour, IInteractable
    {
        [SerializeField] private string code = "1979";
        [SerializeField] private Door door;
        [SerializeField] private string hint = "";
        private KeypadCode _pad;
        private bool _open;
        private float _lockedUntil;

        public void Configure(string secret, Door target, string clueHint) { code = secret; door = target; hint = clueHint; }

        private KeypadCode Pad => _pad ??= new KeypadCode(code);
        public string Prompt => Pad.Unlocked ? "Aberto" : "Usar teclado";
        public bool CanInteract => !Pad.Unlocked && Time.unscaledTime >= _lockedUntil;

        public void Interact(GameObject interactor)
        {
            if (!CanInteract || !ModalPanel.TryOpen(this)) return;
            _open = true;
            Pad.Clear();
        }

        private void Update()
        {
            if (!_open) return;
            if (GameplayInput.CancelPressed()) { Close(); return; }
            int d = GameplayInput.DigitPressed();
            if (d < 0) return;
            SfxBank.Ui();
            if (Pad.Press((char)('0' + d)))
            {
                door?.Unlock();
                EventBus<PuzzleSolved>.Publish(new PuzzleSolved { Id = "teclado_" + name });
                Close();
            }
            else if (Pad.LockedOut)
            {
                _lockedUntil = Time.unscaledTime + 20f;
                Pad.ResetFailures();
                SfxBank.Blocked();
                Close();
            }
        }

        private void Close() { _open = false; ModalPanel.Close(this); }

        private void OnGUI()
        {
            if (!_open || Event.current.type != EventType.Repaint) return;
            HudTheme.BeginScaled();
            float w = 420f, h = 240f;
            var r = new Rect((HudTheme.W - w) / 2f, (HudTheme.H - h) / 2f, w, h);
            HudTheme.Panel(r, 0.88f);
            HudTheme.Text(new Rect(r.x + 24, r.y + 16, w, 30), HudTheme.Spaced("CÓDIGO"), HudTheme.Style(18, HudTheme.Accent, FontStyle.Bold));
            string shown = Pad.Entered.PadRight(Pad.Length, '_');
            HudTheme.Text(new Rect(r.x, r.y + 70, w, 60), string.Join(" ", shown.ToCharArray()),
                HudTheme.Style(44, HudTheme.Paper, FontStyle.Bold, TextAnchor.MiddleCenter));
            string err = Pad.Failures > 0 ? $"Errado ({Pad.Failures}/{Pad.MaxFailures})" : hint;
            HudTheme.Text(new Rect(r.x + 24, r.y + 150, w - 48, 30), err, HudTheme.Style(15, Pad.Failures > 0 ? HudTheme.Danger : HudTheme.Dim));
            HudTheme.Text(new Rect(r.x + 24, r.y + 190, w - 48, 30), "Digite os números · Q sai", HudTheme.Style(14, HudTheme.Dim));
            GUI.matrix = Matrix4x4.identity;
        }
    }
}
