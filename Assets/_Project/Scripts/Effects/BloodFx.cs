using UnityEngine;

namespace Ecos.Effects
{
    /// <summary>
    /// Sangue noir: névoa escura que sai do lado de trás do golpe, gotas que caem, mancha na parede
    /// atrás do alvo e poça que cresce embaixo do corpo. Com <see cref="EffectsSettings.Blood"/>
    /// desligado, tudo vira poeira cinza e as marcas somem.
    /// </summary>
    public class BloodFx : MonoBehaviour
    {
        public static BloodFx Instance { get; private set; }

        private static readonly Color Dark = new(0.32f, 0.015f, 0.025f, 0.95f);
        private static readonly Color Bright = new(0.55f, 0.04f, 0.05f, 0.9f);
        private static readonly Color Gray = new(0.5f, 0.5f, 0.52f, 0.6f);

        private ParticleSystem _mist, _drops;
        private DecalPool _splats;

        private void Awake()
        {
            Instance = this;
            _mist = ParticleKit.Build(transform, new ParticleKit.Spec
                { Name = "Sangue: névoa", Material = FxAssets.BloodMat, Gravity = 0.25f, Max = 300, Drag = 4f, SizeGrowth = 2.6f, FadeOut = true, Rotate = true });
            _drops = ParticleKit.Build(transform, new ParticleKit.Spec
                { Name = "Sangue: gotas", Material = FxAssets.SplashMat, Gravity = 1.5f, Max = 500, Stretch = true, LengthScale = 1.6f, VelocityScale = 0.04f, Collide = true, Bounce = 0f });
            _splats = new DecalPool(transform, "Sangue: manchas", FxAssets.BloodMat, 48);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Update() => _splats?.Tick();

        /// <summary>Tiro/golpe em carne. <paramref name="dir"/> = para onde a bala ia.</summary>
        public static void Spray(Vector3 at, Vector3 dir, Vector3 normal, float power)
        {
            if (Instance == null) return;
            bool blood = EffectsSettings.Blood;
            Vector3 d = dir.sqrMagnitude > 0.0001f ? dir.normalized : -normal;
            Color c1 = blood ? Dark : Gray, c2 = blood ? Bright : Gray;

            // Saída (na direção da bala) e entrada (contra) — a de saída é a maior, como nos filmes.
            ParticleKit.Burst(Instance._mist, Mathf.RoundToInt(5 * power), at, d, 50f, new Vector2(1.5f, 4f),
                new Vector2(0.3f, 0.6f), new Vector2(0.08f, 0.18f), c1, c2);
            ParticleKit.Burst(Instance._mist, Mathf.RoundToInt(2 * power), at, -d, 60f, new Vector2(0.8f, 2f),
                new Vector2(0.2f, 0.4f), new Vector2(0.05f, 0.1f), c1, c2);
            if (blood)
            {
                ParticleKit.Burst(Instance._drops, Mathf.RoundToInt(10 * power), at, d + Vector3.up * 0.3f, 60f,
                    new Vector2(2f, 5f), new Vector2(0.4f, 0.9f), new Vector2(0.012f, 0.03f), Dark, Bright);
                Instance.WallSplat(at, d, power);
                Instance.FloorDrips(at, d, power);
            }
        }

        /// <summary>Poça embaixo de quem caiu (cresce em alguns segundos).</summary>
        public static void Pool(Vector3 bodyPosition)
        {
            if (Instance == null || !EffectsSettings.Blood) return;
            if (!Physics.Raycast(bodyPosition + Vector3.up * 0.5f, Vector3.down, out var hit, 2.5f, ~0, QueryTriggerInteraction.Ignore))
                return;
            if (hit.collider.GetComponentInParent<Ecos.Combat.Health>() != null) return;
            Instance._splats.Place(hit.point, hit.normal, Random.Range(1.1f, 1.6f), Dark, Random.Range(4f, 6f));
        }

        private void WallSplat(Vector3 at, Vector3 dir, float power)
        {
            // A parede atrás do alvo, até 2.5 m: a mancha que conta a história do tiro.
            if (!Physics.Raycast(at + dir * 0.35f, dir, out var hit, 2.5f, ~0, QueryTriggerInteraction.Ignore)) return;
            if (hit.collider.GetComponentInParent<Ecos.Combat.Health>() != null) return;
            float size = Mathf.Lerp(0.35f, 0.9f, Mathf.Clamp01(power * 0.6f)) * (1f - hit.distance / 3.2f);
            _splats.Place(hit.point, hit.normal, Mathf.Max(0.2f, size), Dark);
        }

        private void FloorDrips(Vector3 at, Vector3 dir, float power)
        {
            int drips = Mathf.Clamp(Mathf.RoundToInt(power * 2f), 1, 4);
            for (int i = 0; i < drips; i++)
            {
                Vector3 from = at + new Vector3(dir.x, 0f, dir.z) * Random.Range(0.2f, 1.2f) + Random.insideUnitSphere * 0.25f;
                if (!Physics.Raycast(from, Vector3.down, out var hit, 3f, ~0, QueryTriggerInteraction.Ignore)) continue;
                if (hit.collider.GetComponentInParent<Ecos.Combat.Health>() != null) continue;
                _splats.Place(hit.point, hit.normal, Random.Range(0.12f, 0.3f), Bright);
            }
        }
    }
}
