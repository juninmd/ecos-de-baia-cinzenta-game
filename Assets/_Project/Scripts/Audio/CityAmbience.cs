using Ecos.Atmosphere;
using Ecos.Effects;
using UnityEngine;

namespace Ecos.Audio
{
    /// <summary>
    /// A cidade que não se vê: de tempos em tempos, uma buzina no porto, uma sirene, o trem elevado ou metal
    /// gemendo, sempre longe e de um lado. O volume segue o clima do lugar (some dentro do galpão).
    /// </summary>
    public class CityAmbience : MonoBehaviour
    {
        private static readonly SynthSound[] Sounds =
            { SynthSound.FogHorn, SynthSound.DistantSiren, SynthSound.TrainRumble, SynthSound.MetalGroan };

        [SerializeField] private Vector2 gapSeconds = new(16f, 38f);
        [Range(0f, 1f)] [SerializeField] private float volume = 0.4f;

        private AudioSource _source;
        private AudioLowPassFilter _filter;
        private float _next;
        private float _level;
        private int _last = -1;

        private void Awake()
        {
            var go = new GameObject("Cidade distante");
            go.transform.SetParent(transform, false);
            _source = go.AddComponent<AudioSource>();
            _source.playOnAwake = false;
            _source.spatialBlend = 0.75f; // dá para saber o lado, mas sem sumir
            _source.dopplerLevel = 0f;
            _source.rolloffMode = AudioRolloffMode.Linear;
            _source.minDistance = 60f;
            _source.maxDistance = 200f;
            _filter = go.AddComponent<AudioLowPassFilter>();
            _filter.cutoffFrequency = 1600f;
        }

        private void Start() => _next = Time.time + Random.Range(5f, 10f);

        private void Update()
        {
            float city = AtmosphereDirector.Instance != null ? AtmosphereDirector.Instance.Current.City : 1f;
            _source.volume = volume * _level * city;
            _filter.cutoffFrequency = Mathf.Lerp(500f, 1600f, city);
            if (Time.time < _next || SynthBank.Instance == null) return;

            _next = Time.time + Random.Range(gapSeconds.x, gapSeconds.y);
            int pick = Random.Range(0, Sounds.Length);
            if (pick == _last) pick = (pick + 1) % Sounds.Length;
            _last = pick;

            var cam = Camera.main;
            Vector2 side = Random.insideUnitCircle.normalized * 45f;
            _source.transform.position = (cam != null ? cam.transform.position : Vector3.zero) + new Vector3(side.x, 8f, side.y);
            _level = Random.Range(0.6f, 1f);
            _source.clip = SynthBank.Instance.Clip(Sounds[pick]);
            _source.Play();
        }
    }
}
