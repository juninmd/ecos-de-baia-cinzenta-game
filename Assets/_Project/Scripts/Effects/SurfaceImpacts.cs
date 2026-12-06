using Ecos.Fx;
using UnityEngine;

namespace Ecos.Effects
{
    /// <summary>
    /// Impacto de bala por material: faísca no metal, poeira e lasca no concreto, farpa na madeira,
    /// caco no vidro, respingo e onda na poça, névoa escura na carne. Cada um com som sintetizado e,
    /// às vezes, ricochete com zunido. Entra pelo <see cref="BulletHoles.Place(RaycastHit)"/>, que o
    /// tiro do jogador e o dos inimigos já chamam — nenhum dos dois precisou mudar.
    /// </summary>
    public class SurfaceImpacts : MonoBehaviour
    {
        public static SurfaceImpacts Instance { get; private set; }

        /// <summary>Ligado: as faíscas genéricas do <see cref="Impacts"/> dão lugar a este sistema.</summary>
        public static bool Active => Instance != null && Instance.isActiveAndEnabled;

        private ParticleSystem _sparks, _dust, _debris, _shards, _blood, _splash, _ring, _glow, _fluff;
        private float _lastSound;
        private DecalPool _cracks;

        /// <summary>
        /// Direção do tiro em curso, para quem chama o <see cref="BulletHoles"/> sem passar direção
        /// (a <see cref="Ecos.Combat.Ballistics"/> preenche antes do raycast e limpa depois).
        /// Vazio: assume que a bala veio da câmera (tiro do jogador).
        /// </summary>
        public static Vector3 ShotDirection { get; set; }

