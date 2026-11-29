using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Ecos.Core
{
    /// <summary>
    /// Leitura de input centralizada. Funciona com o Input System (teclado/mouse e gamepad)
    /// e cai para o Input Manager antigo se o novo não estiver ativo.
    /// Trocar por um .inputactions quando os controles estabilizarem.
    /// </summary>
    public static class GameInput
    {
        public static Vector2 Move()
        {
#if ENABLE_INPUT_SYSTEM
            Vector2 v = Vector2.zero;
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) v.y += 1;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) v.y -= 1;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) v.x += 1;
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) v.x -= 1;
            }
            if (Gamepad.current != null) v += Gamepad.current.leftStick.ReadValue();
            return Vector2.ClampMagnitude(v, 1f);
#else
            return Vector2.ClampMagnitude(new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical")), 1f);
#endif
        }

        public static Vector2 Look()
        {
#if ENABLE_INPUT_SYSTEM
            Vector2 v = Mouse.current != null ? Mouse.current.delta.ReadValue() * 0.1f : Vector2.zero;
            if (Gamepad.current != null) v += Gamepad.current.rightStick.ReadValue() * 2f;
            return v;
#else
            return new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y"));
#endif
        }

        public static bool Sprint()
        {
#if ENABLE_INPUT_SYSTEM
            return (Keyboard.current?.leftShiftKey.isPressed ?? false)
                || (Gamepad.current?.leftStickButton.isPressed ?? false);
#else
            return Input.GetKey(KeyCode.LeftShift);
#endif
        }

        public static bool InteractPressed()
        {
#if ENABLE_INPUT_SYSTEM
            return (Keyboard.current?.eKey.wasPressedThisFrame ?? false)
                || (Gamepad.current?.buttonSouth.wasPressedThisFrame ?? false);
#else
            return Input.GetKeyDown(KeyCode.E);
#endif
        }

        public static bool PausePressed()
        {
#if ENABLE_INPUT_SYSTEM
            return (Keyboard.current?.escapeKey.wasPressedThisFrame ?? false)
                || (Gamepad.current?.startButton.wasPressedThisFrame ?? false);
#else
            return Input.GetKeyDown(KeyCode.Escape);
#endif
        }
    }
}
