using UnityEngine.InputSystem;

namespace Ecos.Weapons
{
    /// <summary>
    /// Teclas novas das armas, separadas do <see cref="Ecos.Core.GameInput"/> e do <see cref="Ecos.Gameplay.GameplayInput"/>
    /// sem colisão: 4 a 9: armas extras · H: última arma · M (ou LT + direcional ↑): modo de tiro ·
    /// P: próxima skin (sem mirar) · Y (segurar): inspecionar a arma.
    /// </summary>
    public static class WeaponInput
    {
        public static bool SlotPressed(int slot)
        {
            var kb = Keyboard.current;
            if (kb == null) return false;
            return slot switch
            {
                3 => kb.digit4Key.wasPressedThisFrame,
                4 => kb.digit5Key.wasPressedThisFrame,
                5 => kb.digit6Key.wasPressedThisFrame,
                6 => kb.digit7Key.wasPressedThisFrame,
                7 => kb.digit8Key.wasPressedThisFrame,
                8 => kb.digit9Key.wasPressedThisFrame,
                _ => false
            };
        }

        public static bool QuickSwapPressed() => Keyboard.current?.hKey.wasPressedThisFrame ?? false;

        // No controle, direcional ↑ solto examina/interage; segurando LT (mirando), troca o modo de tiro.
        public static bool FireModePressed()
        {
            if (Keyboard.current?.mKey.wasPressedThisFrame ?? false) return true;
            var pad = Gamepad.current;
            return pad != null && pad.leftTrigger.ReadValue() > 0.5f && pad.dpad.up.wasPressedThisFrame;
        }

        public static bool SkinCyclePressed() => Keyboard.current?.pKey.wasPressedThisFrame ?? false;

        public static bool InspectHeld() => Keyboard.current?.yKey.isPressed ?? false;
    }
}
