using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace Ecos.Core
{
    /// <summary>
    /// Leitura de input centralizada. Funciona com o Input System (teclado/mouse e gamepad)
    /// O projeto usa só o Input System (activeInputHandler = 1).
    /// Trocar por um .inputactions quando os controles estabilizarem.
    /// </summary>
    public static class GameInput
    {
        public static Vector2 Move()
        {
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
        }

        public static Vector2 Look()
        {
            Vector2 v = Mouse.current != null ? Mouse.current.delta.ReadValue() * 0.1f : Vector2.zero;
            if (Gamepad.current != null) v += Gamepad.current.rightStick.ReadValue() * 2f;
            return v;
        }

        public static bool Sprint()
        {
            return (Keyboard.current?.leftShiftKey.isPressed ?? false)
                || (Gamepad.current?.leftStickButton.isPressed ?? false);
        }

        public static bool InteractPressed()
        {
            return (Keyboard.current?.eKey.wasPressedThisFrame ?? false)
                || (Gamepad.current?.buttonSouth.wasPressedThisFrame ?? false);
        }

        public static bool PausePressed()
        {
            return (Keyboard.current?.escapeKey.wasPressedThisFrame ?? false)
                || (Gamepad.current?.startButton.wasPressedThisFrame ?? false);
        }

        // ---- Combate e investigação (ver tabela de controles no README) ----

        private static bool Key(System.Func<Keyboard, KeyControl> k, bool held) =>
            Keyboard.current != null && (held ? k(Keyboard.current).isPressed : k(Keyboard.current).wasPressedThisFrame);

        private static bool Pad(System.Func<Gamepad, ButtonControl> b, bool held) =>
            Gamepad.current != null && (held ? b(Gamepad.current).isPressed : b(Gamepad.current).wasPressedThisFrame);

        private static bool MouseBtn(System.Func<Mouse, ButtonControl> b, bool held) =>
            Mouse.current != null && (held ? b(Mouse.current).isPressed : b(Mouse.current).wasPressedThisFrame);

        /// <summary>Golpe leve: botão esquerdo do mouse / X (Oeste).</summary>
        public static bool LightAttackPressed() =>
            MouseBtn(m => m.leftButton, false) || Pad(g => g.buttonWest, false);

        /// <summary>Golpe forte: F / RB.</summary>
        public static bool HeavyAttackPressed() =>
            Key(k => k.fKey, false) || Pad(g => g.rightShoulder, false);

        /// <summary>Contra-ataque: botão direito do mouse / Y (Norte).</summary>
        public static bool CounterPressed() =>
            MouseBtn(m => m.rightButton, false) || Pad(g => g.buttonNorth, false);

        /// <summary>Esquiva: Espaço / B (Leste).</summary>
        public static bool DodgePressed() =>
            Key(k => k.spaceKey, false) || Pad(g => g.buttonEast, false);

        /// <summary>Defesa (segurar): Q / LB.</summary>
        public static bool BlockHeld() =>
            Key(k => k.qKey, true) || Pad(g => g.leftShoulder, true);

        /// <summary>Travar alvo: botão do meio / R3.</summary>
        public static bool LockOnPressed() =>
            MouseBtn(m => m.middleButton, false) || Pad(g => g.rightStickButton, false);

        /// <summary>Foco (câmera lenta, segurar): V / LT.</summary>
        public static bool FocusHeld() =>
            Key(k => k.vKey, true) || (Gamepad.current != null && Gamepad.current.leftTrigger.ReadValue() > 0.5f);

        /// <summary>Abrir o dossiê: Tab / Select.</summary>
        public static bool CaseFilePressed() =>
            Key(k => k.tabKey, false) || Pad(g => g.selectButton, false);

        /// <summary>Pular cutscene: Enter / Espaço / Start.</summary>
        public static bool SkipPressed() =>
            Key(k => k.enterKey, false) || Key(k => k.spaceKey, false) || Pad(g => g.startButton, false);

        /// <summary>Sair (tela final): Esc / Select.</summary>
        public static bool QuitPressed() =>
            Key(k => k.escapeKey, false) || Pad(g => g.selectButton, false);

        /// <summary>Voltar ao checkpoint após morrer: R / A (Sul).</summary>
        public static bool RetryPressed() =>
            Key(k => k.rKey, false) || Pad(g => g.buttonSouth, false);
    }
}
