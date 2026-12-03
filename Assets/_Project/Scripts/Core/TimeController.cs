using UnityEngine;

namespace Ecos.Core
{
    /// <summary>
    /// Dono único de Time.timeScale. Pausa, Foco (bullet time), hit-stop e a câmera lenta
    /// do golpe final passam por aqui para não brigarem entre si. Também ajusta
    /// fixedDeltaTime para a física não "travar".
    /// </summary>
    public class TimeController : MonoBehaviour
    {
        public static TimeController Instance { get; private set; }

        private float _baseFixedDelta;
        private bool _paused;
        private float _focusScale = 1f;
        private float _hitStopScale = 1f, _hitStopUntil;
        private float _slowScale = 1f, _slowStart, _slowUntil;
        private float _slowTarget = 1f;
        private float _cinematicScale = 1f;

        public bool Paused => _paused;
        public bool InFocus => _focusScale < 1f;
        public float FocusScale => _focusScale;
        public bool InHitStop => _hitStopScale < 1f;

        /// <summary>Verdadeiro durante a câmera lenta do golpe final ou de uma queda.</summary>
        public bool InSlowMotion => _slowScale < 1f || _cinematicScale < 1f;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(this); return; }
            Instance = this;
            _baseFixedDelta = Time.fixedDeltaTime;
        }

        private void OnDestroy()
        {
            if (Instance != this) return;
            Instance = null; // mesma invariante dos outros singletons: não sobra referência morta
            Time.timeScale = 1f;
            Time.fixedDeltaTime = _baseFixedDelta;
        }

        public void SetPaused(bool paused)
        {
            _paused = paused;
            Apply();
        }

        /// <summary>1 = normal; 0.3 = bullet time do Gabo.</summary>
        public void SetFocus(float scale)
        {
            _focusScale = Mathf.Clamp(scale, 0.05f, 1f);
            Apply();
        }

        /// <summary>Congela quase tudo por um instante (impacto). Tempo real, em segundos.</summary>
        public void HitStop(float scale, float realSeconds)
        {
            float now = Time.unscaledTime;
            _hitStopScale = now < _hitStopUntil ? Mathf.Min(_hitStopScale, scale) : scale;
            _hitStopUntil = Mathf.Max(_hitStopUntil, now + realSeconds);
            Apply();
        }

        /// <summary>
        /// Câmera lenta que fica ligada até ser limpa (queda do Último Recurso, tensão de duelo).
        /// Ao contrário de <see cref="SlowMotion"/>, não tem relógio próprio: quem manda é o chamador.
        /// </summary>
        public void SetCinematicSlow(float scale)
        {
            _cinematicScale = Mathf.Clamp(scale, 0.05f, 1f);
            Apply();
        }

        public void ClearCinematicSlow()
        {
            if (_cinematicScale >= 1f) return;
            _cinematicScale = 1f;
            Apply();
        }

        /// <summary>Câmera lenta que volta suave ao normal no fim (golpe final).</summary>
        public void SlowMotion(float scale, float realSeconds)
        {
            _slowStart = Time.unscaledTime;
            _slowUntil = _slowStart + realSeconds;
            _slowScale = Mathf.Clamp(scale, 0.05f, 1f);
            _slowTarget = _slowScale;
            Apply();
        }

        private void Update()
        {
            float now = Time.unscaledTime;
            bool changed = false;
            if (_hitStopScale < 1f && now >= _hitStopUntil) { _hitStopScale = 1f; changed = true; }
            if (_slowUntil > 0f)
            {
                _slowScale = TimeMath.EaseBack(_slowTarget, now - _slowStart, _slowUntil - _slowStart);
                if (now >= _slowUntil) { _slowScale = 1f; _slowUntil = 0f; }
                changed = true;
            }
            if (changed) Apply();
        }

        private void Apply()
        {
            float scale = TimeMath.EffectiveScale(_paused, _focusScale, _hitStopScale * _slowScale * _cinematicScale);
            Time.timeScale = scale;
            Time.fixedDeltaTime = TimeMath.FixedDelta(_baseFixedDelta, scale);
        }
    }

    /// <summary>Contas puras do tempo, testáveis fora do Play.</summary>
    public static class TimeMath
    {
        public static float EffectiveScale(bool paused, float focusScale) => EffectiveScale(paused, focusScale, 1f);

        /// <summary>Foco × impacto (hit-stop, câmera lenta). Nunca chega a zero fora da pausa.</summary>
        public static float EffectiveScale(bool paused, float focusScale, float impactScale) =>
            paused ? 0f : Mathf.Clamp(focusScale * impactScale, 0.01f, 1f);

        /// <summary>Fica em <paramref name="target"/> e, na parte final, volta suave para 1.</summary>
        public static float EaseBack(float target, float elapsed, float duration, float easeFraction = 0.35f)
        {
            if (duration <= 0f || elapsed >= duration) return 1f;
            float easeStart = duration * (1f - easeFraction);
            if (elapsed <= easeStart) return target;
            float t = (elapsed - easeStart) / (duration * easeFraction);
            return Mathf.Lerp(target, 1f, t * t * (3f - 2f * t));
        }

        public static float FixedDelta(float baseFixedDelta, float scale) =>
            scale <= 0f ? baseFixedDelta : baseFixedDelta * scale;
    }
}