        private void Awake()
        {
            Instance = this;
            _sparks = ParticleKit.Build(transform, new ParticleKit.Spec
                { Name = "Impacto: faíscas", Material = FxAssets.SparkMat, Gravity = 1.6f, Max = 400, Stretch = true, LengthScale = 1.2f, VelocityScale = 0.05f, Collide = true, Bounce = 0.35f });
            _glow = ParticleKit.Build(transform, new ParticleKit.Spec
                { Name = "Impacto: brilho", Material = FxAssets.GlowMat, Max = 64, FadeOut = true, SizeGrowth = 0.4f });
            _dust = ParticleKit.Build(transform, new ParticleKit.Spec
                { Name = "Impacto: poeira", Material = FxAssets.DustMat, Gravity = -0.02f, Max = 300, Drag = 3.5f, SizeGrowth = 3.2f, FadeOut = true, Noise = 0.3f, Rotate = true });
            _debris = ParticleKit.Build(transform, new ParticleKit.Spec
                { Name = "Impacto: lascas", Material = FxAssets.ShardMat, Gravity = 1.4f, Max = 400, Collide = true, Bounce = 0.25f, Rotate = true });
            _shards = ParticleKit.Build(transform, new ParticleKit.Spec
                { Name = "Impacto: cacos", Material = FxAssets.ShardMat, Gravity = 1.2f, Max = 400, Collide = true, Bounce = 0.3f, Rotate = true });
            _blood = ParticleKit.Build(transform, new ParticleKit.Spec
                { Name = "Impacto: sangue", Material = FxAssets.BloodMat, Gravity = 0.9f, Max = 400, Drag = 1.5f, SizeGrowth = 1.8f, FadeOut = true, Rotate = true });
            _splash = ParticleKit.Build(transform, new ParticleKit.Spec
                { Name = "Impacto: respingo", Material = FxAssets.SplashMat, Gravity = 1.3f, Max = 400, Stretch = true, LengthScale = 1.4f, VelocityScale = 0.03f });
            _ring = ParticleKit.Build(transform, new ParticleKit.Spec
                { Name = "Impacto: onda", Material = FxAssets.RingMat, Max = 128, Horizontal = true, SizeGrowth = 4f, FadeOut = true });
            _fluff = ParticleKit.Build(transform, new ParticleKit.Spec
                { Name = "Impacto: fiapos", Material = FxAssets.DustMat, Gravity = 0.15f, Max = 200, Drag = 2.5f, Noise = 0.6f, FadeOut = true, Rotate = true });
            _cracks = new DecalPool(transform, "Impacto: vidro trincado", FxAssets.CrackMat, 24);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        /// <summary>Bala acertou <paramref name="hit"/> vindo de <paramref name="direction"/> (zero = desconhecida).</summary>
        public static void Hit(RaycastHit hit, Vector3 direction)
        {
            if (!Active || hit.collider == null) return;
            if (direction.sqrMagnitude < 0.0001f) direction = GuessDirection(hit.point);
            var kind = SurfaceDetector.Resolve(hit.collider);
            // Poça não tem collider: se o chão atingido está numa poça, é água.
            if (kind == SurfaceKind.Concrete && hit.normal.y > 0.8f && PuddleRegistry.Contains(hit.point)) kind = SurfaceKind.Water;
            Instance.Play(kind, hit.point, hit.normal, direction, 1f);
            if (hit.collider.GetComponentInParent<IShotReactive>() is { } reactive) reactive.OnShot(hit, direction);
        }

        /// <summary>Impacto sem RaycastHit (estilhaço de granada, cápsula, pé).</summary>
        public void Play(SurfaceKind kind, Vector3 point, Vector3 normal, Vector3 direction, float power)
        {
            Vector3 n = normal.sqrMagnitude > 0.0001f ? normal.normalized : Vector3.up;
            Vector3 dir = direction.sqrMagnitude > 0.0001f ? direction.normalized : -n;
            Vector3 reflect = Vector3.Reflect(dir, n);
            Vector3 at = point + n * 0.02f;
            int count = SurfaceMath.DebrisCount(kind, power);

            if (Random.value < SurfaceMath.SparkChance(kind))
            {
                ParticleKit.Burst(_sparks, count + 4, at, Vector3.Lerp(n, reflect, 0.5f), 70f,
                    new Vector2(3f, 9f), new Vector2(0.08f, 0.35f), new Vector2(0.012f, 0.03f),
                    new Color(1f, 0.85f, 0.45f), new Color(1f, 0.5f, 0.15f));
                ParticleKit.Burst(_glow, 1, at, n, 0f, Vector2.zero, new Vector2(0.06f, 0.09f), new Vector2(0.25f, 0.4f), new Color(1f, 0.7f, 0.35f, 0.9f));
            }

            switch (kind)
            {
                case SurfaceKind.Concrete:
                case SurfaceKind.Dirt:
                {
                    Color dust = kind == SurfaceKind.Dirt ? new Color(0.36f, 0.3f, 0.22f, 0.55f) : new Color(0.6f, 0.58f, 0.55f, 0.5f);
                    ParticleKit.Burst(_dust, 3, at, n, 50f, new Vector2(0.6f, 1.8f), new Vector2(0.7f, 1.3f), new Vector2(0.12f, 0.22f), dust);
                    ParticleKit.Burst(_debris, count, at, Vector3.Lerp(n, reflect, 0.3f), 80f, new Vector2(2f, 5f),
                        new Vector2(0.5f, 1.2f), new Vector2(0.01f, 0.03f), new Color(0.45f, 0.43f, 0.4f), new Color(0.25f, 0.24f, 0.23f));
                    Sound(SynthSound.ImpactConcrete, at, SurfaceMath.ImpactVolume(kind));
                    break;
                }
                case SurfaceKind.Metal:
                    ParticleKit.Burst(_dust, 1, at, n, 40f, new Vector2(0.3f, 0.8f), new Vector2(0.4f, 0.7f), new Vector2(0.06f, 0.12f), new Color(0.3f, 0.3f, 0.32f, 0.35f));
                    Sound(SynthSound.ImpactMetal, at, SurfaceMath.ImpactVolume(kind));
                    break;
                case SurfaceKind.Wood:
                    ParticleKit.Burst(_debris, count, at, Vector3.Lerp(n, reflect, 0.4f), 70f, new Vector2(2f, 4.5f),
                        new Vector2(0.6f, 1.4f), new Vector2(0.02f, 0.05f), new Color(0.55f, 0.4f, 0.24f), new Color(0.75f, 0.6f, 0.4f));
                    ParticleKit.Burst(_dust, 2, at, n, 40f, new Vector2(0.4f, 1f), new Vector2(0.5f, 0.9f), new Vector2(0.08f, 0.15f), new Color(0.5f, 0.42f, 0.32f, 0.4f));
                    Sound(SynthSound.ImpactWood, at, SurfaceMath.ImpactVolume(kind));
                    break;
                case SurfaceKind.Glass:
                    _cracks.Place(point, n, Random.Range(0.18f, 0.3f), new Color(0.9f, 0.95f, 1f, 0.8f));
                    ParticleKit.Burst(_shards, count, at, Vector3.Lerp(-n, dir, 0.5f), 90f, new Vector2(1.5f, 4f),
                        new Vector2(0.8f, 1.6f), new Vector2(0.015f, 0.05f), new Color(0.75f, 0.85f, 0.9f, 0.85f), new Color(1f, 1f, 1f, 0.9f));
                    ParticleKit.Burst(_shards, count / 2, at, n, 70f, new Vector2(1f, 2.5f),
                        new Vector2(0.6f, 1.2f), new Vector2(0.01f, 0.03f), new Color(0.8f, 0.9f, 0.95f, 0.8f));
                    Sound(SynthSound.GlassShatter, at, SurfaceMath.ImpactVolume(kind));
                    break;
                case SurfaceKind.Water:
                    Splash(at, power);
                    break;
                case SurfaceKind.Flesh:
                    BloodFx.Spray(at, dir, n, power);
                    Sound(SynthSound.ImpactFlesh, at, SurfaceMath.ImpactVolume(kind));
                    break;
                case SurfaceKind.Fabric:
                    ParticleKit.Burst(_fluff, count, at, n, 90f, new Vector2(0.5f, 1.5f), new Vector2(0.8f, 1.6f), new Vector2(0.02f, 0.05f), new Color(0.4f, 0.4f, 0.42f, 0.8f));
                    Sound(SynthSound.ImpactSoft, at, SurfaceMath.ImpactVolume(kind));
                    break;
                case SurfaceKind.Plastic:
                    ParticleKit.Burst(_debris, count, at, reflect, 70f, new Vector2(2f, 4f), new Vector2(0.5f, 1f), new Vector2(0.015f, 0.035f), new Color(0.25f, 0.35f, 0.5f));
                    Sound(SynthSound.ImpactWood, at, SurfaceMath.ImpactVolume(kind) * 0.8f);
                    break;
            }

            float grazing = Mathf.Abs(Vector3.Dot(dir, n));
            if (Random.value < SurfaceMath.RicochetChance(kind, grazing)) Ricochet(at, reflect);
        }

        /// <summary>Respingo d'água com coroa, gotas e onda (bala, pé, cápsula, gota grande).</summary>
        public void Splash(Vector3 at, float power)
        {
            Vector3 flat = new(at.x, at.y + 0.01f, at.z);
            int count = Mathf.RoundToInt(12 * Mathf.Clamp(power, 0.3f, 2.5f));
            ParticleKit.Burst(_splash, count, flat, Vector3.up, 55f, new Vector2(1.2f, 3.2f) * Mathf.Sqrt(power),
                new Vector2(0.25f, 0.5f), new Vector2(0.015f, 0.035f), new Color(0.78f, 0.85f, 0.92f, 0.65f));
            ParticleKit.Burst(_ring, power > 1.2f ? 2 : 1, flat, Vector3.up, 0f, Vector2.zero,
                new Vector2(0.6f, 0.9f), new Vector2(0.15f, 0.25f) * Mathf.Sqrt(power), new Color(0.85f, 0.9f, 1f, 0.5f));
            Sound(SynthSound.ImpactWater, flat, 0.45f * Mathf.Clamp01(power));
        }

        /// <summary>Onda na poça (gota de chuva, passo leve). Só visual.</summary>
        public void Ripple(Vector3 at, float size)
        {
            ParticleKit.Burst(_ring, 1, new Vector3(at.x, at.y + 0.012f, at.z), Vector3.up, 0f, Vector2.zero,
                new Vector2(0.5f, 0.8f), new Vector2(size * 0.8f, size * 1.2f), new Color(0.85f, 0.9f, 1f, 0.35f));
        }

        /// <summary>Poeira no chão (aterrissagem, corpo caindo, estilhaço de explosão).</summary>
        public void DustPuff(Vector3 at, float power, Color color)
        {
            ParticleKit.Burst(_dust, Mathf.RoundToInt(6 * power), at + Vector3.up * 0.05f, Vector3.up, 160f,
                new Vector2(0.6f, 2f) * power, new Vector2(0.8f, 1.6f), new Vector2(0.2f, 0.4f) * power, color);
        }

        /// <summary>Faíscas soltas (curto-circuito, chefe batendo em metal).</summary>
        public void SparkBurst(Vector3 at, Vector3 dir, int count)
        {
            ParticleKit.Burst(_sparks, count, at, dir, 120f, new Vector2(2f, 7f), new Vector2(0.2f, 0.6f),
                new Vector2(0.01f, 0.025f), new Color(1f, 0.9f, 0.55f), new Color(0.6f, 0.8f, 1f));
            ParticleKit.Burst(_glow, 1, at, dir, 0f, Vector2.zero, new Vector2(0.05f, 0.1f), new Vector2(0.4f, 0.6f), new Color(0.7f, 0.85f, 1f, 1f));
        }

        private static Vector3 GuessDirection(Vector3 point)
        {
            if (ShotDirection.sqrMagnitude > 0.0001f) return ShotDirection.normalized;
            var cam = Camera.main;
            return cam != null ? (point - cam.transform.position).normalized : Vector3.zero;
        }

        private void Ricochet(Vector3 at, Vector3 reflect)
        {
            Vector3 dir = (reflect + Random.insideUnitSphere * 0.25f).normalized;
            float length = Random.Range(4f, 12f);
            Vector3 end = Physics.Raycast(at, dir, out var hit, length, ~0, QueryTriggerInteraction.Ignore) ? hit.point : at + dir * length;
            Tracers.Draw(at, end);
            SynthBank.PlayAt(SynthSound.Ricochet, at, 0.55f, 0.15f);
        }

        private void Sound(SynthSound sound, Vector3 at, float volume)
        {
            // Escopeta: 8 bagos no mesmo quadro viravam um estouro. Um som por ~25 ms basta.
            if (Time.unscaledTime - _lastSound < 0.025f) volume *= 0.35f;
            _lastSound = Time.unscaledTime;
            SynthBank.PlayAt(sound, at, volume);
        }
    }
}
