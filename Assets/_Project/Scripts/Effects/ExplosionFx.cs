using Ecos.Fx;
using UnityEngine;

namespace Ecos.Effects
{
    /// <summary>
    /// O que vem depois do clarão da granada: onda de choque no chão, coluna de fumaça que fica,
    /// brasas, detritos, marca de queimado e — se o Gabo estava perto — zumbido no ouvido com o
    /// som do mundo abafado voltando aos poucos. Entra pelo <see cref="BlastFlash.Spawn"/>.
    /// </summary>
    public class ExplosionFx : MonoBehaviour
    {
        public static ExplosionFx Instance { get; private set; }

        private ParticleSystem _shock, _smoke, _embers, _debris;
        private DecalPool _scorch;
        private AudioLowPassFilter _muffle;
        private float _muffleStart = -10f, _muffleSeconds;

        private void Awake()
        {
            Instance = this;
            _shock = ParticleKit.Build(transform, new ParticleKit.Spec
                { Name = "Explosão: onda", Material = FxAssets.RingMat, Max = 16, Horizontal = true, SizeGrowth = 9f, FadeOut = true });
            _smoke = ParticleKit.Build(transform, new ParticleKit.Spec
                { Name = "Explosão: fumaça", Material = FxAssets.SmokeMat, Gravity = -0.08f, Max = 200, Drag = 1.2f, SizeGrowth = 3.5f, FadeOut = true, Noise = 0.6f, Rotate = true });
            _embers = ParticleKit.Build(transform, new ParticleKit.Spec
                { Name = "Explosão: brasas", Material = FxAssets.SparkMat, Gravity = 0.5f, Max = 300, Stretch = true, LengthScale = 1.2f, VelocityScale = 0.03f, Noise = 0.8f, Collide = true, Bounce = 0.2f });
            _debris = ParticleKit.Build(transform, new ParticleKit.Spec
                { Name = "Explosão: detritos", Material = FxAssets.ShardMat, Gravity = 1.3f, Max = 300, Collide = true, Bounce = 0.3f, Rotate = true });
            _scorch = new DecalPool(transform, "Explosão: queimado", FxAssets.BloodMat, 12);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (_muffle != null) Destroy(_muffle);
        }

        /// <summary>Chamado no estouro. <paramref name="radius"/> = raio de dano da granada.</summary>
        public static void Trigger(Vector3 at, float radius)
        {
            if (Instance == null) return;
            Instance.Play(at, Mathf.Max(1f, radius));
        }

        private void Play(Vector3 at, float radius)
        {
            Vector3 ground = at;
            Vector3 normal = Vector3.up;
            if (Physics.Raycast(at + Vector3.up * 0.5f, Vector3.down, out var hit, 3f, ~0, QueryTriggerInteraction.Ignore))
            {
                ground = hit.point;
                normal = hit.normal;
            }

            ParticleKit.Burst(_shock, 1, ground + Vector3.up * 0.05f, Vector3.up, 0f, Vector2.zero, new Vector2(0.45f, 0.5f),
                new Vector2(radius * 0.25f, radius * 0.3f), new Color(1f, 0.9f, 0.8f, 0.55f));
            ParticleKit.Burst(_smoke, 14, ground + Vector3.up * 0.4f, Vector3.up, 120f, new Vector2(0.8f, 3.5f),
                new Vector2(3f, 6f), new Vector2(0.8f, 1.6f), new Color(0.18f, 0.17f, 0.17f, 0.75f), new Color(0.35f, 0.33f, 0.32f, 0.6f));
            ParticleKit.Burst(_embers, 40, ground + Vector3.up * 0.3f, Vector3.up, 150f, new Vector2(3f, 11f),
                new Vector2(0.6f, 2.2f), new Vector2(0.015f, 0.035f), new Color(1f, 0.7f, 0.25f), new Color(1f, 0.35f, 0.1f));
            ParticleKit.Burst(_debris, 30, ground + Vector3.up * 0.2f, Vector3.up, 140f, new Vector2(3f, 9f),
                new Vector2(1f, 2.4f), new Vector2(0.02f, 0.06f), new Color(0.3f, 0.29f, 0.27f), new Color(0.12f, 0.12f, 0.12f));
            _scorch.Place(ground, normal, radius * 0.8f, new Color(0.03f, 0.03f, 0.03f, 0.85f));

            // Tremor pela distância (o CameraShake do jogo já dá um básico; este soma o de perto).
            var cam = Camera.main;
            if (cam == null) return;
            float dist = Vector3.Distance(cam.transform.position, at);
            float near = Mathf.Clamp01(1f - dist / (radius * 4f));
            if (near <= 0f) return;
            CameraShake.Shake(0.25f * near * EffectsSettings.ShakeScale, 0.6f);
            CameraFovPunch.Punch(-2.5f * near);
            if (dist < radius * 2.5f) Deafen(cam, near);
        }

        /// <summary>Zumbido + passa-baixa no ouvinte, abrindo em alguns segundos.</summary>
        private void Deafen(Camera cam, float near)
        {
            var listener = cam.GetComponent<AudioListener>();
            if (listener == null) listener = FindFirstObjectByType<AudioListener>();
            if (listener != null && _muffle == null) _muffle = listener.gameObject.AddComponent<AudioLowPassFilter>();
            _muffleStart = Time.unscaledTime;
            _muffleSeconds = Mathf.Lerp(1.5f, 3.5f, near);
            SynthBank.Play2D(SynthSound.Tinnitus, 0.35f + 0.4f * near);
        }

        private void Update()
        {
            if (_muffle == null) return;
            float elapsed = Time.unscaledTime - _muffleStart;
            _muffle.cutoffFrequency = EffectsMath.MuffleCutoff(elapsed, _muffleSeconds);
            _muffle.enabled = elapsed < _muffleSeconds;
        }
    }
}
