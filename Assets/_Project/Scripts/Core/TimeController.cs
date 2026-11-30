using UnityEngine;

namespace Ecos.Core
{
    /// <summary>
    /// Dono único de Time.timeScale. Pausa, Foco (câmera lenta) e hitstop passam por aqui
    /// para não brigarem entre si. Também ajusta fixedDeltaTime para a física não "travar".
    /// </summary>
    public class TimeController : MonoBehaviour
    {
        public static TimeController Instance { get; private set; }

        private float _baseFixedDelta;
        private bool _paused;
        private float _focusScale = 1f;

        private float _hitStopScale = 1f;
        private float _hitStopUntil;
        private float _hitStopRecover = 9f;

        public bool Paused => _paused;
        public bool InFocus => _focusScale < 1f;
        public float FocusScale => _focusScale;
        public bool InHitStop => _hitStopScale < 1f;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(this); return; }
            Instance = this;
            _baseFixedDelta = Time.fixedDeltaTime;
        }

        private void OnDestroy()
        {
            if (Instance != this) return;
            Time.timeScale = 1f;
            Time.fixedDeltaTime = _baseFixedDelta;
        }

        private void Update()
        {
            if (_hitStopScale >= 1f) return;
            if (Time.unscaledTime < _hitStopUntil) return;
            _hitStopScale = Mathf.MoveTowards(_hitStopScale, 1f, Time.unscaledDeltaTime * _hitStopRecover);
            Apply();
        }

        public void SetPaused(bool paused)
        {
            _paused = paused;
            Apply();
        }

        /// <summary>1 = normal; 0.3 = Foco.</summary>
        public void SetFocus(float scale)
        {
            _focusScale = Mathf.Clamp(scale, 0.05f, 1f);
            Apply();
        }

        /// <summary>
        /// Congela o mundo por um instante ao acertar um golpe pesado. O tempo real continua
        /// correndo, então o hitstop sempre termina, mesmo em pausa ou no Foco.
        /// </summary>
        public void HitStop(float seconds, float scale = 0.05f)
        {
            if (seconds <= 0f) return;
            _hitStopUntil = Mathf.Max(_hitStopUntil, Time.unscaledTime + seconds);
            _hitStopScale = Mathf.Min(_hitStopScale, Mathf.Clamp(scale, 0.02f, 1f));
            Apply();
        }

        private void Apply()
        {
            float scale = TimeMath.EffectiveScale(_paused, _focusScale, _hitStopScale);
            Time.timeScale = scale;
            Time.fixedDeltaTime = TimeMath.FixedDelta(_baseFixedDelta, scale);
        }
    }

    /// <summary>Contas puras do tempo, testáveis fora do Play.</summary>
    public static class TimeMath
    {
        public static float EffectiveScale(bool paused, float focusScale) => EffectiveScale(paused, focusScale, 1f);

        public static float EffectiveScale(bool paused, float focusScale, float hitStopScale) =>
            paused ? 0f : Mathf.Clamp01(focusScale) * Mathf.Clamp01(hitStopScale);

        public static float FixedDelta(float baseFixedDelta, float scale) =>
            scale <= 0f ? baseFixedDelta : baseFixedDelta * scale;
    }
}
