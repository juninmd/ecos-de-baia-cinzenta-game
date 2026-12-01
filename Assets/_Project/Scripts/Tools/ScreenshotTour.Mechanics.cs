using System.Collections;
using Ecos.Combat;
using UnityEngine;

namespace Ecos.Tools
{
    /// <summary>Parte do tour que demonstra as mecânicas de movimento e tiro.</summary>
    public partial class ScreenshotTour
    {
        /// <summary>Demonstra e fotografa pulo, esquiva, mira, tiro e bullet time.</summary>
        private IEnumerator ShotMechanics()
        {
            var melee = _player.GetComponent<MeleeCombat>();
            var pistol = _player.GetComponent<Arsenal>();
            var focus = _player.GetComponent<FocusAbility>();

            _player.Teleport(new Vector3(0f, 1f, 2.5f), Quaternion.identity);
            yield return Wait(0.4f);

            _player.RequestJump();
            yield return Wait(0.22f);
            yield return Shot("pulo");
            yield return Until(() => _player.IsGrounded, 3f);
            yield return Wait(0.2f);

            if (melee != null) melee.RequestDodge(Vector3.right);
            yield return Wait(0.16f);
            yield return Shot("esquiva");
            yield return Wait(0.5f);

            if (pistol != null)
            {
                pistol.ForceAim = true;
                yield return Wait(0.45f);
                yield return Shot("mira");
                pistol.Fire();
                yield return Wait(0.02f);
                yield return Shot("tiro");
            }

            if (focus != null)
            {
                focus.Meter.Add(10f);
                focus.SetWanted(true);
                yield return Wait(0.45f);
                yield return Shot("bullet_time");
                if (pistol != null)
                {
                    pistol.Fire();
                    yield return Wait(0.02f);
                    yield return Shot("tiro_no_tempo");
                }
            }

            if (pistol != null && melee != null)
            {
                melee.RequestDodge(Vector3.right); // shootdodge: mergulha sem soltar a mira
                yield return Wait(0.2f);
                yield return Shot("mergulho");
                yield return Wait(0.4f);
                pistol.ForceAim = false;
            }
            if (focus != null) focus.SetWanted(false);
            yield return Wait(0.3f);
        }
    }
}
