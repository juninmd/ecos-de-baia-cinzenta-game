using UnityEngine;

namespace Ecos.Effects
{
    /// <summary>
    /// Boca do cano: estrela de clarão que gira a cada tiro, faíscas de pólvora para a frente,
    /// baforada de fumaça e, depois de uma rajada, fiapos de fumaça subindo do cano quente.
    /// Serve ao jogador e aos inimigos (que antes atiravam sem clarão nenhum).
    /// </summary>
    public class MuzzleFx : MonoBehaviour
    {
        public static MuzzleFx Instance { get; private set; }

        private ParticleSystem _flash, _sparks, _smoke, _wisps;
        private Light _light;
        private float _lightUntil;

        private void Awake()
        {
            Instance = this;
            _flash = ParticleKit.Build(transform, new ParticleKit.Spec
                { Name = "Cano: clarão", Material = FxAssets.FlashMat, Max = 64, Rotate = true, SizeGrowth = 1.3f });
            _sparks = ParticleKit.Build(transform, new ParticleKit.Spec
                { Name = "Cano: pólvora", Material = FxAssets.SparkMat, Gravity = 0.4f, Max = 200, Stretch = true, LengthScale = 1.6f, VelocityScale = 0.03f });
            _smoke = ParticleKit.Build(transform, new ParticleKit.Spec
                { Name = "Cano: fumaça", Material = FxAssets.SmokeMat, Gravity = -0.03f, Max = 200, Drag = 5f, SizeGrowth = 4f, FadeOut = true, Noise = 0.25f, Rotate = true });
            _wisps = ParticleKit.Build(transform, new ParticleKit.Spec
                { Name = "Cano: fiapos", Material = FxAssets.SmokeMat, Gravity = -0.06f, Max = 120, SizeGrowth = 3f, FadeOut = true, Noise = 0.5f, Rotate = true });

            var lightGo = new GameObject("Cano: luz (inimigos)");
            lightGo.transform.SetParent(transform, false);
            _light = lightGo.AddComponent<Light>();
            _light.type = LightType.Point;
            _light.color = new Color(1f, 0.7f, 0.35f);
            _light.range = 6f;
            _light.intensity = 0f;
            _light.shadows = LightShadows.None;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            if (_light.intensity > 0f && Time.time >= _lightUntil) _light.intensity = 0f;
        }

        /// <summary>
        /// Clarão no cano. <paramref name="scale"/> 1 = pistola; escopeta ~1.6.
        /// <paramref name="withLight"/>: o jogador já tem a luz dele no Arsenal, os inimigos não.
        /// </summary>
        public static void Flash(Vector3 muzzle, Vector3 forward, float scale, bool withLight)
        {
            if (Instance == null) return;
            Vector3 f = forward.sqrMagnitude > 0.0001f ? forward.normalized : Vector3.forward;
            var i = Instance;
            ParticleKit.Burst(i._flash, 1, muzzle + f * 0.04f, f, 0f, Vector2.zero, new Vector2(0.035f, 0.05f),
                new Vector2(0.28f, 0.38f) * scale, new Color(1f, 0.85f, 0.55f, 1f));
            ParticleKit.Burst(i._flash, 2, muzzle + f * 0.14f * scale, f, 10f, new Vector2(0.5f, 1.5f), new Vector2(0.03f, 0.045f),
                new Vector2(0.12f, 0.2f) * scale, new Color(1f, 0.6f, 0.25f, 0.9f));
            ParticleKit.Burst(i._sparks, Mathf.RoundToInt(5 * scale), muzzle, f, 22f, new Vector2(6f, 14f),
                new Vector2(0.04f, 0.12f), new Vector2(0.008f, 0.016f), new Color(1f, 0.8f, 0.4f), new Color(1f, 0.55f, 0.2f));
            ParticleKit.Burst(i._smoke, Mathf.RoundToInt(2 * scale), muzzle + f * 0.1f, f, 35f, new Vector2(0.8f, 2.2f),
                new Vector2(0.7f, 1.3f), new Vector2(0.06f, 0.12f) * scale, new Color(0.62f, 0.62f, 0.65f, 0.35f));
            if (withLight)
            {
                i._light.transform.position = muzzle;
                i._light.intensity = 5f * scale;
                i._lightUntil = Time.time + 0.05f;
            }
        }

        /// <summary>Fiapo de fumaça do cano quente (chamado enquanto o calor estiver alto).</summary>
        public static void BarrelSmoke(Vector3 muzzle, float heat)
        {
            if (Instance == null) return;
            ParticleKit.Burst(Instance._wisps, 1, muzzle, Vector3.up, 25f, new Vector2(0.15f, 0.4f),
                new Vector2(1.2f, 2f), new Vector2(0.03f, 0.05f), new Color(0.7f, 0.7f, 0.72f, Mathf.Clamp01(0.15f * heat)));
        }
    }
}
