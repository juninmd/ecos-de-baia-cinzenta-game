using UnityEngine;

namespace Ecos.Core
{
    /// <summary>
    /// Dono único de Time.timeScale. Pausa e Foco (câmera lenta) passam por aqui
    /// para não brigarem entre si. Também ajusta fixedDeltaTime para a física não "travar".
    /// </summary>
    public class TimeController : MonoBehaviour
    {
        public static TimeController Instance { get; private set; }

        private float _baseFixedDelta;
        private bool _paused;
        private float _focusScale = 1f;

        public bool Paused => _paused;
        public bool InFocus => _focusScale < 1f;
        public float FocusScale => _focusScale;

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

        private void Apply()
        {
            float scale = TimeMath.EffectiveScale(_paused, _focusScale);
            Time.timeScale = scale;
            Time.fixedDeltaTime = TimeMath.FixedDelta(_baseFixedDelta, scale);
        }
    }

    /// <summary>Contas puras do tempo, testáveis fora do Play.</summary>
    public static class TimeMath
    {
        public static float EffectiveScale(bool paused, float focusScale) => paused ? 0f : Mathf.Clamp01(focusScale);

        public static float FixedDelta(float baseFixedDelta, float scale) =>
            scale <= 0f ? baseFixedDelta : baseFixedDelta * scale;
    }
}
