using UnityEngine.InputSystem;

namespace Ecos.Weapons
{
    /// <summary>
    /// Teclas novas das armas, separadas do <see cref="Ecos.Core.GameInput"/> para não brigar com outros sistemas.
    /// 4 a 9: armas extras · Z: última arma · T / direcional para cima: modo de tiro ·
    /// K: próxima skin (sem mirar) · J (segurar): inspecionar a arma.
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

        // No controle o direcional já tem dono (baixo recarrega, lados curam): só o "cima" estava livre.
        public static bool QuickSwapPressed() => Keyboard.current?.zKey.wasPressedThisFrame ?? false;

        public static bool FireModePressed() =>
            (Keyboard.current?.tKey.wasPressedThisFrame ?? false) || (Gamepad.current?.dpad.up.wasPressedThisFrame ?? false);

        public static bool SkinCyclePressed() => Keyboard.current?.kKey.wasPressedThisFrame ?? false;

        public static bool InspectHeld() => Keyboard.current?.jKey.isPressed ?? false;
    }
}
