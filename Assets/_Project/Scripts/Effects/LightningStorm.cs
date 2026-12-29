using UnityEngine;

namespace Ecos.Effects
{
    /// <summary>
    /// Relâmpagos: a lua pisca forte uma ou duas vezes, o ambiente clareia, e o trovão vem depois
    /// pelo atraso do som (distância / 343 m/s). Raro o bastante para assustar sempre.
    /// </summary>
    public class LightningStorm : MonoBehaviour
    {
        [SerializeField] private Light moon;
        [SerializeField] private Vector2 gapSeconds = new(18f, 45f);
        [SerializeField] private float flashIntensity = 5f;

        private float _baseIntensity;
        private Color _baseAmbient;
        private float _next;
        private float _flashStart = -10f;
        private int _flickers;
        private float _thunderAt = -1f;
        private float _thunderVolume;
        private bool _started;
        private bool _baseGiven;

        public void Configure(Light moonLight) => moon = moonLight;

        /// <summary>Clima de baixo do clarão: o <c>AtmosphereDirector</c> atualiza conforme o lugar.</summary>
        public void SetBase(Color ambient, float moonIntensity)
        {
            _baseAmbient = ambient;
            _baseIntensity = moonIntensity;
            _baseGiven = true;
        }

        private void Start()
        {
            if (!_baseGiven)
            {
                if (moon != null) _baseIntensity = moon.intensity;
                _baseAmbient = RenderSettings.ambientLight;
            }
            _next = Time.time + Random.Range(6f, 14f);
            _started = true;
        }

        private void OnDisable()
        {
            if (!_started) return;
            if (moon != null) moon.intensity = _baseIntensity;
            RenderSettings.ambientLight = _baseAmbient;
        }

        /// <summary>Relâmpago agora (cutscene, susto roteirizado).</summary>
        public void Strike(float distanceMeters)
        {
            _flashStart = Time.time;
            _flickers = Random.Range(1, 3);
            float delay = EffectsMath.ThunderDelay(distanceMeters);
            _thunderAt = Time.time + delay;
            _thunderVolume = Mathf.Lerp(0.9f, 0.35f, Mathf.InverseLerp(200f, 2500f, distanceMeters));
        }

        private void Update()
        {
            if (Time.time >= _next)
            {
                _next = Time.time + Random.Range(gapSeconds.x, gapSeconds.y);
                Strike(Random.Range(300f, 2200f));
            }

            float t = Time.time - _flashStart;
            float pulse = 0f;
            for (int i = 0; i < _flickers; i++)
            {
                float start = i * 0.18f;
                float local = t - start;
                if (local >= 0f && local < 0.35f) pulse = Mathf.Max(pulse, Mathf.Exp(-local * 14f) * (i == 0 ? 1f : 0.7f));
            }
            if (moon != null) moon.intensity = _baseIntensity + flashIntensity * pulse;
            RenderSettings.ambientLight = Color.Lerp(_baseAmbient, new Color(0.6f, 0.68f, 0.85f), pulse * 0.6f);

            if (_thunderAt > 0f && Time.time >= _thunderAt)
            {
                _thunderAt = -1f;
                SynthBank.Play2D(SynthSound.Thunder, _thunderVolume, true);
            }
        }
    }
}
