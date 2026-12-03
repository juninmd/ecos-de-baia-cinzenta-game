using UnityEngine;

namespace Ecos.Player
{
    /// <summary>
    /// Passos do Gabo no ritmo da distância percorrida: asfalto molhado na rua,
    /// metal no galpão. Sem passo quando ele está parado, bloqueado ou no ar.
    /// </summary>
    [RequireComponent(typeof(PlayerController))]
    public class PlayerFootsteps : MonoBehaviour
    {
        [SerializeField] private AudioClip[] wetClips = new AudioClip[0];
        [SerializeField] private AudioClip[] metalClips = new AudioClip[0];
        [SerializeField] private float strideLength = 2.1f;
        [SerializeField] private Vector2 volumeRange = new(0.16f, 0.28f);
        [SerializeField] private Vector3 metalZoneMin = new(-11f, -1f, 29f);
        [SerializeField] private Vector3 metalZoneMax = new(11f, 9f, 49f);

        private PlayerController _mover;
        private AudioSource _source;
        private float _walked;

        public void Configure(AudioClip[] wet, AudioClip[] metal)
        {
            wetClips = wet;
            metalClips = metal;
        }

        private void Awake()
        {
            _mover = GetComponent<PlayerController>();
            _mover.Landed += _ => Step(1.15f);
            _source = GetComponent<AudioSource>();
            if (_source == null)
            {
                _source = gameObject.AddComponent<AudioSource>();
                _source.playOnAwake = false;
                _source.spatialBlend = 0f;
                _source.volume = 1f;
                _source.priority = 128;
            }
        }

        private void Update()
        {
            if (_mover == null || !_mover.IsGrounded || _mover.CurrentSpeed < 0.25f)
            {
                _walked = 0f;
                return;
            }

            float scale = Mathf.Lerp(0.85f, 1.2f, Mathf.InverseLerp(0f, 5f, _mover.CurrentSpeed));
            _walked += _mover.CurrentSpeed * Time.deltaTime;
            if (_walked < strideLength * scale) return;
            _walked = 0f;
            Step();
        }

        private void Step(float volumeScale = 1f)
        {
            var set = InMetalZone() ? metalClips : wetClips;
            if (set == null || set.Length == 0) return;

            var clip = set[Random.Range(0, set.Length)];
            if (clip == null) return;
            _source.pitch = Random.Range(0.92f, 1.08f) * Ecos.Fx.SlowMotionAudio.Multiplier;
            float volume = Random.Range(volumeRange.x, volumeRange.y) * volumeScale;
            _source.PlayOneShot(clip, Mathf.Clamp01(volume));
        }

        private bool InMetalZone()
        {
            Vector3 p = transform.position;
            return p.x >= metalZoneMin.x && p.x <= metalZoneMax.x
                && p.y >= metalZoneMin.y && p.y <= metalZoneMax.y
                && p.z >= metalZoneMin.z && p.z <= metalZoneMax.z;
        }
    }
}
