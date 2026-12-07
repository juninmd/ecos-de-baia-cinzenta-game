using Ecos.Combat;
using UnityEngine;

namespace Ecos.Effects
{
    /// <summary>
    /// Liga o <see cref="Arsenal"/> do Gabo aos efeitos novos sem mexer nele: ouve o evento
    /// <see cref="Arsenal.Shot"/> e solta clarão, cápsula, fumaça do cano quente, eco do beco,
    /// soco de FOV e a bala visível do bullet time.
    /// </summary>
    [RequireComponent(typeof(Arsenal))]
    public class WeaponFxDriver : MonoBehaviour
    {
        [SerializeField] private float heatPerShot = 0.35f;
        [SerializeField] private float coolPerSecond = 0.6f;

        private Arsenal _arsenal;
        private float _heat;
        private float _nextWisp;
        private float _pendingShellAt = -1f;
        private Vector3 _pendingRight, _pendingUp;

        private void Awake() => _arsenal = GetComponent<Arsenal>();
        private void OnEnable() { if (_arsenal != null) _arsenal.Shot += OnShot; }
        private void OnDisable() { if (_arsenal != null) _arsenal.Shot -= OnShot; }

        /// <summary>Mesmo ponto do cano que o Arsenal usa no clarão dele (mão direita, altura do ombro).</summary>
        private Vector3 Muzzle => transform.position + Vector3.up * 1.35f + transform.forward * 0.45f + transform.right * 0.18f;

        private void OnShot(Vector3 end, bool hitSomeone)
        {
            var weapon = _arsenal.Current;
            bool shotgun = weapon != null && weapon.pellets > 1;
            float power = weapon != null ? Mathf.Clamp(weapon.shake / 0.045f, 0.6f, 2.2f) : 1f;
            Vector3 muzzle = Muzzle;
            Vector3 forward = (end - muzzle).sqrMagnitude > 0.01f ? (end - muzzle).normalized : transform.forward;

            MuzzleFx.Flash(muzzle, forward, shotgun ? 1.6f : Mathf.Lerp(0.9f, 1.3f, power - 1f), false);

            // Pistola cospe a cápsula na hora; a escopeta só quando o Gabo bombeia.
            if (shotgun) { _pendingShellAt = Time.time + 0.32f; _pendingRight = transform.right; _pendingUp = transform.up; }
            else ShellCasings.Eject(muzzle - forward * 0.12f + transform.up * 0.03f, transform.right, transform.up, false);

            _heat = EffectsMath.BarrelHeat(_heat, heatPerShot * (shotgun ? 2f : 1f), coolPerSecond, 0f, true);
            CameraFovPunch.Punch(0.35f * power);
            GunTail(muzzle, power);
            SlowBullets.Fire(muzzle, end);
        }

        private void Update()
        {
            _heat = EffectsMath.BarrelHeat(_heat, 0f, coolPerSecond, Time.deltaTime, false);
            if (_heat > 1f && Time.time >= _nextWisp)
            {
                _nextWisp = Time.time + Mathf.Lerp(0.25f, 0.08f, (_heat - 1f) / 2f);
                MuzzleFx.BarrelSmoke(Muzzle, _heat);
            }
            if (_pendingShellAt > 0f && Time.time >= _pendingShellAt)
            {
                _pendingShellAt = -1f;
                ShellCasings.Eject(Muzzle - transform.forward * 0.25f, _pendingRight, _pendingUp, true);
                SynthBank.PlayAt(SynthSound.DryClick, Muzzle, 0.35f, 0.05f, 10f);
            }
        }

        /// <summary>
        /// Eco do tiro: no beco aberto é longo e baixo; embaixo de teto (galpão) volta mais forte.
        /// Um raycast para cima decide.
        /// </summary>
        private static void GunTail(Vector3 muzzle, float power)
        {
            bool roofed = Physics.Raycast(muzzle, Vector3.up, 12f, ~0, QueryTriggerInteraction.Ignore);
            SynthBank.PlayAt(SynthSound.GunTail, muzzle + Vector3.up * 2f, (roofed ? 0.5f : 0.32f) * Mathf.Min(1.3f, power), 0.06f, 60f);
        }
    }
}
