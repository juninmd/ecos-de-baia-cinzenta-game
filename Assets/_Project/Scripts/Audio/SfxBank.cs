using Ecos.Fx;
using UnityEngine;

namespace Ecos.Audio
{
    /// <summary>
    /// Banco único de efeitos 2D (golpe, impacto, defesa, esquiva, interface).
    /// A cena entrega os clipes; quem chama só pede o som e nunca fica sem áudio se faltar asset.
    /// </summary>
    public class SfxBank : MonoBehaviour
    {
        public static SfxBank Instance { get; private set; }

        [SerializeField] private AudioClip[] swing = new AudioClip[0];
        [SerializeField] private AudioClip[] impact = new AudioClip[0];
        [SerializeField] private AudioClip[] block = new AudioClip[0];
        [SerializeField] private AudioClip[] dodge = new AudioClip[0];
        [SerializeField] private AudioClip[] ui = new AudioClip[0];
        [SerializeField] private AudioClip[] weapons = new AudioClip[0];
        [SerializeField] private AudioClip[] reload = new AudioClip[0];

        private AudioSource _source;
        private AudioSource _boomSource;

        public void Configure(AudioClip[] swingClips, AudioClip[] impactClips, AudioClip[] blockClips,
            AudioClip[] dodgeClips, AudioClip[] uiClips, AudioClip[] weaponClips, AudioClip[] reloadClips)
        {
            swing = swingClips;
            impact = impactClips;
            block = blockClips;
            dodge = dodgeClips;
            ui = uiClips;
            weapons = weaponClips;
            reload = reloadClips;
        }

        private void Awake()
        {
            Instance = this;
            _source = gameObject.AddComponent<AudioSource>();
            _source.playOnAwake = false;
            _source.spatialBlend = 0f;
            _source.volume = 1f;
            _source.priority = 64;
            // O estouro tem fonte própria: pitch é por AudioSource, então dividir a fonte com os
            // tiros repitchava o som que já estava tocando (o tiro "derretia" no estrondo).
            _boomSource = gameObject.AddComponent<AudioSource>();
            _boomSource.playOnAwake = false;
            _boomSource.spatialBlend = 0f;
            _boomSource.volume = 1f;
            _boomSource.priority = 64;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private static void Play(AudioClip[] set, float volume, float pitchJitter = 0.08f)
        {
            if (Instance == null || Instance._source == null || set == null || set.Length == 0) return;
            var clip = set[Random.Range(0, set.Length)];
            if (clip == null) return;
            Instance._source.pitch = Random.Range(1f - pitchJitter, 1f + pitchJitter) * Ecos.Fx.SlowMotionAudio.Multiplier;
            Instance._source.PlayOneShot(clip, volume);
        }

        public static void Swing() => Play(Instance != null ? Instance.swing : null, 0.45f);
        public static void Impact() => Play(Instance != null ? Instance.impact : null, 0.6f);
        public static void HitTaken() => Play(Instance != null ? Instance.impact : null, 0.75f, 0.12f);
        public static void Blocked() => Play(Instance != null ? Instance.block : null, 0.55f);
        public static void Dodged() => Play(Instance != null ? Instance.dodge : null, 0.4f);
        public static void Ui() => Play(Instance != null ? Instance.ui : null, 0.5f, 0.04f);
        public static void Gunshot() => Play(Instance != null ? Instance.weapons : null, 0.8f, 0.05f);

        private const int Voices = 8;
        private static AudioSource[] _voices;
        private static int _voice;

        /// <summary>
        /// Tiro posicional (capanga/chefe): a fonte fica no cano com atenuação 3D, então dá para ouvir
        /// de onde vem o tiro. O tom acompanha o bullet time, como o resto do áudio.
        /// </summary>
        public static void GunshotAt(Vector3 position)
        {
            if (Instance == null || Instance.weapons == null || Instance.weapons.Length == 0) return;
            EnsureVoices();
            var source = _voices[_voice];
            _voice = (_voice + 1) % Voices;
            source.transform.position = position;
            source.clip = Instance.weapons[Random.Range(0, Instance.weapons.Length)];
            source.pitch = Random.Range(0.94f, 1.06f) * SlowMotionAudio.Multiplier;
            source.Play();
        }

        private static void EnsureVoices()
        {
            // As fontes ficam em estáticas: depois de "jogar de novo" elas foram destruídas junto
            // com a cena e precisam ser refeitas (o Unity-null pega o objeto morto).
            if (_voices != null && _voices[0] != null) return;
            _voices = new AudioSource[Voices];
            for (int i = 0; i < Voices; i++)
            {
                var go = new GameObject($"Tiro 3D {i}");
                go.transform.SetParent(Instance.transform, false);
                var source = go.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.spatialBlend = 1f;
                source.minDistance = 4f;
                source.maxDistance = 45f;
                source.rolloffMode = AudioRolloffMode.Linear;
                source.volume = 0.85f;
                _voices[i] = source;
            }
        }
        public static void Reload() => Play(Instance != null ? Instance.reload : null, 0.45f, 0.04f);

        private static AudioClip _boom;

        /// <summary>
        /// Estrondo da granada sintetizado em tempo de execução: ruído filtrado com queda de tom e
        /// envelope curto. Não depende de clip licenciado e o bullet time o deixa mais grave.
        /// </summary>
        public static void Explosion()
        {
            if (Instance == null || Instance._boomSource == null) return;
            _boom ??= BuildBoom(1.2f);
            Instance._boomSource.pitch = Mathf.Max(0.35f, SlowMotionAudio.Multiplier);
            Instance._boomSource.PlayOneShot(_boom, 0.95f);
        }

        private static AudioClip BuildBoom(float seconds)
        {
            const int rate = 44100;
            int count = Mathf.CeilToInt(rate * seconds);
            var data = new float[count];
            var rng = new System.Random(4711);
            float low = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)rate;
                float envelope = Mathf.Exp(-t * 5.5f);
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                low += (noise - low) * 0.06f; // passa-baixa: estrondo, não chiado
                float body = Mathf.Sin(2f * Mathf.PI * (58f - t * 26f) * t);
                data[i] = Mathf.Clamp((low * 1.4f + body * 0.45f) * envelope, -1f, 1f);
            }
            var clip = AudioClip.Create("Explosao (sintetizada)", count, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
