using Ecos.Player;
using UnityEngine;

namespace Ecos.Gameplay
{
    /// <summary>Acha (e guarda) o Gabo na cena: a tag "Player" pode estar no modelo, não na raiz.</summary>
    public static class PlayerRef
    {
        private static PlayerController _pc;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatic() => _pc = null;

        public static PlayerController Controller
        {
            get
            {
                if (_pc != null) return _pc;
                var go = GameObject.FindWithTag("Player");
                if (go != null) _pc = go.GetComponentInParent<PlayerController>();
                if (_pc == null) _pc = Object.FindAnyObjectByType<PlayerController>();
                return _pc;
            }
        }

        public static Transform Transform => Controller != null ? Controller.transform : null;

        public static T Get<T>() where T : Component => Controller != null ? Controller.GetComponent<T>() : null;
    }

    /// <summary>
    /// Teclas das mecânicas novas, sem mexer no <see cref="Ecos.Core.GameInput"/> (que é dos outros sistemas).
    /// T lanterna · Z modo detetive · J diário/objetivos · K quadro de dedução · E segurado: analisar.
    /// Gamepad: direcional ↑ segurado analisa; L3+R3 modo detetive.
    /// </summary>
    public static class GameplayInput
    {
        private static bool Key(System.Func<UnityEngine.InputSystem.Keyboard, UnityEngine.InputSystem.Controls.KeyControl> k, bool held)
        {
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb == null) return false;
            var c = k(kb);
            return held ? c.isPressed : c.wasPressedThisFrame;
        }

        public static bool FlashlightPressed() => Key(k => k.tKey, false);

        public static bool DetectivePressed()
        {
            var g = UnityEngine.InputSystem.Gamepad.current;
            bool pad = g != null && g.leftStickButton.isPressed && g.rightStickButton.wasPressedThisFrame;
            return Key(k => k.zKey, false) || pad;
        }

        public static bool JournalPressed() => Key(k => k.jKey, false);
        public static bool BoardPressed() => Key(k => k.kKey, false);

        public static bool InteractHeld()
        {
            var g = UnityEngine.InputSystem.Gamepad.current;
            return Key(k => k.eKey, true) || (g != null && g.dpad.up.isPressed);
        }

        /// <summary>Fecha painel: Q, Backspace ou B. (Esc fica com a pausa do GameManager.)</summary>
        public static bool CancelPressed()
        {
            var g = UnityEngine.InputSystem.Gamepad.current;
            return Key(k => k.qKey, false) || Key(k => k.backspaceKey, false) || (g != null && g.buttonEast.wasPressedThisFrame);
        }

        public static bool ConfirmPressed()
        {
            var g = UnityEngine.InputSystem.Gamepad.current;
            return Key(k => k.eKey, false) || Key(k => k.enterKey, false) || (g != null && g.buttonSouth.wasPressedThisFrame);
        }

        /// <summary>Dígito apertado neste quadro (0-9), ou -1.</summary>
        public static int DigitPressed()
        {
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb == null) return -1;
            var keys = new[] { kb.digit0Key, kb.digit1Key, kb.digit2Key, kb.digit3Key, kb.digit4Key,
                kb.digit5Key, kb.digit6Key, kb.digit7Key, kb.digit8Key, kb.digit9Key };
            for (int i = 0; i < keys.Length; i++) if (keys[i].wasPressedThisFrame) return i;
            return -1;
        }

        public static float MouseX()
        {
            var m = UnityEngine.InputSystem.Mouse.current;
            float v = m != null ? m.delta.ReadValue().x * 0.25f : 0f;
            var g = UnityEngine.InputSystem.Gamepad.current;
            if (g != null) v += g.leftStick.ReadValue().x * 120f * Time.unscaledDeltaTime;
            return v;
        }

        public static float MouseY()
        {
            var m = UnityEngine.InputSystem.Mouse.current;
            float v = m != null ? m.delta.ReadValue().y * 0.25f : 0f;
            var g = UnityEngine.InputSystem.Gamepad.current;
            if (g != null) v += g.leftStick.ReadValue().y * 120f * Time.unscaledDeltaTime;
            return v;
        }

        public static bool TurnHeld()
        {
            var m = UnityEngine.InputSystem.Mouse.current;
            var g = UnityEngine.InputSystem.Gamepad.current;
            return (m != null && m.leftButton.isPressed) || (g != null && g.rightTrigger.ReadValue() > 0.5f);
        }
    }
}

namespace Ecos.Gameplay
{
    /// <summary>
    /// Painel que toma a tela (fechadura, teclado, bilhete, objeto examinado, quadro): põe o jogo em
    /// <see cref="Ecos.Core.GameState.Investigating"/> (mundo parado, cursor livre) e devolve ao fechar.
    /// Só um painel por vez.
    /// </summary>
    public static class ModalPanel
    {
        public static object Owner { get; private set; }
        public static bool Open => Owner != null;

        public static bool TryOpen(object owner)
        {
            if (Owner != null && Owner != owner) return false;
            var gm = Ecos.Core.GameManager.Instance;
            if (gm != null && gm.State != Ecos.Core.GameState.Exploring) return false;
            Owner = owner;
            gm?.SetState(Ecos.Core.GameState.Investigating);
            return true;
        }

        public static void Close(object owner)
        {
            if (Owner != owner) return;
            Owner = null;
            var gm = Ecos.Core.GameManager.Instance;
            if (gm != null && gm.State == Ecos.Core.GameState.Investigating) gm.SetState(Ecos.Core.GameState.Exploring);
        }

        [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatic() => Owner = null;
    }
}
