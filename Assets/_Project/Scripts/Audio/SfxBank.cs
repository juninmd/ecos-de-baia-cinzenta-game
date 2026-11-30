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
            Instance._source.pitch = Random.Range(1f - pitchJitter, 1f + pitchJitter);
            Instance._source.PlayOneShot(clip, volume);
        }

        public static void Swing() => Play(Instance != null ? Instance.swing : null, 0.45f);
        public static void Impact() => Play(Instance != null ? Instance.impact : null, 0.6f);
        public static void HitTaken() => Play(Instance != null ? Instance.impact : null, 0.75f, 0.12f);
        public static void Blocked() => Play(Instance != null ? Instance.block : null, 0.55f);
        public static void Dodged() => Play(Instance != null ? Instance.dodge : null, 0.4f);
        public static void Ui() => Play(Instance != null ? Instance.ui : null, 0.5f, 0.04f);
        public static void Gunshot() => Play(Instance != null ? Instance.weapons : null, 0.8f, 0.05f);
        public static void Reload() => Play(Instance != null ? Instance.reload : null, 0.45f, 0.04f);
    }
}
