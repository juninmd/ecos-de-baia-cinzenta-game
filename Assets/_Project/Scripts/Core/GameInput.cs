using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace Ecos.Core
{
    /// <summary>
    /// Leitura de input centralizada (Input System: teclado/mouse e gamepad).
    ///
    /// Teclado: WASD mover · mouse câmera · Espaço pular (perto de obstáculo: vault/escalar) · Shift: toque esquiva,
    /// segurar corre · Ctrl agachar (correndo: deslizar)
    /// · botão direito mirar · botão esquerdo atirar/golpear · X cobertura · G granada
    /// · Caps/Tab bullet time · I dossiê · C analgésico · B curativo.
    /// Gamepad: analógicos · A pular (perto de cobertura: encostar) · B: toque esquiva, segurar corre · L3 agachar
    /// · X atacar/atirar · Y contra-ataque · LB defender (LB + RB joga granada) · LT mirar
    /// · RT bullet time · direcional ← analgésico · → curativo.
    /// </summary>
    public static class GameInput
    {
        private static bool _rightTriggerWasDown;

        /// <summary>Até quanto tempo segurando Shift / B ainda conta como toque (esquiva).</summary>
        public const float TapTime = 0.2f;

        private static int _evadeFrame = -1;
        private static bool _evadeHeld, _evadeTap, _evadeDown;
        private static float _evadeDownAt;
        private static int _lookSkipFrames = 2;
        private static CursorLockMode _lastLock;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatic()
        {
            _rightTriggerWasDown = false;
            _evadeFrame = -1;
            _evadeHeld = _evadeTap = _evadeDown = false;
            _evadeDownAt = 0f;
            _lookSkipFrames = 2;
            _lastLock = CursorLockMode.None;
        }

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

        /// <summary>Pixels que o mouse andou neste quadro (já é por quadro: não multiplique pelo tempo).</summary>
        public static Vector2 LookMouse()
        {
            if (Mouse.current == null) return Vector2.zero;
            // Ao travar o cursor o primeiro delta vem gigante (o cursor "pula" para o centro): descarta.
            if (Cursor.lockState != _lastLock) { _lastLock = Cursor.lockState; _lookSkipFrames = 2; }
            if (_lookSkipFrames > 0) { _lookSkipFrames--; return Vector2.zero; }
            return Vector2.ClampMagnitude(Mouse.current.delta.ReadValue(), 400f);
        }

        /// <summary>Analógico direito, de -1 a 1 (vira graus por segundo na câmera).</summary>
        public static Vector2 LookStick() =>
            Gamepad.current != null ? Gamepad.current.rightStick.ReadValue() : Vector2.zero;

        /// <summary>Correr (segurar): Shift / B segurados. (Ctrl / L3 agora agacham.)</summary>
        public static bool Sprint()
        {
            TickEvade();
            return _evadeDown && Time.unscaledTime - _evadeDownAt >= TapTime;
        }

        /// <summary>Agachar / levantar: Ctrl / L3. Correndo, vira deslize de joelhos.</summary>
        public static bool CrouchPressed() =>
            Key(k => k.leftCtrlKey, false) || Key(k => k.rightCtrlKey, false) || Pad(g => g.leftStickButton, false);

        /// <summary>
        /// Shift / B: um botão, dois usos (como nos jogos de ação atuais).
        /// Toque rápido esquiva ao soltar; segurar corre. Atualiza uma vez por quadro.
        /// </summary>
        private static void TickEvade()
        {
            if (_evadeFrame == Time.frameCount) return;
            _evadeFrame = Time.frameCount;
            bool down = Key(k => k.leftShiftKey, true) || Pad(g => g.buttonEast, true);
            _evadeTap = false;
            if (down && !_evadeHeld) _evadeDownAt = Time.unscaledTime;
            if (!down && _evadeHeld && Time.unscaledTime - _evadeDownAt < TapTime) _evadeTap = true;
            _evadeHeld = down;
            _evadeDown = down;
        }

        // ---- Movimento ----

        /// <summary>Pular: Espaço / A.</summary>
        public static bool JumpPressed() =>
            Key(k => k.spaceKey, false) || Pad(g => g.buttonSouth, false);

        /// <summary>Segurar o pulo sobe mais alto; soltar cedo encurta o salto.</summary>
        public static bool JumpHeld() =>
            Key(k => k.spaceKey, true) || Pad(g => g.buttonSouth, true);

        /// <summary>Esquivar (rolamento com invencibilidade): toque em Shift / B.</summary>
        public static bool DodgePressed()
        {
            TickEvade();
            return _evadeTap;
        }

        /// <summary>Shift / B apertado neste quadro (o mergulho mirando sai na hora, sem esperar soltar).</summary>
        public static bool EvadePressedNow() =>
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

        /// <summary>
        /// Entrar/sair da cobertura: X no teclado; no controle, **A perto de cobertura** (é o mapeamento
        /// do Max Payne 3: o mesmo botão pula no aberto e encosta no obstáculo). Quem decide se há
        /// cobertura é o <see cref="Ecos.Player.PlayerCover"/>; o pulo é suprimido nesse caso.
        /// </summary>
        public static bool CoverPressed() =>
            Key(k => k.xKey, false) || Pad(g => g.buttonSouth, false);

        /// <summary>
        /// Granada: G no teclado; no controle, **segurar LB (defesa) e apertar RB (golpe forte)**.
        /// Enquanto defende, o RB não tem outro uso, então o botão composto fica livre.
        /// </summary>
        public static bool GrenadePressed() =>
            Key(k => k.gKey, false)
            || (Pad(g => g.leftShoulder, true) && Pad(g => g.rightShoulder, false));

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
