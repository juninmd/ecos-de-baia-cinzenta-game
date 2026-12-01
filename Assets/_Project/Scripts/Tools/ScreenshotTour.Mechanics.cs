using System.Collections;
using Ecos.Combat;
using Ecos.Player;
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
                Debug.Log($"[Audio] tom {Ecos.Fx.SlowMotionAudio.Multiplier:0.00} com tempo {Time.timeScale:0.00}");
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
            yield return Wait(0.1f);

            // Cobertura: encosta no contêiner e atira às cegas por cima.
            var cover = _player.GetComponent<PlayerCover>();
            if (cover != null)
            {
                _player.Teleport(new Vector3(-9.4f, 1f, 2.5f), Quaternion.LookRotation(Vector3.left));
                yield return Wait(0.3f);
                if (cover.TryEnter())
                {
                    yield return Wait(0.45f);
                    yield return Shot("cobertura");
                    if (pistol != null) pistol.ForceFireRequested = true;
                    yield return Wait(0.16f);
                    yield return Shot("tiro_cegas");
                    cover.Exit();
                }

                // Granada: o aviso, a saída forçada da cobertura e o estouro.
                _player.Teleport(new Vector3(-9.4f, 1f, 2.5f), Quaternion.LookRotation(Vector3.left));
                yield return Wait(0.25f);
                bool inCover = cover.TryEnter();
                Debug.Log($"[Tour] cobertura antes da granada: {inCover}");
                yield return Wait(0.2f);
                Grenade.ThrowAt(_player.transform.position + new Vector3(2.6f, 2.4f, 1.6f),
                    _player.transform.position, 1.1f, 2.4f, null, Team.Enemy);
                yield return Wait(1.3f);
                Debug.Log($"[Tour] granada: {Grenade.Live.Count} viva(s), cobertura {cover.InCover}");
                yield return Shot("granada_aviso");
                yield return Wait(1.05f);
                yield return Shot("granada_estouro");
                cover.Exit();
            }
            if (focus != null) focus.SetWanted(false);
            yield return Wait(0.3f);
        }
    }
}
