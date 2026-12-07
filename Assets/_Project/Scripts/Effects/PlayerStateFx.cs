using Ecos.Combat;
using Ecos.Core;
using UnityEngine;

namespace Ecos.Effects
{
    /// <summary>
    /// Efeitos do corpo do Gabo: coração batendo com pouca vida (mais rápido e alto perto da morte),
    /// sopro de entrada/saída do Foco (bullet time), FOV fechando no golpe recebido e baque surdo
    /// ao cair. O HUD já cuida da vinheta vermelha; aqui é o som e a câmera.
    /// </summary>
    [RequireComponent(typeof(Health))]
    public class PlayerStateFx : MonoBehaviour
    {
        private Health _health;
        private FocusAbility _focus;
        private float _nextBeat;
        private bool _wasFocus;

        private void Awake()
        {
            _health = GetComponent<Health>();
            _focus = GetComponent<FocusAbility>();
        }

        private void OnEnable() => _health.Damaged += OnDamaged;
        private void OnDisable() => _health.Damaged -= OnDamaged;

        private void OnDamaged(DamageInfo info, float dealt)
        {
            if (dealt <= 0f) return;
            float k = Mathf.Clamp01(dealt / 30f);
            CameraFovPunch.Punch(-1.2f - 1.5f * k);
        }

        private void Update()
        {
            bool paused = TimeController.Instance != null && TimeController.Instance.Paused;
            if (paused) return;

            if (!_health.IsDead)
            {
                float fraction = _health.Pool.Normalized;
                float interval = EffectsMath.HeartbeatInterval(fraction);
                if (interval > 0f && Time.unscaledTime >= _nextBeat)
                {
                    _nextBeat = Time.unscaledTime + interval;
                    SynthBank.Play2D(SynthSound.Heartbeat, EffectsMath.HeartbeatVolume(fraction));
                }
            }

            bool focus = _focus != null && _focus.Active;
            if (focus != _wasFocus)
            {
                SynthBank.Play2D(focus ? SynthSound.FocusIn : SynthSound.FocusOut, 0.6f);
                if (focus) CameraFovPunch.Punch(-1.5f);
                _wasFocus = focus;
            }
        }
    }
}
