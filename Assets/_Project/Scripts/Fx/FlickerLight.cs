using UnityEngine;

namespace Ecos.Fx
{
    /// <summary>
    /// Neon barato: variação suave de intensidade com apagões curtos e raros.
    /// Dá vida à Vila da Ferrugem sem luz piscando no ritmo exato.
    /// </summary>
    [RequireComponent(typeof(Light))]
    public class FlickerLight : MonoBehaviour
    {
        [SerializeField] private float depth = 0.22f;
        [SerializeField] private float speed = 7f;
        [SerializeField] private float dropoutChance = 0.004f;

        private Light _light;
        private float _base;
        private float _seed;
        private float _dropoutUntil;

        private void Awake()
        {
            _light = GetComponent<Light>();
            _base = _light.intensity;
            _seed = Random.Range(0f, 100f);
        }

        private void Update()
        {
            float t = Time.unscaledTime;
            if (t < _dropoutUntil)
            {
                _light.intensity = _base * 0.15f;
                return;
            }
            if (Random.value < dropoutChance)
            {
                _dropoutUntil = t + Random.Range(0.04f, 0.16f);
                return;
            }
            float noise = Mathf.PerlinNoise(_seed, t * speed);
            _light.intensity = _base * Mathf.Lerp(1f - depth, 1f, noise);
        }
    }
}
