using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace Ecos.Core
{
    /// <summary>
    /// Leitura de input centralizada (Input System: teclado/mouse e gamepad).
    ///
    /// Teclado: WASD mover · mouse câmera · Espaço pular · Shift esquivar · Ctrl correr
    /// · botão direito mirar · botão esquerdo atirar/golpear · Tab bullet time · I dossiê
    /// · C analgésico · B curativo.
    /// Gamepad: analógicos · A pular · B esquivar · X atacar/atirar · LT mirar · RT bullet time
    /// · direcional ← analgésico · → curativo.
    /// </summary>
    public static class GameInput
    {
        private static bool _rightTriggerWasDown;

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
            // Warp do cursor ao travar o mouse pode vir gigante: limita para a câmera não dar um giro.
            if (v.magnitude > 2.5f) v = v.normalized * 2.5f;
            if (Gamepad.current != null) v += Gamepad.current.rightStick.ReadValue() * 2f;
            return v;
        }

        /// <summary>Correr (segurar): Ctrl / L3. Shift ficou livre para a esquiva.</summary>
        public static bool Sprint() =>
            (Keyboard.current?.leftCtrlKey.isPressed ?? false)
            || (Gamepad.current?.leftStickButton.isPressed ?? false);

        // ---- Movimento ----

        /// <summary>Pular: Espaço / A.</summary>
        public static bool JumpPressed() =>
            Key(k => k.spaceKey, false) || Pad(g => g.buttonSouth, false);

        /// <summary>Segurar o pulo sobe mais alto; soltar cedo encurta o salto.</summary>
        public static bool JumpHeld() =>
            Key(k => k.spaceKey, true) || Pad(g => g.buttonSouth, true);

        /// <summary>Esquivar (rolamento com invencibilidade): Shift / B.</summary>
        public static bool DodgePressed() =>
            Key(k => k.leftShiftKey, false) || Pad(g => g.buttonEast, false);

        // ---- Combate ----

        /// <summary>Mirar a pistola (segurar): botão direito / LT.</summary>
        public static bool AimHeld() =>
            MouseBtn(m => m.rightButton, true) || LeftTrigger(0.5f);

        /// <summary>Atirar quando mirando, golpe leve quando não: botão esquerdo / X.</summary>
        public static bool LightAttackPressed() =>
            MouseBtn(m => m.leftButton, false) || Pad(g => g.buttonWest, false);

        /// <summary>Segurar o botão de ataque (submetralhadora automática).</summary>
        public static bool LightAttackHeld() =>
            MouseBtn(m => m.leftButton, true) || Pad(g => g.buttonWest, true);

        /// <summary>Escolhe a arma pelo número (1, 2, 3).</summary>
        public static bool WeaponSlotPressed(int slot)
        {
            var kb = Keyboard.current;
            if (kb == null) return false;
            return slot switch
            {
                0 => kb.digit1Key.wasPressedThisFrame,
                1 => kb.digit2Key.wasPressedThisFrame,
                2 => kb.digit3Key.wasPressedThisFrame,
                _ => false
            };
        }

        /// <summary>Próxima arma: roda do mouse.</summary>
        public static bool WeaponCyclePressed() =>
            Mouse.current != null && Mathf.Abs(Mouse.current.scroll.ReadValue().y) > 0.1f;

        /// <summary>Golpe forte: F / RB.</summary>
        public static bool HeavyAttackPressed() =>
            Key(k => k.fKey, false) || Pad(g => g.rightShoulder, false);

        /// <summary>Contra-ataque no aviso amarelo: V / Y.</summary>
        public static bool CounterPressed() =>
            Key(k => k.vKey, false) || Pad(g => g.buttonNorth, false);

        /// <summary>Defender (segurar): Q / LB.</summary>
        public static bool BlockHeld() =>
            Key(k => k.qKey, true) || Pad(g => g.leftShoulder, true);

        /// <summary>Recarregar a pistola: R / direcional para baixo.</summary>
        public static bool ReloadPressed() =>
            Key(k => k.rKey, false) || (Gamepad.current?.dpad.down.wasPressedThisFrame ?? false);

        /// <summary>Tomar analgésico (cura aos poucos): C / direcional para a esquerda.</summary>
        public static bool PainkillerPressed() =>
            Key(k => k.cKey, false) || (Gamepad.current?.dpad.left.wasPressedThisFrame ?? false);

        /// <summary>Aplicar curativo (estanca o sangramento): B / direcional para a direita.</summary>
        public static bool BandagePressed() =>
            Key(k => k.bKey, false) || (Gamepad.current?.dpad.right.wasPressedThisFrame ?? false);

        /// <summary>Travar alvo: botão do meio / R3.</summary>
        public static bool LockOnPressed() =>
            MouseBtn(m => m.middleButton, false) || Pad(g => g.rightStickButton, false);

        // ---- Tempo, investigação e telas ----

        /// <summary>Bullet time (liga/desliga): Tab / RT.</summary>
        public static bool FocusPressed()
        {
            if (Keyboard.current?.capsLockKey.wasPressedThisFrame ?? false) return true;
            if (Keyboard.current?.tabKey.wasPressedThisFrame ?? false) return true;
            if (Gamepad.current == null) return false;
            bool down = Gamepad.current.rightTrigger.ReadValue() > 0.5f;
            bool pressed = down && !_rightTriggerWasDown;
            _rightTriggerWasDown = down;
            return pressed;
        }

        /// <summary>Examinar / falar: E / direcional para cima.</summary>
        public static bool InteractPressed() =>
            Key(k => k.eKey, false) || (Gamepad.current?.dpad.up.wasPressedThisFrame ?? false);

        /// <summary>Avançar a conversa: E, Enter, Espaço ou clique / A.</summary>
        public static bool DialogueAdvancePressed() =>
            Key(k => k.eKey, false) || Key(k => k.enterKey, false) || Key(k => k.spaceKey, false)
            || MouseBtn(m => m.leftButton, false) || Pad(g => g.buttonSouth, false);

        /// <summary>Abrir o dossiê: I / Select.</summary>
        public static bool CaseFilePressed() =>
            Key(k => k.iKey, false) || Pad(g => g.selectButton, false);

        public static bool PausePressed() =>
            Key(k => k.escapeKey, false) || Pad(g => g.startButton, false);

        /// <summary>Pular cutscene: Enter / Start (Espaço agora é o pulo).</summary>
        public static bool SkipPressed() =>
            Key(k => k.enterKey, false) || Pad(g => g.startButton, false);

        /// <summary>Sair (tela final): Esc / Select.</summary>
        public static bool QuitPressed() =>
            Key(k => k.escapeKey, false) || Pad(g => g.selectButton, false);

        /// <summary>Voltar ao checkpoint após morrer: R / A (Sul).</summary>
        public static bool RetryPressed() =>
            Key(k => k.rKey, false) || Pad(g => g.buttonSouth, false);

        // ---- utilidades ----

        private static bool Key(System.Func<Keyboard, KeyControl> k, bool held) =>
            Keyboard.current != null && (held ? k(Keyboard.current).isPressed : k(Keyboard.current).wasPressedThisFrame);

        private static bool Pad(System.Func<Gamepad, ButtonControl> b, bool held) =>
            Gamepad.current != null && (held ? b(Gamepad.current).isPressed : b(Gamepad.current).wasPressedThisFrame);

        private static bool MouseBtn(System.Func<Mouse, ButtonControl> b, bool held) =>
            Mouse.current != null && (held ? b(Mouse.current).isPressed : b(Mouse.current).wasPressedThisFrame);

        private static bool LeftTrigger(float threshold) =>
            Gamepad.current != null && Gamepad.current.leftTrigger.ReadValue() > threshold;
    }
}
