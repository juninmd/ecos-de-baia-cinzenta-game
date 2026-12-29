using System.Collections.Generic;
using Ecos.Effects;
using Ecos.Level;
using UnityEngine;
using UnityEngine.Rendering;

namespace Ecos.Atmosphere
{
    /// <summary>
    /// Dono do clima da cena: lê onde a câmera está, mistura as <see cref="AtmosphereZone"/> e leva névoa,
    /// ambiente, lua, pós de interior e o som da chuva até lá, sem corte seco. Também impede a chuva de cair
    /// debaixo de telhado.
    /// </summary>
    public class AtmosphereDirector : MonoBehaviour
    {
        [SerializeField] private Mood baseMood = Mood.Street;
        [SerializeField] private Light moon;
        [SerializeField] private LightningStorm storm;
        [SerializeField] private Volume interior;
        [SerializeField] private AudioSource rain;
        [SerializeField] private AudioSource roofRain;
        [SerializeField] private AudioSource wind;
        [SerializeField] private ParticleSystem[] rainParticles = System.Array.Empty<ParticleSystem>();
        [Tooltip("Rapidez da troca de clima (maior = mais seco).")]
        [SerializeField] private float sharpness = 2.4f;

        private readonly List<ZoneSpec> _zones = new();
        private AudioLowPassFilter _rainFilter;
        private Camera _camera;
        private bool _ready;

        public static AtmosphereDirector Instance { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatic() => Instance = null;

        /// <summary>Clima no ouvido e no olho do jogador agora.</summary>
        public MoodSettings Current { get; private set; }

        public void Configure(Mood mood, Light moonLight, LightningStorm lightning, Volume interiorVolume,
            AudioSource rainLoop, AudioSource roofLoop, AudioSource windLoop, ParticleSystem[] rainSystems)
        {
            baseMood = mood;
            moon = moonLight;
            storm = lightning;
            interior = interiorVolume;
            rain = rainLoop;
            roofRain = roofLoop;
            wind = windLoop;
            rainParticles = rainSystems;
        }

        private void Awake()
        {
            Instance = this;
            Current = Moods.Get(baseMood);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Start()
        {
            var roofs = new List<Collider>();
            foreach (var zone in FindObjectsByType<AtmosphereZone>())
            {
                _zones.Add(zone.ToSpec());
                if (zone.Roofed && zone.TryGetComponent(out Collider roof)) roofs.Add(roof);
            }
            foreach (var ps in rainParticles) StopRainUnder(ps, roofs);
            if (rain != null) _rainFilter = rain.GetComponent<AudioLowPassFilter>();
        }

        /// <summary>A gota que entra na caixa de um lugar coberto some.</summary>
        private static void StopRainUnder(ParticleSystem ps, List<Collider> roofs)
        {
            if (ps == null || roofs.Count == 0) return;
            var trigger = ps.trigger;
            trigger.enabled = true;
            trigger.inside = ParticleSystemOverlapAction.Kill;
            trigger.enter = ParticleSystemOverlapAction.Kill;
            trigger.exit = ParticleSystemOverlapAction.Ignore;
            trigger.outside = ParticleSystemOverlapAction.Ignore;
            foreach (var roof in roofs) trigger.AddCollider(roof);
        }

        private void LateUpdate()
        {
            if (_camera == null) _camera = Camera.main;
            if (_camera == null) return;

            var target = AtmosphereMath.Sample(baseMood, _zones, _camera.transform.position);
            // No primeiro quadro já nasce no clima certo; depois caminha (tempo real: o Foco não segura a troca).
            Current = _ready ? AtmosphereMath.Lerp(Current, target, AtmosphereMath.Approach(sharpness, Time.unscaledDeltaTime)) : target;
            _ready = true;
            Apply(Current);
        }

        private void Apply(MoodSettings mood)
        {
            RenderSettings.fogColor = mood.Fog;
            RenderSettings.fogDensity = mood.FogDensity;
            if (_camera.clearFlags == CameraClearFlags.SolidColor) _camera.backgroundColor = mood.Fog;

            // Com relâmpago na cena, é ele quem escreve ambiente e lua (soma o clarão por cima da base).
            if (storm != null && storm.isActiveAndEnabled) storm.SetBase(mood.Ambient, mood.Moon);
            else
            {
                RenderSettings.ambientLight = mood.Ambient;
                if (moon != null) moon.intensity = mood.Moon;
            }

            if (interior != null) interior.weight = mood.Interior;
            if (rain != null) rain.volume = mood.Rain;
            if (roofRain != null) roofRain.volume = mood.RoofRain;
            if (wind != null) wind.volume = mood.Wind;
            if (_rainFilter != null) _rainFilter.cutoffFrequency = mood.RainCutoff;
        }
    }
}
